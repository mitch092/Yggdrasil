using System;
using System.Collections.Generic;
using System.Linq;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Main
{
    public static class SolverUtils
    {
        public abstract record GameAction;
        public sealed record ScoutAction(Monster Monster) : GameAction;
        public sealed record SynthAction(Synthesis Synthesis) : GameAction;
        public sealed record History(GameAction GameAction, Node Previous);
        public sealed record Node(Inventory Inventory, History? History);

        public static Node? Solve(GameData gameData, Node rootNode, Monster targetMonster, int progressLevel)
        {
            HashSet<Synthesis>[] relevantSynths = gameData.SynthsByParent.Select(set => set.Where(synth => gameData.RelevantMonsters[targetMonster.ID].Contains(synth.Result)).ToHashSet()).ToArray();
            Monster[] scoutableMonsters = gameData.ScoutableMonsters[progressLevel].Intersect(gameData.RelevantMonsters[targetMonster.ID]).ToArray();
            Monster[] relevantMonsters = gameData.RelevantMonsters[targetMonster.ID].ToArray();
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
                bool synthsCreated = false;
                foreach (Monster monster in relevantMonsters)
                {
                    if (currentNode.Inventory[monster.ID] > 0)
                    {
                        foreach (Synthesis synthesis in relevantSynths[monster.ID])
                        {
                            if (currentNode.Inventory[synthesis.Result.ID] < Math.Max(gameData.MaxCopies[synthesis.Result.ID], 1) &&
                                currentNode.Inventory.TrySynthesize(synthesis) is Inventory newInventory)
                            {
                                int newG = currentG + 1;
                                if ((!bestG.TryGetValue(newInventory, out int lastG) || newG < lastG) && estimator.EstimateActions(newInventory) is int h)
                                {
                                    bestG[newInventory] = newG;
                                    SynthAction synthAction = new(synthesis);
                                    Node newNode = new(newInventory, new(synthAction, currentNode));
                                    int f = newG + h;
                                    queue.Enqueue((newNode, newG), (f, -newG));
                                    synthsCreated = true;
                                }
                            }
                        }
                    }
                }

                if (synthsCreated) 
                {
                    continue;
                }

                foreach (Monster monster in scoutableMonsters)
                {
                    if (currentNode.Inventory[monster.ID] < Math.Max(gameData.MaxCopies[monster.ID], 1))
                    {
                        Inventory newInventory = currentNode.Inventory.Scout(monster);
                        int newG = currentG + 1;
                        if ((!bestG.TryGetValue(newInventory, out int lastG) || newG < lastG) && estimator.EstimateActions(newInventory) is int h)
                        {
                            bestG[newInventory] = newG;
                            ScoutAction scoutAction = new(monster);
                            Node newNode = new(newInventory, new(scoutAction, currentNode));
                            int f = newG + h;
                            queue.Enqueue((newNode, newG), (f, -newG));
                        }
                    }
                }
            }

            return null;
        }

        public static IEnumerable<GameAction> Solve(GameData gameData, Dictionary<string, int> nameInventory, string targetMonsterName, int progressLevel)
        {
            if (gameData.MonstersByName.TryGetValue(targetMonsterName, out Monster? targetMonster))
            {
                Inventory inventory = gameData.MonstersByName.FromNames(nameInventory).FromDict();
                Node rootNode = new(inventory, null);
                Node? targetNode = Solve(gameData, rootNode, targetMonster, progressLevel);
                Stack<GameAction> stack = [];
                while (targetNode?.History is (GameAction gameAction, Node previous))
                {
                    stack.Push(gameAction);
                    targetNode = previous;
                }
                while (stack.TryPop(out GameAction? gameAction))
                {
                    yield return gameAction;
                }
            }
        }
    }
}
