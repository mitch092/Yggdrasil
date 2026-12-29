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
        /// <summary>
        /// A record that contains all pertinent information for a Monster.
        /// IDs are 0 indexed, so values are [0 - 525] inclusive for 526 total Monsters in the game.
        /// </summary>
        /// <param name="ID"></param>
        /// <param name="Name"></param>
        /// <param name="Family"></param>
        /// <param name="Rank"></param>
        public sealed record Monster(int ID, string Name, FamilyType Family, RankType Rank);

        /// <summary>
        /// Ingredients are Monsters that are synthesized (consumed) and turned into a new monster.
        /// </summary>
        public abstract record Ingredients;

        /// <summary>
        /// This type of synthesis involves only 2 Monsters. 
        /// Parent1IsSpecial and Parent2IsSpecial determine if the parents of this Ingredients object
        /// were hardcoded in the recipe (and not from a constraint).
        /// </summary>
        public sealed record Parents : Ingredients
        {
            public Monster Parent1 { get; }
            public Monster Parent2 { get; }
            public bool Parent1IsSpecial { get; }
            public bool Parent2IsSpecial { get; }

            /// <summary>
            /// Ingredient Monsters are sorted to create canonicalized records.
            /// </summary>
            /// <param name="parent1"></param>
            /// <param name="parent2"></param>
            /// <param name="parent1IsSpecial"></param>
            /// <param name="parent2IsSpecial"></param>
            public Parents(Monster parent1, Monster parent2, bool parent1IsSpecial, bool parent2IsSpecial)
            {
                if (parent1.ID < parent2.ID)
                {
                    Parent1 = parent1;
                    Parent2 = parent2;
                    Parent1IsSpecial = parent1IsSpecial;
                    Parent2IsSpecial = parent2IsSpecial;
                }
                else
                {
                    Parent1 = parent2;
                    Parent2 = parent1;
                    Parent1IsSpecial = parent2IsSpecial;
                    Parent2IsSpecial = parent1IsSpecial;
                }
            }
        }

        /// <summary>
        /// Grandparent synthesis is a synthesis in which 4 ingredients are turned into 1.
        /// All 4 ingredients are special, because grandparent recipes never use constraints.
        /// </summary>
        public sealed record Grandparents : Ingredients
        {
            public Monster Grandparent1 { get; }
            public Monster Grandparent2 { get; }
            public Monster Grandparent3 { get; }
            public Monster Grandparent4 { get; }

            /// <summary>
            /// Ingredient monsters are also sorted to canconicalize.
            /// </summary>
            /// <param name="grandparent1"></param>
            /// <param name="grandparent2"></param>
            /// <param name="grandparent3"></param>
            /// <param name="grandparent4"></param>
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

        /// <summary>
        /// A synthesis combines ingredient Monsters to create a result Monster.
        /// </summary>
        /// <param name="ID"></param>
        /// <param name="Ingredients"></param>
        /// <param name="Result"></param>
        public sealed record Synthesis(int ID, Ingredients Ingredients, Monster Result)
        {
            public Synthesis(Ingredients Ingredients, Monster Result) : this(0, Ingredients, Result) { }
        }

        /// <summary>
        /// This record contains all of the pre-computed and cached data, meant to be used by the Solver.
        /// The data is created once and re-used many times.
        /// </summary>
        /// <param name="MonsterIdToMonster"></param>
        /// <param name="MonsterNameToMonster"></param>
        /// <param name="SynthIdToSynth"></param>
        /// <param name="ResultMonsterIdToSynths"></param>
        /// <param name="IngredientMonsterIdToSynths"></param>
        /// <param name="ResultMonsterIdToAllIngredients"></param>
        /// <param name="ResultMonsterIdToAllAncestors"></param>
        /// <param name="LocationProgressIdtoScoutableMonsters"></param>
        /// <param name="LocationProgressIdToEggOnlyMonsters"></param>
        /// <param name="SpeciallyObtainedMonsters"></param>
        public sealed record GameData(
            // Array of size 526.
            // Given the Monster's ID, find its record.
            Monster[] MonsterIdToMonster,

            // Dictionary of size 526.
            // Given the Monster's name, find its record.
            Dictionary<string, Monster> MonsterNameToMonster,

            // Array of size 166307.
            // Given the Synthesis's ID, find its record.
            Synthesis[] SynthIdToSynth,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that produce Monster.
            // i.e. King Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] ResultMonsterIdToSynths,

            // Array of size 526.
            // Given the Monster's ID, find all syntheses that consume Monster.
            // i.e. Behemoth Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            HashSet<Synthesis>[] IngredientMonsterIdToSynths,

            // Array of size 526.
            // Given the Monster's ID, find the set of all monsters that result from fusions that use this ingredient.
            // This is also known as "reverse search". Only considers special ingredients, not constraint based ones.
            // i.e., Behemoth Slime => [King Slime]
            HashSet<Monster>[] SpecialIngredientMonsterIdToResultMonsters,

            // Array of size 526
            // Given the Monster's ID, returns all of its possible parents or grandparents.
            HashSet<Monster>[] ResultMonsterIdToAllIngredients,

            // Array of size 526.
            // Given the Monster's ID, returns every Monster that is part of its entire, concrete synthesis graph (aka, all of its possible ancestors).
            HashSet<Monster>[] ResultMonsterIdToAllAncestors,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can be scouted at that point in the game.
            HashSet<Monster>[] LocationProgressIdtoScoutableMonsters,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can only be acquired from eggs at that point in the game.
            HashSet<Monster>[] LocationProgressIdToEggOnlyMonsters,

            // Set of all Monsters that are not obtained through scouting, synthesizing, or eggs.
            HashSet<Monster> SpeciallyObtainedMonsters);

        /// <summary>
        /// Takes the raw MonsterJson records and turns them into the final Monster records.
        /// </summary>
        /// <param name="monstersJson"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Creates a fixed size array that contains all 526 Monsters in the game, indexed by their ID (which starts at 0).
        /// </summary>
        /// <param name="monstersJson"></param>
        /// <returns></returns>
        public static Monster[] CreateMonsters(this IEnumerable<MonsterJson> monstersJson) =>
            monstersJson
            .ToMonsters()
            .OrderBy(monster => monster.ID)
            .DistinctBy(monster => monster.ID)
            .ToArray();

        /// <summary>
        /// Reads the grandparent syntheses out of the json data.
        /// </summary>
        /// <param name="quadSynth"></param>
        /// <param name="monstersByName"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Some recipes in the json records are groups of monsters (family and rank, instead of a particular monster).
        /// </summary>
        /// <returns></returns>

        [GeneratedRegex(@"\A\s*(\S+)\s+Family\s*\((\S+)\)\s*\z")]
        public static partial Regex FamilyRankRegex();

        public static (FamilyType Family, RankType Rank)? GetFamilyRank(string synthesis)
        {
            Match match = FamilyRankRegex().Match(synthesis);
            if (match.Success &&
                match.Groups.Count == 3 &&
                Enum.TryParse(match.Groups[1].Value, out FamilyType family) &&
                Enum.TryParse(match.Groups[2].Value, out RankType rank))
            {
                return (family, rank);
            }
            return default;
        }

        /// <summary>
        /// Returns all monsters that match a family, and are of a certain rank or below.
        /// </summary>
        /// <param name="allMonsters"></param>
        /// <param name="family"></param>
        /// <param name="rank"></param>
        /// <returns></returns>
        public static IEnumerable<Monster> GetMatches(this IEnumerable<Monster> allMonsters, FamilyType family, RankType rank) =>
            allMonsters.Where(monster => family == monster.Family && monster.Rank <= rank);

        /// <summary>
        /// Returns all combinations of monsters from 2 families, where either monster is of a certain rank, and the other is that rank or lower.
        /// </summary>
        /// <param name="allMonsters"></param>
        /// <param name="family1"></param>
        /// <param name="family2"></param>
        /// <param name="rank"></param>
        /// <returns></returns>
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
                                // Both parents are not special, as they are generated from a constraint involving family and rank.
                                yield return new Parents(monster1, monster2, false, false);
                            }
                        }
                    }
                }
            }
        }

        public static RankType MinRank(RankType rank1, RankType rank2) => rank1 < rank2 ? rank1 : rank2;

        public abstract record ParentIngredientType;
        public sealed record FamilyRankConstraint(FamilyType Family, RankType Rank) : ParentIngredientType;
        public sealed record BreedConstraint(Monster Monster) : ParentIngredientType;

        public static ParentIngredientType? GetParentConstraintType(string parentName, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            if (monstersByName.GetValueOrDefault(parentName) is Monster monster)
            {
                return new BreedConstraint(monster);
            }
            else if (GetFamilyRank(parentName) is (FamilyType family, RankType rank))
            {
                return new FamilyRankConstraint(family, rank);
            }
            else
            {
                return default;
            }
        }

        public abstract record ParentRecipeType;
        public sealed record BreedConstrained(Monster Monster1, Monster Monster2) : ParentRecipeType;
        public sealed record BreedAndFamilyConstrained(Monster Monster, FamilyType Family, RankType Rank) : ParentRecipeType;
        public sealed record FamilyConstrained(FamilyType Family1, FamilyType Family2, RankType Rank) : ParentRecipeType;

        public static ParentRecipeType? GetParentRecipeType(ParentIngredientType? ingredient1, ParentIngredientType? ingredient2) => (ingredient1, ingredient2) switch
        {
            (BreedConstraint(Monster Monster1), BreedConstraint(Monster Monster2)) => new BreedConstrained(Monster1, Monster2),
            (BreedConstraint(Monster Monster), FamilyRankConstraint(FamilyType Family, RankType Rank)) => new BreedAndFamilyConstrained(Monster, Family, Rank),
            (FamilyRankConstraint(FamilyType Family, RankType Rank), BreedConstraint(Monster Monster)) => new BreedAndFamilyConstrained(Monster, Family, Rank),
            (FamilyRankConstraint(FamilyType Family1, RankType Rank1), FamilyRankConstraint(FamilyType Family2, RankType Rank2)) => new FamilyConstrained(Family1, Family2, MinRank(Rank1, Rank2)),
            _ => null
        };


        /// <summary>
        /// Given the recipes from the json, canonicalizes them to pairs of concrete monsters.
        /// Recipes in the json have this form:
        /// Some monster * some monster
        /// Some monster * any monster from some Family
        /// Any monster from some family * any monster from some other family, where either one has a certain rank
        /// All of these are flattened to: some monster * some monster.
        /// </summary>
        /// <param name="parentFusionJson"></param>
        /// <param name="monstersByName"></param>
        /// <returns></returns>
        public static IEnumerable<Synthesis> GetAllParentSyntheses(this ParentSynthesisJson parentFusionJson, IReadOnlyDictionary<string, Monster> monstersByName)
        {
            if (monstersByName.GetValueOrDefault(parentFusionJson.Result) is Monster result)
            {
                ParentIngredientType? parentIngredientType1 = GetParentConstraintType(parentFusionJson.Parent1, monstersByName);
                ParentIngredientType? parentIngredientType2 = GetParentConstraintType(parentFusionJson.Parent2, monstersByName);
                ParentRecipeType? parentRecipeType = GetParentRecipeType(parentIngredientType1, parentIngredientType2);

                if (parentRecipeType is BreedConstrained(Monster Monster1, Monster Monster2))
                {
                    yield return new Synthesis(new Parents(Monster1, Monster2, true, true), result);
                }
                else if (parentRecipeType is BreedAndFamilyConstrained(Monster Monster, FamilyType Family, RankType Rank1))
                {
                    foreach (Monster familyRankMatch in monstersByName.Values.GetMatches(Family, MinRank(Rank1, Monster.Rank)))
                    {
                        yield return new Synthesis(new Parents(Monster, familyRankMatch, true, false), result);
                    }
                }
                else if (parentRecipeType is FamilyConstrained(FamilyType Family1, FamilyType Family2, RankType Rank2))
                {
                    foreach (Parents parents in monstersByName.Values.GetMatches(Family1, Family2, Rank2))
                    {
                        yield return new Synthesis(parents, result);
                    }
                }
            }
        }

        /// <summary>
        /// Gets all Syntheses (Parent and Grandparent) from the json data.
        /// </summary>
        /// <param name="syntheses"></param>
        /// <param name="monstersByName"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Remove any syntheses where the result is also in the ingredients.
        /// </summary>
        /// <param name="synth"></param>
        /// <returns></returns>
        public static bool PruneRedundant(Synthesis synth) => synth.GetIngredients().All(monster => monster != synth.Result);

        /// <summary>
        /// Some Syntheses are duplicated, with the duplicates differing only in their special ingredient flags.
        /// This method removes duplicate syntheses, by keeping special syntheses if they duplicate non-special ones.
        /// </summary>
        /// <param name="synths"></param>
        /// <returns></returns>
        public static HashSet<Synthesis> PruneDuplicateSpecialSyntheses(this IEnumerable<Synthesis> synths)
        {
            HashSet<Synthesis> synthSets = synths.ToHashSet();
            foreach (Synthesis synth in synths)
            {
                if (synth.Ingredients is Parents parents)
                {
                    if (parents.Parent1IsSpecial && parents.Parent2IsSpecial)
                    {
                        synthSets.Remove(synth with { Ingredients = new Parents(parents.Parent1, parents.Parent2, true, false) });
                        synthSets.Remove(synth with { Ingredients = new Parents(parents.Parent1, parents.Parent2, false, true) });
                    }
                    if (parents.Parent1IsSpecial || parents.Parent2IsSpecial)
                    {
                        synthSets.Remove(synth with { Ingredients = new Parents(parents.Parent1, parents.Parent2, false, false) });
                    }
                }
            }
            return synthSets;
        }

        /// <summary>
        /// Creates a fixed size array of empty sets.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="count"></param>
        /// <returns></returns>
        public static HashSet<T>[] CreateEmptySets<T>(int count) => Enumerable.Repeat(() => new HashSet<T>(), count).Select(factory => factory()).ToArray();

        /// <summary>
        /// Creates an array that, when indexed by a Monster's ID, returns the set of all syntheses in which the monster is a result.
        /// </summary>
        /// <param name="allSynths"></param>
        /// <param name="monsterCount"></param>
        /// <returns></returns>
        public static HashSet<Synthesis>[] GetSynthsByResult(this IEnumerable<Synthesis> allSynths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in allSynths)
            {
                synthSets[synth.Result.ID].Add(synth);
            }
            return synthSets;
        }

        /// <summary>
        /// Creates an array that, when indexed by a Monster's ID, returns the set of all syntheses in which the monster is an ingredient.
        /// </summary>
        /// <param name="allSynths"></param>
        /// <param name="monsterCount"></param>
        /// <returns></returns>
        public static HashSet<Synthesis>[] GetSynthsByParent(this IEnumerable<Synthesis> allSynths, int monsterCount)
        {
            HashSet<Synthesis>[] synthSets = CreateEmptySets<Synthesis>(monsterCount);
            foreach (Synthesis synth in allSynths)
            {
                foreach (Monster monster in GetIngredients(synth))
                {
                    synthSets[monster.ID].Add(synth);
                }
            }
            return synthSets;
        }

        /// <summary>
        /// Given an ingredient monster's ID, return the set of result monsters from all special fusions that use the ingredient.
        /// </summary>
        /// <param name="synths"></param>
        /// <param name="monsterCount"></param>
        /// <returns></returns>
        public static HashSet<Monster>[] GetResultsBySpecialIngredient(this IEnumerable<Synthesis> synths, int monsterCount)
        {
            HashSet<Monster>[] monsterSets = CreateEmptySets<Monster>(monsterCount);
            foreach (Synthesis synth in synths)
            {
                if (synth.Ingredients is Grandparents grandparents)
                {
                    monsterSets[grandparents.Grandparent1.ID].Add(synth.Result);
                    monsterSets[grandparents.Grandparent2.ID].Add(synth.Result);
                    monsterSets[grandparents.Grandparent3.ID].Add(synth.Result);
                    monsterSets[grandparents.Grandparent4.ID].Add(synth.Result);
                }
                else if (synth.Ingredients is Parents parents)
                {
                    if (parents.Parent1IsSpecial)
                    {
                        monsterSets[parents.Parent1.ID].Add(synth.Result);
                    }
                    if (parents.Parent2IsSpecial)
                    {
                        monsterSets[parents.Parent2.ID].Add(synth.Result);
                    }
                }
            }
            return monsterSets;
        }

        /// <summary>
        /// Takes the ingredients of a synthesis and flattens them into an IEnumerable.
        /// </summary>
        /// <param name="synthesis"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Takes an IEnumerable of Syntheses, and returns a set of all the ingredients from all the Syntheses.
        /// </summary>
        /// <param name="syntheses"></param>
        /// <returns></returns>
        public static HashSet<Monster> FlattenSyntheses(IEnumerable<Synthesis> syntheses) => syntheses.SelectMany(GetIngredients).ToHashSet();

        /// <summary>
        /// Creates the set of all monsters that are in a Monster's fusion graph.
        /// </summary>
        /// <param name="resultMonsterIdToAllIngredients"></param>
        /// <param name="monster"></param>
        /// <returns></returns>
        public static HashSet<Monster> GetAllAncestorMonsters(IReadOnlyList<HashSet<Monster>> resultMonsterIdToAllIngredients, Monster monster)
        {
            HashSet<Monster> ancestorMonsters = [monster];
            Queue<Monster> queue = [];
            queue.Enqueue(monster);
            while (queue.TryDequeue(out Monster? currentMonster))
            {
                foreach (Monster ingredient in resultMonsterIdToAllIngredients[currentMonster.ID])
                {
                    if (ancestorMonsters.Add(ingredient))
                    {
                        queue.Enqueue(ingredient);
                    }
                }
            }
            return ancestorMonsters;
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

        /// <summary>
        /// Applies each set to the one prior, to mirror how unlocking new areas in the games adds more monsters that can be acquired on top of ones from prior areas.
        /// </summary>
        /// <param name="monsterSets"></param>
        /// <returns></returns>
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
        /// This means they either come from eggs only or are acquired in a special way.
        /// </summary>
        /// <param name="monstersById"></param>
        /// <param name="scoutableMonsters"></param>
        /// <param name="synthsByResult"></param>
        /// <returns></returns>
        public static HashSet<Monster> GetSpecialMonsters(Monster[] monstersById, HashSet<Monster> scoutableMonsters, HashSet<Monster> synthesizableMonsters) =>
            monstersById
            .Where(monster => !scoutableMonsters.Contains(monster))
            .Where(monster => !synthesizableMonsters.Contains(monster))
            .ToHashSet();

        /// <summary>
        /// Gets the egg only monsters that are unlocked in each area in the game.
        /// </summary>
        /// <param name="special"></param>
        /// <param name="locationProgressionsJson"></param>
        /// <param name="monstersJson"></param>
        /// <param name="eggTypes"></param>
        /// <param name="eggGradeUnlocks"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Gets monsters that cannot be obtained from synthing, scouting or eggs.
        /// </summary>
        /// <param name="special"></param>
        /// <param name="eggOnlyMonsters"></param>
        /// <returns></returns>
        public static HashSet<Monster> GetSpeciallyObtainedMonsters(HashSet<Monster> special, HashSet<Monster>[] eggOnlyMonsters)
        {
            return special.Except(eggOnlyMonsters.Last()).ToHashSet();
        }

        /// <summary>
        /// Filter out Syntheses in which the ingredients belong to some set. Does not filter if the filter removes everything.
        /// </summary>
        /// <param name="synths"></param>
        /// <param name="filters"></param>
        /// <returns></returns>
        public static IEnumerable<Synthesis> FilterSynths(this IEnumerable<Synthesis> synths, HashSet<Monster> filters)
        {
            IEnumerable<Synthesis> filteredSynths = synths.Where(synth => synth.GetIngredients().All(monster => !filters.Contains(monster)));
            return filteredSynths.Any() ? filteredSynths : synths;
        }

        /// <summary>
        /// Removes syntheses that contain egg only or special obtain monsters as ingredients.
        /// Does not remove syntheses for monsters that can only be synthesized with egg only or special obtain monsters as ingredients.
        /// </summary>
        /// <param name="synths"></param>
        /// <param name="eggOnlyMonsters"></param>
        /// <param name="specialMonsters"></param>
        /// <returns></returns>
        public static HashSet<Synthesis> RemoveRedundantSpecialSynths(this IEnumerable<Synthesis> synths, HashSet<Monster> eggOnlyMonsters, HashSet<Monster> specialMonsters)
        {
            Dictionary<Monster, HashSet<Synthesis>> synthsByResult = synths.GroupBy(key => key.Result).ToDictionary(group => group.Key, group => group.ToHashSet());
            return synthsByResult.SelectMany(pair => pair.Value.FilterSynths(specialMonsters).FilterSynths(eggOnlyMonsters)).ToHashSet();
        }

        /// <summary>
        /// Creates a pre-computed cache of data meant to be created once and used to optimize the Solver.
        /// </summary>
        /// <param name="monsterLocationsJson"></param>
        /// <param name="synthesesJson"></param>
        /// <param name="monstersJson"></param>
        /// <param name="locationProgressionsJson"></param>
        /// <param name="eggTypesJson"></param>
        /// <param name="eggGradeUnlocksJson"></param>
        /// <returns></returns>
        public static GameData GetGameData(
            IEnumerable<MonsterLocationJson> monsterLocationsJson,
            IEnumerable<SynthesisJson> synthesesJson,
            IEnumerable<MonsterJson> monstersJson,
            IEnumerable<LocationProgression> locationProgressionsJson,
            IEnumerable<EggTypeJson> eggTypesJson,
            IEnumerable<EggGradeUnlockJson> eggGradeUnlocksJson)
        {
            Monster[] monsterIdToMonster = monstersJson.CreateMonsters();
            Dictionary<string, Monster> monsterNameToMonster = monsterIdToMonster.ToDictionary(monster => monster.Name);
            HashSet<Monster>[] locationProgressIdToScoutableMonsters = GetMonstersPerLocation(monsterNameToMonster, locationProgressionsJson, monsterLocationsJson).UnionSets();

            Synthesis[] synthsBeforePruningSpecials = synthesesJson.CreateAllSyntheses(monsterNameToMonster).Distinct().Where(PruneRedundant).PruneDuplicateSpecialSyntheses().ToArray();
            HashSet<Monster> synthesisableMonsters = synthsBeforePruningSpecials.Select(synth => synth.Result).ToHashSet();
            HashSet<Monster> specialMonsters = GetSpecialMonsters(monsterIdToMonster, locationProgressIdToScoutableMonsters.Last(), synthesisableMonsters);
            HashSet<Monster>[] locationProgressIdToEggOnlyMonsters = GetEggOnlyPerLocation(specialMonsters, locationProgressionsJson, monstersJson, eggTypesJson, eggGradeUnlocksJson).UnionSets();
            HashSet<Monster> speciallyObtainedMonsters = GetSpeciallyObtainedMonsters(specialMonsters, locationProgressIdToEggOnlyMonsters);

            Synthesis[] synthIdToSynth = synthsBeforePruningSpecials.RemoveRedundantSpecialSynths(locationProgressIdToEggOnlyMonsters.Last(), speciallyObtainedMonsters).Select((synth, id) => synth with { ID = id }).ToArray();
            HashSet<Synthesis>[] resultMonsterIdToSynths = synthIdToSynth.GetSynthsByResult(monsterIdToMonster.Length);
            HashSet<Synthesis>[] ingredientMonsterIdToSynths = synthIdToSynth.GetSynthsByParent(monsterIdToMonster.Length);
            HashSet<Monster>[] specialIngredientMonsterIdToResultMonsters = synthIdToSynth.GetResultsBySpecialIngredient(monsterIdToMonster.Length);

            HashSet<Monster>[] resultMonsterIdToAllIngredients = resultMonsterIdToSynths.Select(FlattenSyntheses).ToArray();
            HashSet<Monster>[] resultMonsterIdToAllAncestors = monsterIdToMonster.Select(monster => GetAllAncestorMonsters(resultMonsterIdToAllIngredients, monster)).ToArray();

            return new GameData(
                monsterIdToMonster,
                monsterNameToMonster,
                synthIdToSynth,
                resultMonsterIdToSynths,
                ingredientMonsterIdToSynths,
                specialIngredientMonsterIdToResultMonsters,
                resultMonsterIdToAllIngredients,
                resultMonsterIdToAllAncestors,
                locationProgressIdToScoutableMonsters,
                locationProgressIdToEggOnlyMonsters,
                speciallyObtainedMonsters);
        }

        /// <summary>
        /// Helper method that creates GameData from the json sources.
        /// </summary>
        /// <returns></returns>
        public static GameData GetGameData() => GameDataUtils.GetGameData(
                MonsterLocationsJsonUtils.GetMonsterLocationsJson(),
                SynthesesJsonUtils.GetSynths(),
                MonsterJsonUtils.GetMonstersJson(),
                LocationProgressionJsonUtils.GetLocationProgressionsJson(),
                EggTypeJsonUtils.GetEggTypesJson(),
                EggGradeUnlockJsonUtils.GetEggGradeUnlocksJson());

        /// <summary>
        /// Helper method that turns a Dictionary containing just monster names, into a proper inventory (Dictionary<Monster, int>).
        /// </summary>
        /// <param name="monstersByName"></param>
        /// <param name="nameInventory"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Counts how many of each ingredient is required for a Synthesis.
        /// </summary>
        /// <param name="synth"></param>
        /// <returns></returns>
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
                m_MonstersById = gameData.MonsterIdToMonster;
                m_TargetId = target.ID;

                int monsterCount = m_MonstersById.Length;

                // Precompute scoutability by dense monster ID.
                m_Acquirable = new bool[monsterCount];

                foreach (Monster monster in gameData.LocationProgressIdtoScoutableMonsters[progress])
                    m_Acquirable[monster.ID] = true;

                foreach (Monster monster in gameData.LocationProgressIdToEggOnlyMonsters[progress])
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
                     resultId < gameData.ResultMonsterIdToSynths.Length;
                     resultId++)
                {
                    foreach (Synthesis synthesis in gameData.ResultMonsterIdToSynths[resultId])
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
