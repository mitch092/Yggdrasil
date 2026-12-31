using System;

namespace Yggdrasil.Main
{
    /// <summary>
    /// The games that there is data for. Each one has its own folder under Data, and its own GameData.
    /// </summary>
    public enum Game
    {
        /// <summary>
        /// Dragon Quest Monsters: The Dark Prince.
        /// </summary>
        Dqm3 = 3,

        /// <summary>
        /// Dragon Quest Monsters: The Withered World.
        /// </summary>
        Dqm4 = 4,
    }

    public static class GameUtils
    {
        /// <summary>
        /// Every game, in release order.
        /// </summary>
        public static Game[] AllGames { get; } = [Game.Dqm3, Game.Dqm4];

        /// <summary>
        /// The name of the game's folder under Data, which is also part of the name of its embedded resources.
        /// </summary>
        public static string GetDataFolder(Game game) => game switch
        {
            Game.Dqm3 => "Dqm3",
            Game.Dqm4 => "Dqm4",
            _ => throw new ArgumentOutOfRangeException(nameof(game), game, "There is no data for this game."),
        };

        /// <summary>
        /// The short name that players use for the game.
        /// </summary>
        public static string GetShortName(Game game) => game switch
        {
            Game.Dqm3 => "DQM3",
            Game.Dqm4 => "DQM4",
            _ => throw new ArgumentOutOfRangeException(nameof(game), game, "There is no data for this game."),
        };

        /// <summary>
        /// The game's subtitle.
        /// </summary>
        public static string GetTitle(Game game) => game switch
        {
            Game.Dqm3 => "The Dark Prince",
            Game.Dqm4 => "The Withered World",
            _ => throw new ArgumentOutOfRangeException(nameof(game), game, "There is no data for this game."),
        };
    }
}
