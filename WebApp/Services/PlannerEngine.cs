using System;
using System.Diagnostics;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using Yggdrasil.Main;
using static Yggdrasil.Main.PlannerUtils;

namespace WebApp.Services
{
    /// <summary>
    /// Something for the engine to do.
    /// </summary>
    /// <param name="Version">The version of the player's input that this is for. See AppState.</param>
    /// <param name="Game"></param>
    /// <param name="ProgressLevel"></param>
    /// <param name="Request">What to solve, or null to only get the Solver ready for the game and progress level.</param>
    public sealed record SolveJob(long Version, Game Game, int ProgressLevel, PlanRequest? Request);

    /// <summary>
    /// News from the engine about a job.
    /// </summary>
    /// <param name="Version">The version of the job.</param>
    /// <param name="Response">A plan, or null if there is none to report.</param>
    /// <param name="IsFinal">True if the engine is done with the job. False if it goes on looking for a shorter plan.</param>
    /// <param name="Error">What went wrong, if something did.</param>
    public sealed record SolveUpdate(long Version, PlanResponse? Response, bool IsFinal, string? Error);

    /// <summary>
    /// Keeps the plan up to date with what the player enters.
    ///
    /// Every change is written to a channel that holds one job: a newer job replaces one that is still waiting, because only the latest input matters.
    /// A single loop reads the channel, has the Solver work on the job, and reports what comes back.
    ///
    /// A job is solved in up to three stages (see SolverUtils.SolveWithLimit). The first has a small search limit: it answers quickly for every input,
    /// and for nearly every input with a plan that is already proven to be the shortest. Where it is not, that plan is shown while the next stage searches further.
    /// The second stage has a hundred times the limit, which takes a second or so: it is there for the rare input whose proof takes longer than that,
    /// because by then the search has often found a far shorter plan than the first stage did, and that plan should not have to wait for its proof.
    /// The last stage searches without a limit, for as long as the proof takes. The Solver starts over in every stage,
    /// which costs little: a stage is a small part of the work of an input that needs the next one.
    /// (For an inventory far beyond a player's, the proof can take longer than anyone waits: with five of each of 160 kinds of monster it had not come after two billion search steps.
    /// The plan of the second stage then stays on screen, marked as not proven, also if the last stage has found a shorter one on its way: a stage only reports when it ends.)
    ///
    /// (Measured on 66000 random requests with inventories of up to 150 kinds of monster: the first stage proves 99.3% of them, and takes at most a quarter of a second natively,
    /// and less than 15 thousandths of a second for 99 in a hundred. The published site, which is compiled ahead of time, takes about 2.7 times as long as that,
    /// and a build that runs in the interpreter, like the dev server's, 18 times as long or more.
    /// The second stage leaves 6 without a proof, all of them in the second game with 90 or more kinds owned, and the last stage proves those in one to three seconds natively.
    /// For nearly all of what the first stage leaves open, a later stage has a shorter plan: for one of those 6, a plan of 320 steps in place of 863.)
    ///
    /// A job that comes with the length of its answer (PlanRequest.KnownLength: the player ticked off a step of a plan that was proven) is solved in one stage.
    /// It has no limit, and it still ends soon: with nothing left to prove, the Solver stops at the first plan of that length.
    /// (That such a plan turns up soon is not a matter of course. It is what the runs of the count search are for, see SolverUtils.ReducedSearch.CountSearch,
    /// and what the test TestSolveFollowsPlans is there to check.)
    ///
    /// Between the stages the loop looks at the channel and drops the job if a newer one is waiting.
    /// A stage that is still running some time after a newer job arrived is ended the hard way, by restarting the Solver's worker.
    ///
    /// Without a worker the Solver runs in the page, which stands still while it searches and cannot be interrupted.
    /// So there only the first stage runs (see SolverClient.SearchLimitInPage), and a plan that it could not prove to be the shortest stays unproven.
    /// </summary>
    public sealed class PlannerEngine(SolverClient solver)
    {
        private static readonly long[] s_stageLimits = [SolverClient.SearchLimitInPage, 100 * SolverClient.SearchLimitInPage, long.MaxValue];

        // How long a newer job waits for a running stage before that stage is ended.
        private static readonly TimeSpan s_patience = TimeSpan.FromMilliseconds(900);

        private readonly Channel<SolveJob> channel = Channel.CreateBounded<SolveJob>(new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = true,
        });

        private bool started;
        // The number of the stage that is running, counted over all jobs, or 0 if none is.
        private long runningStage;
        private long stagesStarted;

        /// <summary>
        /// Raised with every plan that the Solver returns, and when a job fails.
        /// </summary>
        public event Action<SolveUpdate>? Updated;

        /// <summary>
        /// Raised when Diagnostics has changed.
        /// </summary>
        public event Action? DiagnosticsChanged;

        /// <summary>
        /// A few numbers about the Solver, for the About panel.
        /// </summary>
        public EngineDiagnostics Diagnostics { get; private set; } = new(true, null, null, null, null, 0);

        public void Submit(SolveJob job)
        {
            ArgumentNullException.ThrowIfNull(job);
            if (!started)
            {
                started = true;
                _ = RunAsync();
            }
            channel.Writer.TryWrite(job);
            if (runningStage != 0)
            {
                _ = InterruptAsync(runningStage);
            }
        }

        private async Task InterruptAsync(long stage)
        {
            await Task.Delay(s_patience);
            if (runningStage == stage)
            {
                Diagnostics = Diagnostics with { Restarts = Diagnostics.Restarts + 1 };
                await solver.StopAsync();
            }
        }

        private async Task RunAsync()
        {
            await foreach (SolveJob job in channel.Reader.ReadAllAsync())
            {
                try
                {
                    // Not interrupted: it is the same work for whichever job comes next, and a restart would only repeat it.
                    Stopwatch watch = Stopwatch.StartNew();
                    int buildMs = await solver.PrepareAsync(job.Game, job.ProgressLevel);
                    if (buildMs > 0 || Diagnostics.PrepareMs == null)
                    {
                        Diagnostics = Diagnostics with { UsesWorker = solver.UsesWorker, WorkerError = solver.WorkerError, PrepareMs = (int)watch.ElapsedMilliseconds, BuildMs = buildMs };
                        DiagnosticsChanged?.Invoke();
                    }
                    if (job.Request == null)
                    {
                        continue;
                    }

                    watch.Restart();
                    bool lengthKnown = job.Request.KnownLength != SolverUtils.UnknownLength;
                    for (int stage = 0; channel.Reader.Count == 0; stage++)
                    {
                        long limit = lengthKnown ? long.MaxValue : s_stageLimits[stage];
                        PlanResponse response;
                        runningStage = ++stagesStarted;
                        try
                        {
                            response = await solver.PlanAsync(job.Request with { SearchLimit = limit });
                        }
                        finally
                        {
                            runningStage = 0;
                        }
                        // In the page the Solver searches no further than SearchLimitInPage, so there a later stage would find nothing new.
                        bool isFinal = response.IsShortest || lengthKnown || stage == s_stageLimits.Length - 1 || (!solver.UsesWorker && limit >= SolverClient.SearchLimitInPage);
                        Diagnostics = Diagnostics with { UsesWorker = solver.UsesWorker, WorkerError = solver.WorkerError, LastSolveMs = (int)watch.ElapsedMilliseconds };
                        Updated?.Invoke(new SolveUpdate(job.Version, response, isFinal, null));
                        if (isFinal)
                        {
                            break;
                        }
                    }
                }
                catch (SolverStoppedException)
                {
                    // A newer job is waiting, and it is next.
                }
                catch (Exception exception)
                {
                    // Whatever it was, the loop has to live: the next job may well work.
                    Updated?.Invoke(new SolveUpdate(job.Version, null, true, exception.Message));
                }
            }
        }
    }

    /// <summary>
    /// A few numbers about the Solver.
    /// </summary>
    /// <param name="UsesWorker">False if the Solver runs in the page because its worker could not be started.</param>
    /// <param name="WorkerError">Why the worker could not be started.</param>
    /// <param name="PrepareMs">How long the Solver took to get ready the last time it had a game to put together, including starting the worker.</param>
    /// <param name="BuildMs">The part of that which was putting the game together: its tables are constants of the program (Yggdrasil.Games), so this is copying and arranging them.</param>
    /// <param name="LastSolveMs">How long the last answer took.</param>
    /// <param name="Restarts">How often a running search was ended because the player changed something.</param>
    public sealed record EngineDiagnostics(bool UsesWorker, string? WorkerError, int? PrepareMs, int? BuildMs, int? LastSolveMs, int Restarts);
}
