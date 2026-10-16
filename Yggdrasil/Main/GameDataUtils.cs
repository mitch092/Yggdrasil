using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Yggdrasil.Json;
using static Yggdrasil.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Json.MonsterJsonUtils;
using static Yggdrasil.Json.MonsterLocationsJsonUtils;
using static Yggdrasil.Json.SynthesesJsonUtils;
using static Yggdrasil.Main.GameDataUtils;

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

        public static HashSet<Monster>[] GetScoutableMonsters(this IEnumerable<HashSet<Monster>> monstersPerLocation)
        {
            List<HashSet<Monster>> scoutableMonsters = [];
            foreach (HashSet<Monster> monsterLocation in monstersPerLocation)
            {
                HashSet<Monster> latestSet = new(scoutableMonsters.LastOrDefault([]));
                latestSet.UnionWith(monsterLocation);
                scoutableMonsters.Add(latestSet);
            }
            return scoutableMonsters.ToArray();
        }

        public static GameData GetGameData(
            IEnumerable<MonsterLocationJson> monsterLocationsJson,
            IEnumerable<SynthesisJson> synthesesJson,
            IEnumerable<MonsterJson> monstersJson,
            IEnumerable<LocationProgression> locationProgressionsJson)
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
            HashSet<Monster>[] scoutableMonsters = monstersPerLocation.GetScoutableMonsters();

            return new GameData(monstersById, monstersByName, synthsById, synthsByResult, synthsByParent, dependenciesByResult, relevantMonsters, maxCopies, scoutableMonsters);
        }

        public static GameData GetGameData() => GameDataUtils.GetGameData(
                MonsterLocationsJsonUtils.GetMonsterLocationsJson(),
                SynthesesJsonUtils.GetSynths(),
                MonsterJsonUtils.GetMonstersJson(),
                LocationProgressionJsonUtils.GetLocationProgressionsJson());

        public static Dictionary<Monster, int> FromNames(this Dictionary<string, Monster> monstersByName, Dictionary<string, int> nameInventory)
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

        public static Dictionary<Monster, int> GetRelevantMonstersAndActionCount(this GameData gameData, Monster target)
        {
            Dictionary<Monster, int> relevantMonsters = [];
            relevantMonsters[target] = 0;
            Queue<Monster> queue = [];
            queue.Enqueue(target);
            while (queue.TryDequeue(out Monster? currentMonster))
            {
                if (relevantMonsters.TryGetValue(currentMonster, out int count))
                {
                    int newCount = count + 1;
                    foreach (Monster parent in gameData.DependenciesByResult[currentMonster.ID])
                    {
                        if (!relevantMonsters.TryGetValue(parent, out int lastCount) || newCount < lastCount)
                        {
                            relevantMonsters[parent] = newCount;
                            queue.Enqueue(parent);
                        }
                    }
                }
            }
            return relevantMonsters;
        }

        public static int? SumNull(this IEnumerable<int?> ints) 
        {
            int sum = 0;
            foreach (int? val in ints) 
            {
                if (val != null)
                {
                    sum += val.Value;
                }
                else 
                {
                    return null;
                }
            }
            return sum;
        }

        public static void Offer(this Dictionary<Monster, int> costs, Monster monster, int? cost) 
        {
            if (cost != null && (!costs.TryGetValue(monster, out int prevCost) || cost < prevCost)) 
            {
                costs[monster] = cost.Value;
            }
        }

        public static int? EstimateActions(this GameData gameData, Inventory inventory, Monster target, int progress)
        {
            HashSet<Monster> scoutableMonsters = gameData.ScoutableMonsters[progress];
            HashSet<Monster> inventoryMonsters = gameData.MonstersbyId.Where(monster => inventory[monster.ID] > 0).ToHashSet();


            Stack<Synthesis>[] synthsByResult = gameData.SynthsByResult.Select(set => new Stack<Synthesis>(set.ToList())).ToArray();
            Dictionary<Monster, int> costs = [];
            int? Cost(Monster monster)
            {
                if (inventoryMonsters.Contains(monster))
                {
                    costs.Offer(monster, 0);
                }
                else if (scoutableMonsters.Contains(monster))
                {
                    costs.Offer(monster, 1);
                }
                else if (synthsByResult[monster.ID].Count != 0)
                {
                    List<int?> costList = [];

                    while (synthsByResult[monster.ID].TryPop(out Synthesis? synth)) 
                    {
                        costList.Add(synth.GetIngredients().Select(Cost).Append(1).SumNull());
                    }

                    costs.Offer(monster, costList.Min());
                }
                return costs.TryGetValue(monster, out int finalCost) ? finalCost : null;
            }

            return Cost(target);
        }

        public static int? EstimateActions3(this GameData gameData, Inventory inventory, Monster target, int progress)
        {
            HashSet<Monster> scoutableMonsters = gameData.ScoutableMonsters[progress];
            HashSet<Monster> inventoryMonsters = gameData.MonstersbyId.Where(monster => inventory[monster.ID] > 0).ToHashSet();


            var final = new Dictionary<int, int>();
            var best = new Dictionary<int, int>();
            var queue = new PriorityQueue<int, int>();

            void Offer(int id, int cost) 
            {
                if (!final.ContainsKey(id) && (!best.TryGetValue(id, out int old) || cost < old)) 
                {
                    best[id] = cost;
                    queue.Enqueue(id, cost);
                }
            }

            var recipeResult = new List<int>();
            var remaining = new List<int>();
            var partialSum = new List<int>();
            var usedBy = new Dictionary<int, List<(int recipe, int count)>>();

            for (int resultId = 0; resultId != gameData.SynthsByResult.Length; ++resultId) 
            {
                HashSet<Synthesis> recipes = gameData.SynthsByResult[resultId];
                foreach (Synthesis recipe in recipes) 
                {
                    int r = recipeResult.Count;
                    var groups = recipe.GetIngredients().GroupBy(i => i.ID).Select(g => (id: g.Key, count: g.Count())).ToList();
                    recipeResult.Add(resultId);
                    remaining.Add(groups.Count);
                    partialSum.Add(0);
                    foreach (var (id, count) in groups) 
                    {
                        if (!usedBy.TryGetValue(id, out var list)) 
                        {
                            usedBy[id] = list = new List<(int, int)>();
                        }
                        list.Add((r, count));
                    }
                    if (groups.Count == 0) 
                    {
                        Offer(resultId, 1);
                    }
                }
            }

            foreach (var item in scoutableMonsters) 
            {
                Offer(item.ID, 1);
            }
            foreach (var item in inventoryMonsters)
            {
                Offer(item.ID, 0);
            }

            while (queue.TryDequeue(out int id, out int cost)) 
            {
                if (!final.ContainsKey(id)) 
                {
                    final[id] = cost;
                    if (id == target.ID) 
                    {
                        return cost;
                    }
                    if (usedBy.TryGetValue(id, out var users)) 
                    {
                        foreach (var (r, count) in users) 
                        {
                            partialSum[r] += cost * count;
                            if (--remaining[r] == 0) 
                            {
                                Offer(recipeResult[r], partialSum[r] + 1);
                            }
                        }
                    }
                }
            }

            return null;
        }
    }
}
