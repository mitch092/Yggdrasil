using System.Collections.Generic;
using System.Linq;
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






        public sealed record History(GameAction GameAction, Node Previous);
        public sealed record Node(Inventory Inventory, History? History);

        public static Node? Solve(GameData gameData, Node rootNode, Monster targetMonster, int progressLevel)
        {
            HashSet<Monster> scoutableMonsters = gameData.LocationProgressIdtoScoutableMonsters[progressLevel];
            HashSet<Monster> eggOnlyMonsters = gameData.LocationProgressIdToEggOnlyMonsters[progressLevel];

            Estimator estimator = new(gameData, targetMonster, progressLevel);

            Dictionary<Inventory, int> bestG = [];
            bestG[rootNode.Inventory] = 0;

            int? rootH = estimator.EstimateActions(rootNode.Inventory);
            if (rootH == null)
            {
                return null;
            }

            PriorityQueue<(Node Node, int G), (int F, int NegativeG)> queue = new();
            queue.Enqueue((rootNode, 0), (rootH.Value, 0));

            while (queue.TryDequeue(out var entry, out var _) && entry is (Node currentNode, int currentG))
            {

                if (!bestG.TryGetValue(currentNode.Inventory, out int knownG) || currentG != knownG)
                {
                    continue;
                }

                if (currentNode.Inventory[targetMonster.ID] > 0)
                {
                    return currentNode;
                }

                HashSet<Monster> inventoryMonsters = gameData.MonsterIdToMonster.Where(monster => currentNode.Inventory[monster.ID] > 0).ToHashSet();

                foreach (GameAction gameAction in gameData.GetActions(scoutableMonsters, inventoryMonsters, eggOnlyMonsters, currentNode.Inventory, targetMonster))
                {
                    Inventory? newInventoryNullable = gameAction switch
                    {
                        AcquireAction(Monster monster, _) => currentNode.Inventory.AddMonster(monster),
                        SynthAction(Synthesis synth) => currentNode.Inventory.TrySynthesize(synth),
                        _ => null
                    };
                    if (newInventoryNullable is Inventory newInventory)
                    {
                        int newG = currentG + 1;
                        if ((!bestG.TryGetValue(newInventory, out int lastG) || newG < lastG) && estimator.EstimateActions(newInventory) is int h)
                        {
                            bestG[newInventory] = newG;
                            Node newNode = new(newInventory, new(gameAction, currentNode));
                            int f = newG + h;
                            queue.Enqueue((newNode, newG), (f, -newG));
                        }
                    }
                }
            }

            return null;
        }

        public static HashSet<GameAction> GetActions(
            this GameData gameData,
            HashSet<Monster> scoutableMonsters,
            HashSet<Monster> inventoryMonsters,
            HashSet<Monster> eggOnlyMonsters,
            Inventory inventory,
            Monster target)
        {
            HashSet<int> visited = [];
            HashSet<GameAction> actions = [];
            Queue<Monster> queue = [];
            queue.Enqueue(target);

            while (queue.TryDequeue(out Monster? monster))
            {
                //if (inventory[monster.ID] > 0)
                //{
                //    --inventory[monster.ID];
                //    continue;
                //}

                if (gameData.ResultMonsterIdToSynths[monster.ID].FirstOrDefault(synth => inventory.TrySynthesize(synth) != null) is Synthesis performableSynthesis)
                {
                    actions.Add(new SynthAction(performableSynthesis));
                }
                else if (scoutableMonsters.Contains(monster))
                {
                    actions.Add(new AcquireAction(monster, AcquireType.Scout));
                }
                else if (gameData.ResultMonsterIdToSynths[monster.ID].Count != 0)
                {
                    foreach (Synthesis synth in gameData.ResultMonsterIdToSynths[monster.ID])
                    {
                        if (visited.Add(synth.ID))
                        {
                            foreach (Monster ingredient in synth.GetIngredients())
                            {
                                queue.Enqueue(ingredient);
                            }
                        }
                    }
                }
                else if (eggOnlyMonsters.Contains(monster))
                {
                    actions.Add(new AcquireAction(monster, AcquireType.Egg));
                }
                else if (gameData.SpeciallyObtainedMonsters.Contains(monster))
                {
                    actions.Add(new AcquireAction(monster, AcquireType.Special));
                }
            }

            return actions;
        }

        public static List<GameAction> Solve(GameData gameData, Dictionary<string, int> nameInventory, string targetMonsterName, int progressLevel)
        {
            List<GameAction> actions = [];
            if (gameData.MonsterNameToMonster.TryGetValue(targetMonsterName, out Monster? targetMonster))
            {
                Inventory inventory = gameData.MonsterNameToMonster.InventoryFromNames(nameInventory).FromDict();
                Node rootNode = new(inventory, null);
                Node? targetNode = Solve(gameData, rootNode, targetMonster, progressLevel);
                while (targetNode?.History is (GameAction gameAction, Node previous))
                {
                    actions.Add(gameAction);
                    targetNode = previous;
                }
                actions.Reverse();
            }
            return actions;
        }
    }
}
