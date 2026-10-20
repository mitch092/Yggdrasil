using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Main
{
    public static class SolverUtils
    {
        public enum AcquireType
        {
            Scout,
            Egg,
            Special
        }
        public abstract record GameAction;
        public sealed record AcquireAction(Monster Monster, AcquireType AcquireType) : GameAction;
        public sealed record SynthAction(Synthesis Synthesis) : GameAction;

        public sealed record History(GameAction GameAction, Node Previous);
        public sealed record Node(Inventory Inventory, History? History);

        public static Node? Solve(GameData gameData, Node rootNode, Monster targetMonster, int progressLevel)
        {
            HashSet<Monster> scoutableMonsters = gameData.ScoutableMonsters[progressLevel];
            HashSet<Monster> eggOnlyMonsters = gameData.EggOnlyMonsters[progressLevel];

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

                HashSet<Monster> inventoryMonsters = gameData.MonstersbyId.Where(monster => currentNode.Inventory[monster.ID] > 0).ToHashSet();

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
            int cap = gameData.MonstersbyId.Max(monster => inventory[monster.ID]) + 1;
            HashSet<GameAction> actions = [];
            Dictionary<Monster, int> explored = [];
            Queue<(Monster Monster, int Needed)> queue = [];
            queue.Enqueue((target, 1));

            while (queue.TryDequeue(out var entry))
            {
                (Monster monster, int needed) = entry;
                int deficit = needed - inventory[monster.ID];

                if (deficit <= 0)
                {
                    continue;
                }

                if (explored.TryGetValue(monster, out int seen) && seen >= needed)
                {
                    continue;
                }
                explored[monster] = needed;

                if (gameData.SynthsByResult[monster.ID].FirstOrDefault(synth => inventory.TrySynthesize(synth) != null) is Synthesis performableSynthesis)
                {
                    actions.Add(new SynthAction(performableSynthesis));
                }
                else if (scoutableMonsters.Contains(monster))
                {
                    actions.Add(new AcquireAction(monster, AcquireType.Scout));
                }
                else if (gameData.SynthsByResult[monster.ID].Count != 0)
                {
                    foreach (Synthesis synth in gameData.SynthsByResult[monster.ID])
                    {
                        foreach ((Monster ingredient, int perCraft) in synth.IngredientCounts())
                        {
                            //queue.Enqueue((ingredient, Math.Min(perCraft * deficit, cap)));
                            queue.Enqueue((ingredient, perCraft * deficit));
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
            if (gameData.MonstersByName.TryGetValue(targetMonsterName, out Monster? targetMonster))
            {
                Inventory inventory = gameData.MonstersByName.InventoryFromNames(nameInventory).FromDict();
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
