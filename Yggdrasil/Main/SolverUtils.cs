using System;
using System.Collections.Generic;
using System.Text;
using Yggdrasil.Json;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Main
{
    public static class SolverUtils
    {
        public abstract record GameAction;
        public sealed record ScoutAction(Monster Monster);
        public sealed record SynthAction(Synthesis Synthesis);

        public sealed record History<T>(T Node, History<T>? Previous);

        public sealed record Node(Inventory Inventory, History<GameAction>? History);        

        public static IEnumerable<Node> CreateNeighbors(GameData gameData, Node currentNode) 
        {
            throw new NotImplementedException();
        }

        public static List<GameAction> Solve(Dictionary<string, int> inventory, string targetMonster, int progressLevel)
        {
            throw new NotImplementedException();
        }
    }
}
