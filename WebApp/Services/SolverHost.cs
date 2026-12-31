using System;
using System.Collections.Generic;
using System.Diagnostics;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.PlannerUtils;

namespace WebApp.Services
{
    /// <summary>
    /// Runs the Solver for whoever hosts it: the web worker (through SolverExports), or the page itself when no worker can be started.
    /// It keeps the GameData of each game that it has been asked about, because building one takes far longer than a typical request.
    /// </summary>
    public static class SolverHost
    {
        private static readonly Dictionary<Game, GameData> s_games = [];

        public static GameData GetGameData(Game game)
        {
            if (!s_games.TryGetValue(game, out GameData? gameData))
            {
                gameData = GameDataUtils.GetGameData(game);
                s_games[game] = gameData;
            }
            return gameData;
        }

        public static string Plan(string requestJson)
        {
            PlanRequest request = RequestFromJson(requestJson) ?? throw new ArgumentException("The request is empty.", nameof(requestJson));
            return ToJson(PlannerUtils.Plan(GetGameData(request.Game), request));
        }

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
