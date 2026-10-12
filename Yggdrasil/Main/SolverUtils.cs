using System.Collections.Generic;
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

        public static IEnumerable<Node> CreateNeighbors(GameData gameData, Node currentNode, Monster targetMonster, int progressLevel)
        {
            foreach (Monster monster in gameData.MonstersbyId)
            {
                if (currentNode.Inventory[monster.ID] > 0)
                {
                    foreach (Synthesis synthesis in gameData.SynthsByParent[monster.ID])
                    {
                        if (gameData.RelevantMonsters[targetMonster.ID].Contains(synthesis.Result) &&
                            currentNode.Inventory[synthesis.Result.ID] < gameData.MaxCopies[synthesis.Result.ID] &&
                            currentNode.Inventory.TrySynthesize(synthesis) is Inventory newInventory)
                        {
                            SynthAction synthAction = new(synthesis);
                            History<GameAction> history = new(synthAction, currentNode.History);
                            Node newNode = new(newInventory, history);
                            yield return newNode;
                        }
                    }
                }
            }

            foreach (Monster monster in gameData.ScoutableMonsters[progressLevel])
            {
                if (gameData.RelevantMonsters[targetMonster.ID].Contains(monster) &&
                    currentNode.Inventory[monster.ID] < gameData.MaxCopies[monster.ID])
                {
                    Inventory newInventory = currentNode.Inventory.Scout(monster);
                    ScoutAction scoutAction = new(monster);
                    History<GameAction> history = new(scoutAction, currentNode.History);
                    Node newNode = new(newInventory, history);
                    yield return newNode;
                }
            }
        }

        public static Node? Solve(GameData gameData, Dictionary<Monster, int> heapDictionary, Monster targetMonster, int progressLevel)
        {
            Inventory inventory = heapDictionary.FromDict();
            Node rootNode = new(inventory, null);

            HashSet<Inventory> visitedNodes = [rootNode.Inventory];
            Queue<Node> queue = [];
            queue.Enqueue(rootNode);

            while (queue.TryDequeue(out Node? currentNode))
            {
                if (currentNode.Inventory[targetMonster.ID] > 0)
                {
                    return currentNode;
                }

                foreach (Node neighbor in CreateNeighbors(gameData, currentNode, targetMonster, progressLevel)) 
                {
                    if (visitedNodes.Add(neighbor.Inventory)) 
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return default;
        }

        public static IEnumerable<GameAction> Solve(GameData gameData, Dictionary<string, int> nameInventory, string targetMonsterName, int progressLevel)
        {
            if (gameData.MonstersByName.TryGetValue(targetMonsterName, out Monster? targetMonster))
            {
                Dictionary<Monster, int> inventory = gameData.MonstersByName.CreateInventory(nameInventory);
                Node? node = Solve(gameData, inventory, targetMonster, progressLevel);

                Stack<GameAction> stack = [];
                History<GameAction>? history = node?.History;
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
