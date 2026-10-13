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

        public sealed record History<T>(T Node, History<T>? Previous);

        public sealed record Node(Inventory Inventory, History<GameAction>? History);

        public static Node? Solve(GameData gameData, Node rootNode, Monster targetMonster, int progressLevel)
        {
            HashSet<Synthesis>[] relevantSynths = gameData.SynthsByParent.Select(set => set.Where(synth => gameData.RelevantMonsters[targetMonster.ID].Contains(synth.Result)).ToHashSet()).ToArray();
            Monster[] scoutableMonsters = gameData.ScoutableMonsters[progressLevel].Intersect(gameData.RelevantMonsters[targetMonster.ID]).ToArray();

            HashSet<Inventory> visitedNodes = [rootNode.Inventory];
            Queue<Node> queue = [];
            queue.Enqueue(rootNode);

            while (queue.TryDequeue(out Node? currentNode))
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
                                if (visitedNodes.Add(newInventory))
                                {
                                    SynthAction synthAction = new(synthesis);
                                    History<GameAction> history = new(synthAction, currentNode.History);
                                    Node newNode = new(newInventory, history);
                                    queue.Enqueue(newNode);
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
                        if (visitedNodes.Add(newInventory))
                        {
                            ScoutAction scoutAction = new(monster);
                            History<GameAction> history = new(scoutAction, currentNode.History);
                            Node newNode = new(newInventory, history);
                            queue.Enqueue(newNode);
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
                History<GameAction>? history = targetNode?.History;
                while (history != null)
                {
                    stack.Push(history.Node);
                    history = history.Previous;
                }
                while (stack.TryPop(out GameAction? gameAction))
                {
                    yield return gameAction;
                }
            }
        }
    }
}
