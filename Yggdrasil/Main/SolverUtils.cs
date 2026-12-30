using System;
using System.Collections.Generic;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Main
{
    public static class SolverUtils
    {
        public enum AcquireType
        {
            /// <summary>
            /// This is an action in which a player scouts one Monster. The Monster is added to the player's Inventory.
            /// The more copies of a certain Monster the player has in their inventory, the harder it gets to scout more copies of that Monster.
            /// </summary>
            Scout,

            /// <summary>
            /// This is an action in which a player searches for an egg that contains a Monster.
            /// This should only ever be used for Monsters that are required as Ingredients for Syntheses, but could only be acquired from eggs, and from no other method.
            /// Example Monster: Ethereal Serpent. Cannot be synthesized (no recipe), and cannot be scouted (no location). But is in eggs.
            /// </summary>
            Egg,

            /// <summary>
            /// This is an action in which a player does something special to obtain a monster.
            /// Fuzzy is the only monster that is obtained this way.
            /// This is basically a catch-all for any monster that cannot be obtained from scouting, fusion, or eggs, at any point in the game.
            /// </summary>
            Special
        }

        /// <summary>
        /// An in game action.
        /// </summary>
        public abstract record GameAction;

        /// <summary>
        /// This is an action in which the player acquires a monster through some method.
        /// </summary>
        /// <param name="Monster"></param>
        /// <param name="AcquireType"></param>
        public sealed record AcquireAction(Monster Monster, AcquireType AcquireType) : GameAction;

        /// <summary>
        /// This is an action in which a player synthesizes either 2 or 4 Ingredient Monsters to create a new Result Monster.
        /// The ingredients are consumed from the Inventory and the Result is added to the Inventory.
        /// </summary>
        /// <param name="Synthesis"></param>
        public sealed record SynthAction(Synthesis Synthesis) : GameAction;

        /// <summary>
        /// Given the GameData record, an inventory, a target monster and the current progress level,
        /// returns the shortest possible list of actions that the player would have to do to create the target monster, in the exact order that the player would have to do them.
        /// The actions should be ordered such that SynthActions are done as early as possible. This is because scouting the same Monster gets harder in the game, the more copies of that Monster the player already has in their inventory.
        /// If the targetMonster is already in the inventory, returns an empty list.
        /// If the targetMonster cannot be created at the current progressLevel, also returns an empty list. 
        /// An example of this: Metal King Slime cannot be made at the start of the game, as Metal Slimes cannot be scouted at progressLevel 0. However, Metal Slimes can be scouted at later progressLevels.
        /// </summary>
        /// <param name="gameData">A record containing pre-computed data structures designed to make this Solve method fast.</param>
        /// <param name="inventory">Contains the monsters the player currently has. I.e. 2 King Slimes, 1 Slime, 3 Platypunks</param>
        /// <param name="targetMonster">Contains the monster the player wants to add to their inventory. I.e., Zoma</param>
        /// <param name="progressLevel">Contains an int between 0 and 34 inclusive, that represents the current progress level in the game.</param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public static List<GameAction> Solve(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel)
        {
            progressLevel = Math.Clamp(progressLevel, 0, 34);
            HashSet<Monster> scoutableMonsters = gameData.LocationProgressIdtoScoutableMonsters[progressLevel];
            HashSet<Monster> eggOnlyMonsters = gameData.LocationProgressIdToEggOnlyMonsters[progressLevel];
            HashSet<Monster> specialObtainMonsters = gameData.SpeciallyObtainedMonsters;

            // Implement this.

            throw new NotImplementedException();
        }
    }
}
