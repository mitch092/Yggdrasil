using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Yggdrasil.Json;
using static Yggdrasil.Json.EggGradeUnlockJsonUtils;
using static Yggdrasil.Json.EggTypeJsonUtils;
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

        public sealed record Synthesis(int ID, Ingredients Ingredients, Monster Result)
        {
            public Synthesis(Ingredients Ingredients, Monster Result) : this(0, Ingredients, Result) { }
        }

        public sealed record GameData(
            // Array of size 526.
            // Given the Monster's ID, find its record.
            Monster[] MonstersbyId,

            // Dictionary of size 526.
            // Given the Monster's name, find its record.
            Dictionary<string, Monster> MonstersByName,

            // Array of size 166307.
            // Given the Synthesis's ID, find its record.
            Synthesis[] SynthesesById,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that produce Monster.
            // i.e. King Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] SynthsByResult,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that consume Monster.
            // i.e. Behemoth Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] SynthsByParent,

            // Array of size 526
            // Given the Monster's ID, returns all of its possible parents or grandparents.
            HashSet<Monster>[] DependenciesByResult,

            // Array of size 526.
            // Given the Monster's ID, returns every Monster that is part of its entire, concrete synthesis graph (aka, all of its possible ancestors).
            HashSet<Monster>[] RelevantMonsters,

            // Array of size 526,
            // Given the Monster's ID, returns the max copies needed, out of all fusions that consume that Monster.
            int[] MaxCopies,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can be scouted at that point in the game.
            HashSet<Monster>[] ScoutableMonsters,

             // Array of size 35.
             // Given the LocationProgress ID, returns all Monsters that can only be acquired from eggs at that point in the game.
             HashSet<Monster>[] EggOnlyMonsters,
             
             // Set of all Monsters that are not obtained through scouting, synthesizing, or eggs.
             HashSet<Monster> SpeciallyObtainedMonsters);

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
            allMonsters.Where(monster => family == monster.Family && monster.Rank <= rank);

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
                            if ((monster1.Rank == rank && monster2.Rank <= rank) || (monster1.Rank <= rank && monster2.Rank == rank))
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
                        foreach (Monster familyRankMatch in monstersByName.Values.GetMatches(family, parent1.Rank))
                        {
                            yield return new Synthesis(new Parents(parent1, familyRankMatch), result);
                        }
                    }
                }
                else if (GetFamilyRank(parentFusionJson.Parent1) is (FamilyType family, RankType rank))
                {
                    if (monstersByName.GetValueOrDefault(parentFusionJson.Parent2) is Monster parent2)
                    {
                        foreach (Monster familyRankMatch in monstersByName.Values.GetMatches(family, parent2.Rank))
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

        public static bool PruneRedundant(Synthesis synth) => synth.GetIngredients().All(monster => monster != synth.Result);

        public static bool InBounds<T>(this ICollection<T> collection, int index) => 0 <= index && index < collection.Count;

        public static HashSet<T>[] CreateEmptySets<T>(int count)
        {
            HashSet<T>[] sets = new HashSet<T>[count];
            for (int i = 0; i != count; ++i)
            {
                sets[i] = [];
            }
            return sets;
        }

        public static bool AddSynth(this HashSet<Synthesis>[] synthSets, Monster key, Synthesis value) =>
            synthSets.InBounds(key.ID) && synthSets[key.ID] != null && synthSets[key.ID].Add(value);

        public static HashSet<Synthesis>[] GetSynthsByResult(this IEnumerable<Synthesis> synths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in synths)
            {
                synthSets.AddSynth(synth.Result, synth);
            }
            return synthSets;
        }

        public static HashSet<Synthesis>[] GetSynthsByParent(this IEnumerable<Synthesis> synths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in synths)
            {
                foreach (Monster monster in GetIngredients(synth))
                {
                    synthSets.AddSynth(monster, synth);
                }
            }
            return synthSets;
        }

        public static IEnumerable<Monster> GetIngredients(this Synthesis synthesis)
        {
            if (synthesis.Ingredients is Parents parents)
            {
                yield return parents.Parent1;
                yield return parents.Parent2;
            }
            else if (synthesis.Ingredients is Grandparents grandparents)
            {
                yield return grandparents.Grandparent1;
                yield return grandparents.Grandparent2;
                yield return grandparents.Grandparent3;
                yield return grandparents.Grandparent4;
            }
        }

        public static HashSet<Monster> FlattenSyntheses(IEnumerable<Synthesis> syntheses) => syntheses.SelectMany(GetIngredients).ToHashSet();

        public static HashSet<Monster> GetAllRelevantMonsters(IReadOnlyList<HashSet<Monster>> monsters, Monster monster)
        {
            HashSet<Monster> relevantMonsters = [monster];
            Queue<Monster> queue = [];
            queue.Enqueue(monster);
            while (queue.TryDequeue(out Monster? currentMonster))
            {
                foreach (Monster ancestor in monsters[currentMonster.ID])
                {
                    if (relevantMonsters.Add(ancestor))
                    {
                        queue.Enqueue(ancestor);
                    }
                }
            }
            return relevantMonsters;
        }

        public static int GetMaxCopies(HashSet<Synthesis>[] synthsByParent, Monster monster)
        {
            Dictionary<Synthesis, int> copies = [];
            foreach (Synthesis synth in synthsByParent[monster.ID])
            {
                foreach (Monster parent in synth.GetIngredients())
                {
                    if (parent.ID == monster.ID)
                    {
                        copies[synth] = copies.GetValueOrDefault(synth, 0) + 1;
                    }
                }
            }
            return copies.Values.DefaultIfEmpty(0).Max();
        }

        /// <summary>
        /// Returns all monsters that can be scouted in each area.
        /// </summary>
        /// <param name="monstersByName"></param>
        /// <param name="locationProgressionsJson"></param>
        /// <param name="monsterLocationsJson"></param>
        /// <returns></returns>
        public static HashSet<Monster>[] GetMonstersPerLocation(Dictionary<string, Monster> monstersByName, IEnumerable<LocationProgression> locationProgressionsJson, IEnumerable<MonsterLocationJson> monsterLocationsJson)
        {
            Dictionary<string, LocationProgression> locationsByName = locationProgressionsJson.ToDictionary(location => location.Location);
            Dictionary<LocationProgression, HashSet<Monster>> monstersByLocation = locationProgressionsJson.ToDictionary(key => key, val => new HashSet<Monster>());

            foreach (MonsterLocationJson monsterLocationJson in monsterLocationsJson)
            {
                if (monstersByName.TryGetValue(monsterLocationJson.Monster, out Monster? monster))
                {
                    foreach (LocationJson locationJson in monsterLocationJson.Locations)
                    {
                        if (locationsByName.TryGetValue(locationJson.Location, out LocationProgression? locationProgression))
                        {
                            if (monstersByLocation.TryGetValue(locationProgression, out HashSet<Monster>? monsters))
                            {
                                monsters.Add(monster);
                            }
                        }
                    }
                }
            }

            return monstersByLocation.OrderBy(tuple => tuple.Key.UnlockOrder).Select(tuple => tuple.Value).ToArray();
        }

        public static HashSet<Monster>[] UnionSets(this IEnumerable<HashSet<Monster>> monsterSets)
        {
            List<HashSet<Monster>> unionedSets = [];
            foreach (HashSet<Monster> monsterSet in monsterSets)
            {
                HashSet<Monster> latestSet = new(unionedSets.LastOrDefault([]));
                latestSet.UnionWith(monsterSet);
                unionedSets.Add(latestSet);
            }
            return unionedSets.ToArray();
        }

        /// <summary>
        /// These are Monsters that cannot be scouted or synthesized.
        /// This means they either come from eggs only, or are acquired in a special way.
        /// </summary>
        /// <param name="monstersById"></param>
        /// <param name="scoutableMonsters"></param>
        /// <param name="synthsByResult"></param>
        /// <returns></returns>
        public static HashSet<Monster> GetSpecialMonsters(Monster[] monstersById, HashSet<Monster>[] scoutableMonsters, HashSet<Synthesis>[] synthsByResult) =>
            monstersById
            .Where(monster => !scoutableMonsters.Last().Contains(monster))
            .Where(monster => synthsByResult[monster.ID].Count == 0)
            .ToHashSet();

        public static HashSet<Monster>[] GetEggOnlyPerLocation(
            HashSet<Monster> special, 
            IEnumerable<LocationProgression> locationProgressionsJson, 
            IEnumerable<MonsterJson> monstersJson, 
            IEnumerable<EggTypeJson> eggTypes,
            IEnumerable<EggGradeUnlockJson> eggGradeUnlocks)
        {
            Dictionary<string, LocationProgression> locationsByName = locationProgressionsJson.ToDictionary(location => location.Location);
            Dictionary<LocationProgression, HashSet<Monster>> monstersByLocation = locationProgressionsJson.ToDictionary(key => key, val => new HashSet<Monster>());

            Dictionary<string, int> monsterNameToEggTypeId = monstersJson.Where(monster => monster.EggTypeId != null).ToDictionary(key => key.Name, val => val.EggTypeId!.Value);
            Dictionary<int, string> eggTypeIdToEggGrade = eggTypes.ToDictionary(key => key.EggTypeId, val => val.Name);
            Dictionary<string, string> eggGradeToLocationName = eggGradeUnlocks.ToDictionary(key => key.Grade, val => val.UnlockLocation);

            foreach (Monster monster in special) 
            {
                if (monsterNameToEggTypeId.TryGetValue(monster.Name, out int eggTypeId) && 
                    eggTypeIdToEggGrade.TryGetValue(eggTypeId, out string? eggGrade) &&
                    eggGradeToLocationName.TryGetValue(eggGrade, out string? locationName) &&
                    locationsByName.TryGetValue(locationName, out LocationProgression? locationProgression) &&
                    monstersByLocation.TryGetValue(locationProgression, out HashSet<Monster>? monsterSet)) 
                {
                    monsterSet.Add(monster);
                }
            }

            return monstersByLocation.OrderBy(tuple => tuple.Key.UnlockOrder).Select(tuple => tuple.Value).ToArray();
        }

        public static HashSet<Monster> GetSpeciallyObtainedMonsters(HashSet<Monster> special, HashSet<Monster>[] eggOnlyMonsters) 
        {
            return special.Except(eggOnlyMonsters.Last()).ToHashSet();
        }

        public static GameData GetGameData(
            IEnumerable<MonsterLocationJson> monsterLocationsJson,
            IEnumerable<SynthesisJson> synthesesJson,
            IEnumerable<MonsterJson> monstersJson,
            IEnumerable<LocationProgression> locationProgressionsJson,
            IEnumerable<EggTypeJson> eggTypesJson,
            IEnumerable<EggGradeUnlockJson> eggGradeUnlocksJson)
        {
            Monster[] monstersById = monstersJson.CreateMonsters();
            Dictionary<string, Monster> monstersByName = monstersById.ToDictionary(monster => monster.Name);

            Synthesis[] synthsById = synthesesJson.CreateAllSyntheses(monstersByName).Distinct().Where(PruneRedundant).Select((synth, id) => synth with { ID = id }).ToArray();
            HashSet<Synthesis>[] synthsByResult = synthsById.GetSynthsByResult(monstersById.Length);
            HashSet<Synthesis>[] synthsByParent = synthsById.GetSynthsByParent(monstersById.Length);

            HashSet<Monster>[] dependenciesByResult = synthsByResult.Select(FlattenSyntheses).ToArray();
            HashSet<Monster>[] relevantMonsters = monstersById.Select(monster => GetAllRelevantMonsters(dependenciesByResult, monster)).ToArray();

            int[] maxCopies = monstersById.Select(monster => GetMaxCopies(synthsByParent, monster)).ToArray();

            HashSet<Monster>[] monstersPerLocation = GetMonstersPerLocation(monstersByName, locationProgressionsJson, monsterLocationsJson);
            HashSet<Monster>[] scoutableMonsters = monstersPerLocation.UnionSets();

            HashSet<Monster> special = GetSpecialMonsters(monstersById, scoutableMonsters, synthsByResult);

            HashSet<Monster>[] eggOnlyPerLocation = GetEggOnlyPerLocation(special, locationProgressionsJson, monstersJson, eggTypesJson, eggGradeUnlocksJson);
            HashSet<Monster>[] eggOnlyMonsters = eggOnlyPerLocation.UnionSets();

            HashSet<Monster> speciallyObtainedMonsters = GetSpeciallyObtainedMonsters(special, eggOnlyMonsters);

            return new GameData(monstersById, monstersByName, synthsById, synthsByResult, synthsByParent, dependenciesByResult, relevantMonsters, maxCopies, scoutableMonsters, eggOnlyMonsters, speciallyObtainedMonsters);
        }

        public static GameData GetGameData() => GameDataUtils.GetGameData(
                MonsterLocationsJsonUtils.GetMonsterLocationsJson(),
                SynthesesJsonUtils.GetSynths(),
                MonsterJsonUtils.GetMonstersJson(),
                LocationProgressionJsonUtils.GetLocationProgressionsJson(),
                EggTypeJsonUtils.GetEggTypesJson(),
                EggGradeUnlockJsonUtils.GetEggGradeUnlocksJson());

        public static Dictionary<Monster, int> InventoryFromNames(this Dictionary<string, Monster> monstersByName, Dictionary<string, int> nameInventory)
        {
            Dictionary<Monster, int> inventory = [];
            foreach ((string name, int count) in nameInventory)
            {
                if (monstersByName.TryGetValue(name, out Monster? monster))
                {
                    inventory[monster] = count;
                }
            }
            return inventory;
        }

        public static Dictionary<Monster, int> IngredientCounts(this Synthesis synth) => synth.GetIngredients().GroupBy(monster => monster).ToDictionary(group => group.Key, group => group.Count());

        public sealed class Estimator
        {
            private readonly Monster[] m_MonstersById;
            private readonly int m_TargetId;
            private readonly bool[] m_Acquirable;

            // Precomputed recipe data.
            private readonly int[] m_RecipeResults;
            private readonly int[] m_RecipeIngredientGroupCounts;
            private readonly (int RecipeId, int Count)[][] m_RecipesByIngredient;
            private readonly int[] m_ZeroIngredientResults;

            // Reusable search buffers.
            private readonly int[] m_BestCosts;
            private readonly bool[] m_Finalized;
            private readonly int[] m_Remaining;
            private readonly int[] m_PartialSums;
            private readonly PriorityQueue<int, int> m_Queue = new();

            public Estimator(GameData gameData, Monster target, int progress)
            {
                m_MonstersById = gameData.MonstersbyId;
                m_TargetId = target.ID;

                int monsterCount = m_MonstersById.Length;

                // Precompute scoutability by dense monster ID.
                m_Acquirable = new bool[monsterCount];

                foreach (Monster monster in gameData.ScoutableMonsters[progress])
                    m_Acquirable[monster.ID] = true;

                foreach(Monster monster in gameData.EggOnlyMonsters[progress])
                    m_Acquirable[monster.ID] = true;

                foreach (Monster monster in gameData.SpeciallyObtainedMonsters)
                    m_Acquirable[monster.ID] = true;

                var recipeResults = new List<int>();
                var ingredientGroupCounts = new List<int>();
                var zeroIngredientResults = new List<int>();

                var recipesByIngredient =
                    new List<(int RecipeId, int Count)>?[monsterCount];

                // Expand the existing recipes into compact indexed data.
                for (int resultId = 0;
                     resultId < gameData.SynthsByResult.Length;
                     resultId++)
                {
                    foreach (Synthesis synthesis in gameData.SynthsByResult[resultId])
                    {
                        var groups = synthesis.GetIngredients()
                            .GroupBy(ingredient => ingredient.ID)
                            .Select(group => (
                                Id: group.Key,
                                Count: group.Count()))
                            .ToArray();

                        int recipeId = recipeResults.Count;

                        recipeResults.Add(resultId);
                        ingredientGroupCounts.Add(groups.Length);

                        if (groups.Length == 0)
                            zeroIngredientResults.Add(resultId);

                        foreach (var (id, count) in groups)
                        {
                            (recipesByIngredient[id] ??= [])
                                .Add((recipeId, count));
                        }
                    }
                }

                m_RecipeResults = recipeResults.ToArray();
                m_RecipeIngredientGroupCounts = ingredientGroupCounts.ToArray();
                m_ZeroIngredientResults = zeroIngredientResults.ToArray();

                m_RecipesByIngredient = new (int RecipeId, int Count)[monsterCount][];

                for (int i = 0; i < monsterCount; i++)
                {
                    m_RecipesByIngredient[i] =
                        recipesByIngredient[i]?.ToArray() ?? [];
                }

                // Allocate reusable search state once.
                m_BestCosts = new int[monsterCount];
                m_Finalized = new bool[monsterCount];

                m_Remaining = new int[m_RecipeResults.Length];
                m_PartialSums = new int[m_RecipeResults.Length];
            }

            public int? EstimateActions(Inventory inventory)
            {
                Array.Fill(m_BestCosts, int.MaxValue);
                Array.Clear(m_Finalized);

                Array.Copy(
                    m_RecipeIngredientGroupCounts,
                    m_Remaining,
                    m_Remaining.Length);

                Array.Clear(m_PartialSums);
                m_Queue.Clear();

                void Offer(int id, int cost)
                {
                    if (!m_Finalized[id] && cost < m_BestCosts[id])
                    {
                        m_BestCosts[id] = cost;
                        m_Queue.Enqueue(id, cost);
                    }
                }

                // Recipes with no ingredients can produce their result
                // with one fusion action.
                foreach (int resultId in m_ZeroIngredientResults)
                    Offer(resultId, 1);

                // Scoutable monsters cost one action.
                for (int id = 0; id < m_Acquirable.Length; id++)
                {
                    if (m_Acquirable[id])
                        Offer(id, 1);
                }

                // Monsters already in inventory cost zero additional actions.
                foreach (Monster monster in m_MonstersById)
                {
                    if (inventory[monster.ID] > 0)
                        Offer(monster.ID, 0);
                }

                while (m_Queue.TryDequeue(out int id, out int cost))
                {
                    // Ignore stale queue entries.
                    if (cost != m_BestCosts[id] || m_Finalized[id])
                        continue;

                    m_Finalized[id] = true;

                    if (id == m_TargetId)
                        return cost;

                    foreach (var (recipeId, ingredientCount)
                             in m_RecipesByIngredient[id])
                    {
                        m_PartialSums[recipeId] += cost * ingredientCount;

                        if (--m_Remaining[recipeId] == 0)
                        {
                            int resultId = m_RecipeResults[recipeId];
                            int candidateCost = m_PartialSums[recipeId] + 1;

                            Offer(resultId, candidateCost);
                        }
                    }
                }

                return null;
            }
        }
    }
}
