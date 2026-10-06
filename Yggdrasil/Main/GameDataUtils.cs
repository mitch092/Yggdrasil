using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using static Yggdrasil.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Json.MonsterJsonUtils;
using static Yggdrasil.Json.MonsterLocationsJsonUtils;
using static Yggdrasil.Json.SynthesesJsonUtils;

namespace Yggdrasil.Main
{
    public static class GameDataUtils
    {
        public sealed record Monster(int ID, string Name, FamilyType Family, RankType Rank);

        public abstract record Ingredients;
        public sealed record Parents
        {
            public Monster A { get; }
            public Monster B { get; }

            public Parents(Monster a, Monster b)
            {
                (A, B) = a.ID < b.ID ? (a, b) : (b, a);
            }
        }
        public sealed record Grandparents
        {
            public Monster A { get; }
            public Monster B { get; }
            public Monster C { get; }
            public Monster D { get; }

            public Grandparents(Monster a, Monster b, Monster c, Monster d)
            {
                if (a.ID > b.ID) 
                {
                    (a, b) = (b, a);
                }
                if (c.ID > d.ID) 
                {
                    (c, d) = (d, c);
                }
                if (a.ID > c.ID) 
                {
                    (a, c) = (c, a);
                }
                if (b.ID > d.ID) 
                {
                    (b, d) = (d, b);
                }
                if (b.ID > c.ID) 
                {
                    (b, c) = (c, b);
                }

                A = a;
                B = b;
                C = c;
                D = d;
            }
        }

        public sealed record Fusion(Ingredients Ingredients, Monster Result);

        public sealed record GameData(
            // Array of size 526.
            // Given the Monster's ID, find its record.
            Monster[] MonstersbyId,

            // Given the Monster's name, find its record.
            FrozenDictionary<string, Monster> MonstersByName,

            // Array of size 526.
            // Given the Monster's ID, find all fusions that produce Monster.
            // i.e. King Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            FrozenSet<Fusion>[] FusionsByResult,

            // Array of size 526.
            // Given the Monster's ID, find all fusions that consume Monster.
            // i.e. Behemoth Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            FrozenSet<Fusion>[] FusionsByParent,

            // Array of size 526.
            // Given the Monster's ID, returns every Monster that is part of its entire, concrete fusion graph (aka, all of its possible ancestors).
            FrozenSet<Fusion>[] RelevantMonsters,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can be scouted at that point in the game.
            FrozenSet<Monster>[] ScoutableMonsters);

        public static Monster[] CreateMonsters(this IEnumerable<MonsterJson> monstersJson) => 
            monstersJson
            .Where(monster => monster.Number != null)
            .Select(monster => new Monster(monster.Number!.Value - 1, monster.Name, (FamilyType)monster.FamilyId, (RankType)monster.RankId))
            .OrderBy(monster => monster.ID)
            .ToArray();

        public static GameData CreateGameData(
            IEnumerable<MonsterLocationJson> monsterLocationsJson,
            IEnumerable<SynthesisJson> synthesesJson,
            IEnumerable<MonsterJson> monstersJson,
            IEnumerable<LocationProgression> locationProgressionsJson) 
        {
            Monster[] monsters = monstersJson.CreateMonsters();




            throw new NotImplementedException();
        }
    }
}
