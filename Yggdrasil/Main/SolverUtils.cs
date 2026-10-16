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
            Estimator estimator = new(gameData, targetMonster, progressLevel);

            Dictionary<Inventory, int> visitedNodes = [];
            visitedNodes[rootNode.Inventory] = 0;

            PriorityQueue<Node, int> queue = new();
            queue.Enqueue(rootNode, 0);

            while (queue.TryDequeue(out Node? currentNode, out int actionCount))
            {
                if (currentNode.Inventory[targetMonster.ID] > 0)
                {
                    return currentNode;
                }

                foreach (Monster monster in gameData.RelevantMonsters[targetMonster.ID])
                {
                    if (currentNode.Inventory[monster.ID] > 0)
                    {
                        foreach (Synthesis synthesis in relevantSynths[monster.ID])
                        {
                            if (currentNode.Inventory[synthesis.Result.ID] < Math.Max(gameData.MaxCopies[synthesis.Result.ID], 1) &&
                                currentNode.Inventory.TrySynthesize(synthesis) is Inventory newInventory)
                            {
                                int? estimate = estimator.EstimateActions(newInventory);
                                if (estimate != null) 
                                {
                                    int newActionCount = actionCount + estimate.Value;
                                    if (!visitedNodes.TryGetValue(newInventory, out int lastActionCount) || newActionCount < lastActionCount)
                                    {
                                        SynthAction synthAction = new(synthesis);
                                        Node newNode = new(newInventory, new(synthAction, currentNode));
                                        queue.Enqueue(newNode, newActionCount);
                                    }
                                }                                
                            }
                        }
                    }
                }

                foreach (Monster monster in scoutableMonsters)
                {
                    if (currentNode.Inventory[monster.ID] < Math.Max(gameData.MaxCopies[monster.ID], 1))
                    {
                        Inventory newInventory = currentNode.Inventory.Scout(monster);
                        int? estimate = estimator.EstimateActions(newInventory);
                        if (estimate != null) 
                        {
                            int newActionCount = actionCount + estimate.Value;
                            if (!visitedNodes.TryGetValue(newInventory, out int lastActionCount) || newActionCount < lastActionCount)
                            {
                                ScoutAction scoutAction = new(monster);
                                Node newNode = new(newInventory, new(scoutAction, currentNode));
                                queue.Enqueue(newNode, newActionCount);
                            }
                        }                      
                    }
                }
            }

            return default;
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
