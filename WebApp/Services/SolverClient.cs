using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using Yggdrasil.Main;
using static Yggdrasil.Main.PlannerUtils;

namespace WebApp.Services
{
    /// <summary>
    /// Thrown by a call to the Solver that was ended by SolverClient.StopAsync.
    /// </summary>
    public sealed class SolverStoppedException : Exception
    {
        public SolverStoppedException() : base("The solver was stopped.") { }

        public SolverStoppedException(string message) : base(message) { }

        public SolverStoppedException(string message, Exception innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// Reaches the Solver. It runs in a web worker, so that the page keeps responding while it searches (see wwwroot/js/solver-client.js).
    /// In a browser that cannot start the worker, the Solver runs in the page instead: everything still works, but the page stands still during a search.
    /// </summary>
    public sealed class SolverClient(IJSRuntime js)
    {
        /// <summary>
        /// The most that the Solver searches for one request when it runs in the page, in the search steps of SolverUtils.SolveWithLimit.
        /// The page stands still during a search, so it has to stay short. Nearly every request is solved and proven well within this.
        /// </summary>
        public const long SearchLimitInPage = 300_000;

        // What solver-client.js rejects a call with when the worker is ended under it.
        private const string StoppedMarker = "solver-stopped";

        private IJSObjectReference? module;
        // How often StopAsync has been called.
        private long stops;

        /// <summary>
        /// False once starting the worker has failed. From then on the Solver runs in the page.
        /// </summary>
        public bool UsesWorker { get; private set; } = true;

        /// <summary>
        /// Why the worker could not be started, if it could not.
        /// </summary>
        public string? WorkerError { get; private set; }

        /// <summary>
        /// Starts the worker if need be, and has it build what the Solver needs for a game and a progress level.
        /// Returns how long the building took, in milliseconds.
        /// </summary>
        /// <exception cref="SolverStoppedException">StopAsync was called before the answer was there.</exception>
        public async Task<int> PrepareAsync(Game game, int progressLevel)
        {
            (bool called, int milliseconds) = await CallAsync<int>("Prepare", (int)game, progressLevel);
            if (called)
            {
                return milliseconds;
            }
            // Let the page draw before it stands still.
            await Task.Delay(1);
            return SolverHost.Prepare((int)game, progressLevel);
        }

        /// <summary>
        /// Solves a request.
        /// </summary>
        /// <exception cref="SolverStoppedException">StopAsync was called before the answer was there.</exception>
        public async Task<PlanResponse> PlanAsync(PlanRequest request)
        {
            (bool called, string? json) = await CallAsync<string>("Plan", ToJson(request));
            if (called)
            {
                return ResponseFromJson(json ?? "") ?? throw new InvalidOperationException("The solver returned nothing.");
            }
            await Task.Delay(1);
            return PlannerUtils.Plan(SolverHost.GetGameData(request.Game), request with { SearchLimit = Math.Min(request.SearchLimit, SearchLimitInPage) });
        }

        /// <summary>
        /// Ends the worker and the search that it is doing, if any. The next call starts a new worker.
        /// Without a worker this does nothing: a search in the page cannot be interrupted.
        /// </summary>
        public async Task StopAsync()
        {
            stops++;
            if (module == null)
            {
                return;
            }
            try
            {
                await module.InvokeVoidAsync("stop");
            }
            catch (JSException)
            {
                // Nothing was running, then.
            }
        }

        /// <summary>
        /// Calls a method of SolverExports in the worker. Called is false if there is no worker, and the caller has to do the work itself.
        /// </summary>
        private async Task<(bool Called, T? Result)> CallAsync<T>(string method, params object?[] arguments)
        {
            if (!UsesWorker)
            {
                return (false, default);
            }
            long stopsBefore = stops;
            try
            {
                module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/solver-client.js");
                await module.InvokeVoidAsync("start");
            }
            catch (JSException exception) when (!IsStopped(exception))
            {
                UsesWorker = false;
                WorkerError = exception.Message;
                await StopAsync();
                return (false, default);
            }
            catch (JSException)
            {
                throw new SolverStoppedException();
            }

            // If the worker was stopped while it was starting, this call must not go to the next one: nobody would stop it there.
            if (stopsBefore != stops)
            {
                throw new SolverStoppedException();
            }
            try
            {
                return (true, await module.InvokeAsync<T>("call", [method, .. arguments]));
            }
            catch (JSException exception) when (IsStopped(exception))
            {
                throw new SolverStoppedException();
            }
        }

        private static bool IsStopped(JSException exception) => exception.Message.Contains(StoppedMarker, StringComparison.Ordinal);
    }
}
