using System;
using System.Diagnostics;
using Yggdrasil.Games;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.PlannerUtils;

namespace WebApp.Services
{
    /// <summary>
    /// Runs the Solver for whoever hosts it: the web worker (through SolverExports), or the page itself when no worker can be started.
    /// </summary>
    public static class SolverHost
    {
        /// <summary>
        /// The data of a game, which is part of the program: it was made when the program was built (Yggdrasil.Games), and is the same object every time.
        /// </summary>
        public static GameData GetGameData(Game game) => BakedGames.GetGameData(game);

        public static string Plan(string requestJson)
        {
            PlanRequest request = RequestFromJson(requestJson) ?? throw new ArgumentException("The request is empty.", nameof(requestJson));
            return ToJson(PlannerUtils.Plan(GetGameData(request.Game), request));
        }

        /// <summary>
        /// Has the Solver put together what it needs for a game and a progress level before the first request comes, and returns how many milliseconds that took.
        /// Nothing is worked out for it: the game is constants of the program, and this is where the SolverIndex copies and arranges its share of them.
        /// </summary>
        public static int Prepare(int game, int progressLevel)
        {
            Stopwatch watch = Stopwatch.StartNew();
            if (Enum.IsDefined((Game)game))
            {
                SolverIndex index = GetGameData((Game)game).SolverIndex;
                if (index.ScratchCosts.Length > 0)
                {
                    _ = index.ScratchCosts[Math.Clamp(progressLevel, 0, index.ScratchCosts.Length - 1)];
                }
            }
            return (int)watch.ElapsedMilliseconds;
        }
    }
}
