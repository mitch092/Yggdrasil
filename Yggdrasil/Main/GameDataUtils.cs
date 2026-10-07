using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static Yggdrasil.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Json.MonsterJsonUtils;
using static Yggdrasil.Json.MonsterLocationsJsonUtils;
using static Yggdrasil.Json.SynthesesJsonUtils;

namespace Yggdrasil.Main
{
    public static partial class GameDataUtils
    {
        public sealed record Monster(int ID, string Name, FamilyType Family, RankType Rank);

        public abstract record Ingredients;
        public sealed record Parents : Ingredients
        {
            public Monster Parent1 { get; }
            public Monster Parent2 { get; }

            public Parents(Monster parent1, Monster parent2)
            {
                (Parent1, Parent2) = parent1.ID < parent2.ID ? (parent1, parent2) : (parent2, parent1);
            }
        }
        public sealed record Grandparents : Ingredients
        {
            public Monster Grandparent1 { get; }
            public Monster Grandparent2 { get; }
            public Monster Grandparent3 { get; }
            public Monster Grandparent4 { get; }

            public Grandparents(Monster grandparent1, Monster grandparent2, Monster grandparent3, Monster grandparent4)
            {
                if (grandparent1.ID > grandparent2.ID)
                {
                    (grandparent1, grandparent2) = (grandparent2, grandparent1);
                }
                if (grandparent3.ID > grandparent4.ID)
                {
                    (grandparent3, grandparent4) = (grandparent4, grandparent3);
                }
                if (grandparent1.ID > grandparent3.ID)
                {
                    (grandparent1, grandparent3) = (grandparent3, grandparent1);
                }
                if (grandparent2.ID > grandparent4.ID)
                {
                    (grandparent2, grandparent4) = (grandparent4, grandparent2);
                }
                if (grandparent2.ID > grandparent3.ID)
                {
                    (grandparent2, grandparent3) = (grandparent3, grandparent2);
                }

                Grandparent1 = grandparent1;
                Grandparent2 = grandparent2;
                Grandparent3 = grandparent3;
                Grandparent4 = grandparent4;
            }
        }

        public sealed record Synthesis(Ingredients Ingredients, Monster Result);

        public sealed record GameData(
            // Array of size 526.
            // Given the Monster's ID, find its record.
            Monster[] MonstersbyId,

            // Given the Monster's name, find its record.
            Dictionary<string, Monster> MonstersByName,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that produce Monster.
            // i.e. King Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] SynthsByResult,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that consume Monster.
            // i.e. Behemoth Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] SynthsByParent,

            // Array of size 526.
            // Given the Monster's ID, returns every Monster that is part of its entire, concrete synthesis graph (aka, all of its possible ancestors).
            HashSet<Synthesis>[] RelevantMonsters,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can be scouted at that point in the game.
            HashSet<Monster>[] ScoutableMonsters);

        public static IEnumerable<Monster> ToMonsters(this IEnumerable<MonsterJson> monstersJson)
        {
            foreach (var monsterJson in monstersJson)
            {
                if (monsterJson.Number is int monsterId)
                {
                    FamilyType family = (FamilyType)monsterJson.FamilyId;
                    if (Enum.IsDefined(family))
                    {
                        RankType rank = (RankType)monsterJson.RankId;
                        if (Enum.IsDefined(rank))
                        {
                            yield return new(monsterId - 1, monsterJson.Name, family, rank);
                        }
                    }
                }
            }
        }

        public static Monster[] CreateMonsters(this IEnumerable<MonsterJson> monstersJson) =>
            monstersJson
            .ToMonsters()
            .OrderBy(monster => monster.ID)
            .DistinctBy(monster => monster.ID)
            .ToArray();

        public static Synthesis? GetGrandparentSynthesis(this GrandparentSynthesisJson quadSynth, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            if (monstersByName.GetValueOrDefault(quadSynth.Parent1) is Monster parent1 &&
                monstersByName.GetValueOrDefault(quadSynth.Parent2) is Monster parent2 &&
                monstersByName.GetValueOrDefault(quadSynth.Parent3) is Monster parent3 &&
                monstersByName.GetValueOrDefault(quadSynth.Parent4) is Monster parent4 &&
                monstersByName.GetValueOrDefault(quadSynth.Result) is Monster result)
            {
                Grandparents grandparents = new(parent1, parent2, parent3, parent4);
                return new(grandparents, result);
            }
            return default;
        }


        [GeneratedRegex(@"\A\s*(\S+)\s+Family\s*\((\S+)\)\s*\z")]
        public static partial Regex FamilyRankRegex();

        public static (FamilyType Family, RankType Rank)? GetFamilyRank(string synthesis)
        {
            Match match = FamilyRankRegex().Match(synthesis);
            if (match.Success &&
                Enum.TryParse(match.Groups[1].Value, out FamilyType family) &&
                Enum.TryParse(match.Groups[2].Value, out RankType rank))
            {
                return (family, rank);
            }
            return default;
        }

        public static IEnumerable<Monster> GetMatches(this IEnumerable<Monster> allMonsters, FamilyType family, RankType rank) =>
            allMonsters.Where(monster => family == monster.Family && (rank == RankType.Any || rank == monster.Rank));

        public static IEnumerable<Parents> GetMatches(this IEnumerable<Monster> allMonsters, FamilyType family1, FamilyType family2, RankType rank)
        {
            foreach (Monster monster1 in allMonsters)
            {
                if (monster1.Family == family1)
                {
                    foreach (Monster monster2 in allMonsters)
                    {
                        if (monster2.Family == family2)
                        {
                            if (monster1.Rank == rank || monster2.Rank == rank)
                            {
                                yield return new Parents(monster1, monster2);
                            }
                        }
                    }
                }
            }
        }

        public static IEnumerable<Synthesis> GetAllParentSyntheses(this ParentSynthesisJson parentFusionJson, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            if (monstersByName.GetValueOrDefault(parentFusionJson.Result) is Monster result)
            {
                if (monstersByName.GetValueOrDefault(parentFusionJson.Parent1) is Monster parent1)
                {
                    if (monstersByName.GetValueOrDefault(parentFusionJson.Parent2) is Monster parent2)
                    {
                        yield return new Synthesis(new Parents(parent1, parent2), result);
                    }
                    else if (GetFamilyRank(parentFusionJson.Parent2) is (FamilyType family, RankType rank))
                    {
                        foreach (Monster familyRankMatch in monstersByName.Values.GetMatches(family, rank))
                        {
                            yield return new Synthesis(new Parents(parent1, familyRankMatch), result);
                        }
                    }
                }
                else if (GetFamilyRank(parentFusionJson.Parent1) is (FamilyType family, RankType rank))
                {
                    if (monstersByName.GetValueOrDefault(parentFusionJson.Parent2) is Monster parent2)
                    {
                        foreach (Monster familyRankMatch in monstersByName.Values.GetMatches(family, rank))
                        {
                            yield return new Synthesis(new Parents(parent2, familyRankMatch), result);
                        }
                    }
                    else if (GetFamilyRank(parentFusionJson.Parent2) is (FamilyType family2, RankType _))
                    {
                        foreach (Parents parents in monstersByName.Values.GetMatches(family, family2, rank))
                        {
                            yield return new Synthesis(parents, result);
                        }
                    }
                }
            }
        }

        public static IEnumerable<Synthesis> CreateAllSyntheses(this IEnumerable<SynthesisJson> syntheses, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            foreach (SynthesisJson synth in syntheses)
            {
                if (synth is ParentSynthesisJson parentSynth)
                {
                    foreach (Synthesis parentFusion in parentSynth.GetAllParentSyntheses(monstersByName))
                    {
                        yield return parentFusion;
                    }
                }
                else if (synth is GrandparentSynthesisJson quadSynth &&
                    quadSynth.GetGrandparentSynthesis(monstersByName) is Synthesis grandparentSynthesis)
                {
                    yield return grandparentSynthesis;
                }
            }
        }

        public static bool InBounds<T>(this ICollection<T> collection, int index) => 0 <= index && index < collection.Count;

        public static HashSet<T>[] CreateEmptySets<T>(int count)
        {
            HashSet<T>[] sets = new HashSet<T>[count];
            for (int i = 0; i != count; ++i)
            {
                sets[i] = new HashSet<T>();
            }
            return sets;
        }

        public static HashSet<Synthesis>[] GetSynthsByResult(this IEnumerable<Synthesis> synths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in synths)
            {
                if (synthSets.InBounds(synth.Result.ID))
                {
                    synthSets[synth.Result.ID].Add(synth);
                }
            }
            return synthSets;
        }

        public static HashSet<Synthesis>[] GetSynthsByParent(this IEnumerable<Synthesis> synths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in synths)
            {
                if (synth.Ingredients is Parents parents)
                {
                    if (synthSets.InBounds(parents.Parent1.ID))
                    {
                        synthSets[parents.Parent1.ID].Add(synth);
                    }
                    if (synthSets.InBounds(parents.Parent2.ID))
                    {
                        synthSets[parents.Parent2.ID].Add(synth);
                    }
                }
                else if (synth.Ingredients is Grandparents grandparents)
                {
                    if (synthSets.InBounds(grandparents.Grandparent1.ID))
                    {
                        synthSets[grandparents.Grandparent1.ID].Add(synth);
                    }
                    if (synthSets.InBounds(grandparents.Grandparent2.ID))
                    {
                        synthSets[grandparents.Grandparent2.ID].Add(synth);
                    }
                    if (synthSets.InBounds(grandparents.Grandparent3.ID))
                    {
                        synthSets[grandparents.Grandparent3.ID].Add(synth);
                    }
                    if (synthSets.InBounds(grandparents.Grandparent4.ID))
                    {
                        synthSets[grandparents.Grandparent4.ID].Add(synth);
                    }
                }
            }
            return synthSets;
        }

        public static GameData CreateGameData(
            IEnumerable<MonsterLocationJson> monsterLocationsJson,
            IEnumerable<SynthesisJson> synthesesJson,
            IEnumerable<MonsterJson> monstersJson,
            IEnumerable<LocationProgression> locationProgressionsJson)
        {
            Monster[] monstersById = monstersJson.CreateMonsters();
            Dictionary<string, Monster> monstersByName = monstersById.ToDictionary(monster => monster.Name);

            List<Synthesis> allSynths = synthesesJson.CreateAllSyntheses(monstersByName).Distinct().ToList();
            HashSet<Synthesis>[] synthsByResult = allSynths.GetSynthsByResult(monstersById.Length);
            HashSet<Synthesis>[] synthsByParent = allSynths.GetSynthsByParent(monstersById.Length);

            throw new NotImplementedException();
        }
    }
}
