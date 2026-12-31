using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Yggdrasil.Json;
using static Yggdrasil.Json.GameJsonUtils;
using static Yggdrasil.Json.HardToScoutJsonUtils;
using static Yggdrasil.Json.LocationJsonUtils;
using static Yggdrasil.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Json.MonsterJsonUtils;
using static Yggdrasil.Json.MonsterLocationJsonUtils;
using static Yggdrasil.Json.MonsterSynthesisJsonUtils;

namespace Yggdrasil.Main
{
    public static class GameDataUtils
    {
        /// <summary>
        /// A record that contains all pertinent information for a Monster.
        /// IDs are 0 indexed and have no gaps: DQM3 has 526 Monsters with IDs [0 - 525], DQM4 has 580.
        /// </summary>
        /// <param name="ID">The Monster's number in the game's own list, minus 1.</param>
        /// <param name="Name"></param>
        /// <param name="Family"></param>
        /// <param name="Rank"></param>
        /// <param name="Identifier">Lower case name with dashes. The Monster's sprite is [Identifier]-thumb.png.</param>
        public sealed record Monster(int ID, string Name, FamilyType Family, RankType Rank, string Identifier)
        {
            /// <summary>
            /// The Monster's number in the game's own list, which starts at 1.
            /// </summary>
            public int Number => ID + 1;
        }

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
            /// If both parents are the same Monster and only one of them is special, that one comes first.
            /// </summary>
            /// <param name="parent1"></param>
            /// <param name="parent2"></param>
            /// <param name="parent1IsSpecial"></param>
            /// <param name="parent2IsSpecial"></param>
            public Parents(Monster parent1, Monster parent2, bool parent1IsSpecial, bool parent2IsSpecial)
            {
                ArgumentNullException.ThrowIfNull(parent1);
                ArgumentNullException.ThrowIfNull(parent2);
                if (parent1.ID < parent2.ID || (parent1.ID == parent2.ID && (parent1IsSpecial || !parent2IsSpecial)))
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
                ArgumentNullException.ThrowIfNull(grandparent1);
                ArgumentNullException.ThrowIfNull(grandparent2);
                ArgumentNullException.ThrowIfNull(grandparent3);
                ArgumentNullException.ThrowIfNull(grandparent4);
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
        /// This is the flattened form that the Solver works with: every ingredient is one particular Monster. See Recipe for the form the game states.
        /// </summary>
        /// <param name="ID">The position of the Synthesis in GameData.SynthIdToSynth.</param>
        /// <param name="Ingredients"></param>
        /// <param name="Result"></param>
        public sealed record Synthesis(int ID, Ingredients Ingredients, Monster Result)
        {
            public Synthesis(Ingredients Ingredients, Monster Result) : this(0, Ingredients, Result) { }
        }

        /// <summary>
        /// One of the ingredients of a Recipe, the way the game states it.
        /// </summary>
        public abstract record RecipeIngredient;

        /// <summary>
        /// The recipe names this Monster. These are the "special" ingredients.
        /// </summary>
        /// <param name="Monster"></param>
        public sealed record MonsterIngredient(Monster Monster) : RecipeIngredient;

        /// <summary>
        /// The recipe takes any Monster of a family. Which ranks are allowed depends on the Rank and on the other ingredient: see SolverIndexUtils.CreateSolverIndex.
        /// </summary>
        /// <param name="Family"></param>
        /// <param name="Rank">A rank, or RankType.Any.</param>
        public sealed record FamilyIngredient(FamilyType Family, RankType Rank) : RecipeIngredient;

        /// <summary>
        /// A recipe as the game states it, before it is flattened into Syntheses.
        /// </summary>
        /// <param name="ID">The position of the Recipe in GameData.Recipes.</param>
        /// <param name="Result"></param>
        /// <param name="Ingredients">Either the two parents, or the four grandparents. Of four, the first two make one parent and the last two the other.</param>
        /// <param name="MinPlusTotal">The plus values of the two parents have to add up to at least this. 0 for nearly every recipe.</param>
        public sealed record Recipe(int ID, Monster Result, IReadOnlyList<RecipeIngredient> Ingredients, int MinPlusTotal);

        /// <summary>
        /// A place in the game. The player unlocks them one after the other.
        /// </summary>
        /// <param name="ProgressLevel">The position of the location in the unlock order, starting at 0. This is the progress level that the Solver takes.</param>
        /// <param name="Name"></param>
        /// <param name="Region">The part of the world that the location belongs to, if the data says.</param>
        public sealed record Location(int ProgressLevel, string Name, string? Region);

        /// <summary>
        /// Something that decides whether a Monster shows up at a location, e.g. the season.
        /// </summary>
        /// <param name="Name"></param>
        /// <param name="Values">The values it can take, e.g. the four seasons. Bit i of a ScoutSpot's mask stands for Values[i].</param>
        /// <param name="Unremarkable">A value that is the ordinary case and not worth telling the player about, if there is one.</param>
        public sealed record ConditionAxis(string Name, IReadOnlyList<string> Values, string? Unremarkable)
        {
            /// <summary>
            /// The mask of a ScoutSpot that this axis does not restrict.
            /// </summary>
            public int FullMask => Values.Count >= 31 ? int.MaxValue : (1 << Values.Count) - 1;
        }

        /// <summary>
        /// A Monster can be scouted at this location.
        /// </summary>
        /// <param name="Location"></param>
        /// <param name="IsMiniBoss">True if the Monster appears here as a mini boss.</param>
        /// <param name="Chance">How likely the Monster is to appear, in percent, if the data says.</param>
        /// <param name="ConditionMasks">One mask per GameData.ConditionAxes: the values under which the Monster appears.</param>
        public sealed record ScoutSpot(Location Location, bool IsMiniBoss, double? Chance, IReadOnlyList<int> ConditionMasks);

        /// <summary>
        /// A Monster can hatch from eggs of this grade.
        /// </summary>
        /// <param name="Grade">E.g. Gold.</param>
        /// <param name="UnlockLocation">Eggs of this grade can be found once this location is unlocked. Null if that is not known.</param>
        public sealed record EggSource(string Grade, Location? UnlockLocation);

        /// <summary>
        /// All of the pre-computed and cached data of one game. It is created once and re-used many times.
        /// Everything but the SolverIndex is cheap to make. The SolverIndex is made the first time that it is asked for,
        /// so that code that only shows the game's data (the web app's pages) never pays for it.
        /// </summary>
        public sealed class GameData
        {
            private readonly Lazy<SolverIndex> solverIndex;

            internal GameData(Game game, Monster[] monsterIdToMonster, Location[] locations, ConditionAxis[] conditionAxes, ScoutSpot[][] monsterIdToScoutSpots, EggSource?[] monsterIdToEggSource, bool[] monsterIdToIsHardToScout, Recipe[] recipes)
            {
                Game = game;
                MonsterIdToMonster = monsterIdToMonster;
                MonsterNameToMonster = monsterIdToMonster.ToDictionary(monster => monster.Name);
                Locations = locations;
                ConditionAxes = conditionAxes;
                MonsterIdToScoutSpots = monsterIdToScoutSpots;
                MonsterIdToEggSource = monsterIdToEggSource;
                MonsterIdToIsHardToScout = monsterIdToIsHardToScout;
                Recipes = recipes;

                List<Recipe>[] byResult = CreateEmptyLists<Recipe>(monsterIdToMonster.Length);
                List<Recipe>[] bySpecialIngredient = CreateEmptyLists<Recipe>(monsterIdToMonster.Length);
                foreach (Recipe recipe in recipes)
                {
                    byResult[recipe.Result.ID].Add(recipe);
                    foreach (RecipeIngredient ingredient in recipe.Ingredients)
                    {
                        // A Monster that a recipe names twice is still only listed once.
                        if (ingredient is MonsterIngredient named && bySpecialIngredient[named.Monster.ID].LastOrDefault() != recipe)
                        {
                            bySpecialIngredient[named.Monster.ID].Add(recipe);
                        }
                    }
                }
                ResultMonsterIdToRecipes = byResult.Select(list => list.ToArray()).ToArray();
                SpecialIngredientMonsterIdToRecipes = bySpecialIngredient.Select(list => list.ToArray()).ToArray();

                solverIndex = new Lazy<SolverIndex>(() => SolverIndexUtils.CreateSolverIndex(this));
                SynthIdToSynth = new SynthesisList(this);
            }

            public Game Game { get; }

            /// <summary>
            /// Given the Monster's ID, find its record.
            /// </summary>
            public Monster[] MonsterIdToMonster { get; }

            /// <summary>
            /// Given the Monster's name, find its record.
            /// </summary>
            public Dictionary<string, Monster> MonsterNameToMonster { get; }

            /// <summary>
            /// The locations that the story unlocks, in that order. Given a progress level, find the location that it stands for.
            /// DQM3 has 35 and DQM4 has 38.
            /// </summary>
            public Location[] Locations { get; }

            /// <summary>
            /// What decides whether a Monster shows up at a location: season and weather in DQM3, time of day and environment in DQM4.
            /// </summary>
            public ConditionAxis[] ConditionAxes { get; }

            /// <summary>
            /// Given the Monster's ID, find where it can be scouted, earliest location first. Empty for a Monster that cannot be scouted.
            /// </summary>
            public ScoutSpot[][] MonsterIdToScoutSpots { get; }

            /// <summary>
            /// Given the Monster's ID, find the eggs that it can hatch from, or null.
            /// This says so for every Monster that hatches from eggs, not just for the ones that can only be had that way.
            /// </summary>
            public EggSource?[] MonsterIdToEggSource { get; }

            /// <summary>
            /// Given the Monster's ID, find whether scouting it is something that a plan should avoid: the metal slimes (HardToScout.json).
            /// Scouting one of these is a hard acquisition, like hatching an egg or obtaining a Monster by special means. See IsHardAcquisition.
            /// </summary>
            public bool[] MonsterIdToIsHardToScout { get; }

            /// <summary>
            /// Every recipe of the game, the way the game states it.
            /// </summary>
            public Recipe[] Recipes { get; }

            /// <summary>
            /// Given the Monster's ID, find the recipes that make it.
            /// </summary>
            public Recipe[][] ResultMonsterIdToRecipes { get; }

            /// <summary>
            /// Given the Monster's ID, find the recipes that name it as an ingredient.
            /// This is also known as "reverse search". Only considers special ingredients, not constraint based ones.
            /// i.e., Behemoth Slime => [(Behemoth Slime, Behemoth Slime) => King Slime, ...]
            /// </summary>
            public Recipe[][] SpecialIngredientMonsterIdToRecipes { get; }

            /// <summary>
            /// Given the Synthesis's ID, find its record. DQM3 has 144821 of them, so the records are only made when they are asked for.
            /// </summary>
            public IReadOnlyList<Synthesis> SynthIdToSynth { get; }

            /// <summary>
            /// Array based copy of the synthesis graph, plus per progress level acquisition and from-scratch cost tables.
            /// This is what the Solver actually reads.
            /// </summary>
            public SolverIndex SolverIndex => solverIndex.Value;
        }

        /// <summary>
        /// Makes the Synthesis records out of the SolverIndex when they are asked for.
        /// </summary>
        private sealed class SynthesisList(GameData gameData) : IReadOnlyList<Synthesis>
        {
            public int Count => gameData.SolverIndex.SynthResults.Length;

            public Synthesis this[int index]
            {
                get
                {
                    SolverIndex solverIndex = gameData.SolverIndex;
                    Monster[] monsters = gameData.MonsterIdToMonster;
                    ReadOnlySpan<ushort> ingredients = solverIndex.SynthIngredients.AsSpan(solverIndex.SynthIngredientStarts[index]..solverIndex.SynthIngredientStarts[index + 1]);
                    Ingredients record = ingredients.Length == 2
                        ? new Parents(monsters[ingredients[0]], monsters[ingredients[1]], (solverIndex.SynthSpecialFlags[index] & 1) != 0, (solverIndex.SynthSpecialFlags[index] & 2) != 0)
                        : new Grandparents(monsters[ingredients[0]], monsters[ingredients[1]], monsters[ingredients[2]], monsters[ingredients[3]]);
                    return new Synthesis(index, record, monsters[solverIndex.SynthResults[index]]);
                }
            }

            public IEnumerator<Synthesis> GetEnumerator()
            {
                for (int synthId = 0; synthId < Count; synthId++)
                {
                    yield return this[synthId];
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        private static List<T>[] CreateEmptyLists<T>(int count)
        {
            List<T>[] lists = new List<T>[count];
            for (int i = 0; i < count; i++)
            {
                lists[i] = [];
            }
            return lists;
        }

        public static RankType MinRank(RankType rank1, RankType rank2) => rank1 < rank2 ? rank1 : rank2;

        /// <summary>
        /// Reads the family and rank of a row of Monster.json. False if either is not one that this code knows.
        /// </summary>
        private static bool TryGetFamilyAndRank(MonsterJson monsterJson, out FamilyType family, out RankType rank)
        {
            family = default;
            rank = default;
            if (monsterJson.FamilyId is < byte.MinValue or > byte.MaxValue || monsterJson.RankId is < byte.MinValue or > byte.MaxValue)
            {
                return false;
            }
            family = (FamilyType)monsterJson.FamilyId;
            rank = (RankType)monsterJson.RankId;
            return Enum.IsDefined(family) && Enum.IsDefined(rank);
        }

        /// <summary>
        /// The conditions of one game, and for each of them how to read it off a row of MonsterLocation.json.
        /// </summary>
        private sealed class AxisReader(ConditionAxis axis, Dictionary<int, int> idToBit, Func<MonsterLocationJson, int?> getId)
        {
            public ConditionAxis Axis => axis;

            /// <summary>
            /// The mask for one row. A row that does not say counts as every value.
            /// </summary>
            public int GetMask(MonsterLocationJson row) => getId(row) is int id && idToBit.TryGetValue(id, out int bit) ? 1 << bit : axis.FullMask;
        }

        private static void AddAxis(List<AxisReader> readers, string name, IEnumerable<(int Id, string Name)> values, Func<MonsterLocationJson, int?> getId, string? unremarkable)
        {
            (int Id, string Name)[] ordered = values.OrderBy(value => value.Id).ToArray();
            if (ordered.Length == 0)
            {
                // The game does not have this condition.
                return;
            }
            if (ordered.Length > 30)
            {
                throw new InvalidDataException($"{name} has {ordered.Length} values, and at most 30 fit.");
            }
            Dictionary<int, int> idToBit = [];
            for (int bit = 0; bit < ordered.Length; bit++)
            {
                idToBit[ordered[bit].Id] = bit;
            }
            readers.Add(new AxisReader(new ConditionAxis(name, ordered.Select(value => value.Name).ToArray(), unremarkable), idToBit, getId));
        }

        /// <summary>
        /// Creates a pre-computed cache of data meant to be created once and used by the Solver and by the web app.
        ///
        /// The json tables refer to each other by ID. This resolves all of that:
        /// - Monster IDs are Monster.json's Number minus 1. A row without a Number is a placeholder for a family and rank that recipes use, not a Monster.
        /// - Progress levels are the rows of LocationProgression.json ordered by unlock_order. A location that is not listed there does not count.
        /// - A Monster can be scouted wherever MonsterLocation.json says it appears, as a mini boss or not.
        /// - A recipe is kept if its result and all of its ingredients are known. A grandparent recipe has to name four Monsters.
        ///
        /// The recipes are only flattened into Syntheses when the SolverIndex is first asked for: see SolverIndexUtils.CreateSolverIndex.
        /// </summary>
        /// <param name="game">The game that the data is of.</param>
        /// <param name="json">The game's tables.</param>
        /// <returns></returns>
        public static GameData GetGameData(Game game, GameJson json)
        {
            ArgumentNullException.ThrowIfNull(json);

            // Monsters, and the placeholders for a family and rank.
            Dictionary<int, Monster> jsonIdToMonster = [];
            Dictionary<int, FamilyIngredient> jsonIdToFamily = [];
            foreach (MonsterJson monsterJson in json.Monsters)
            {
                if (!TryGetFamilyAndRank(monsterJson, out FamilyType family, out RankType rank))
                {
                    continue;
                }
                if (monsterJson.Number is int number)
                {
                    jsonIdToMonster[monsterJson.MonsterId] = new Monster(number - 1, monsterJson.Name, family, rank, monsterJson.Identifier);
                }
                else
                {
                    jsonIdToFamily[monsterJson.MonsterId] = new FamilyIngredient(family, rank);
                }
            }
            Monster[] monsters = jsonIdToMonster.Values.OrderBy(monster => monster.ID).ToArray();
            for (int monsterId = 0; monsterId < monsters.Length; monsterId++)
            {
                if (monsters[monsterId].ID != monsterId)
                {
                    throw new InvalidDataException($"The Monsters have to be numbered from 1 to {monsters.Length}, without gaps or repeats. There is a problem at {monsters[monsterId].Name}.");
                }
            }

            // Locations, in the order in which they are unlocked.
            LocationProgression[] progressions = json.LocationProgressions.OrderBy(progression => progression.UnlockOrder).ToArray();
            Location[] locations = new Location[progressions.Length];
            Dictionary<string, Location> nameToLocation = [];
            for (int level = 0; level < progressions.Length; level++)
            {
                locations[level] = new Location(level, progressions[level].Location, progressions[level].Region ?? progressions[level].Circle);
                nameToLocation.Add(locations[level].Name, locations[level]);
            }
            Dictionary<int, Location> jsonIdToLocation = [];
            foreach (LocationJson locationJson in json.Locations)
            {
                if (nameToLocation.TryGetValue(locationJson.Name, out Location? location))
                {
                    jsonIdToLocation[locationJson.LocationId] = location;
                }
            }

            // Where each Monster can be scouted. The rows of one Monster at one location are merged.
            List<AxisReader> axisReaders = [];
            AddAxis(axisReaders, "Season", json.Seasons.Select(season => (season.SeasonId, season.Name)), row => row.SeasonId, null);
            AddAxis(axisReaders, "Weather", json.Weathers.Select(weather => (weather.WeatherId, weather.Name)), row => row.WeatherId, null);
            AddAxis(axisReaders, "Time of day", json.TimesOfDay.Select(time => (time.TimeOfDayId, time.Name)), row => row.TimeOfDayId, null);
            AddAxis(axisReaders, "Environment", json.Environments.Select(environment => (environment.EnvironmentId, environment.Name)), row => row.EnvironmentId, "Normal");

            Dictionary<(int MonsterId, int Level, bool IsMiniBoss), (int[] Masks, double? Chance)> spots = [];
            foreach (MonsterLocationJson row in json.MonsterLocations)
            {
                if (!jsonIdToMonster.TryGetValue(row.MonsterId, out Monster? monster) || !jsonIdToLocation.TryGetValue(row.LocationId, out Location? location))
                {
                    continue;
                }
                (int, int, bool) key = (monster.ID, location.ProgressLevel, row.IsMiniBoss);
                (int[] Masks, double? Chance) spot = spots.TryGetValue(key, out (int[] Masks, double? Chance) found) ? found : (new int[axisReaders.Count], null);
                for (int axis = 0; axis < axisReaders.Count; axis++)
                {
                    spot.Masks[axis] |= axisReaders[axis].GetMask(row);
                }
                if (row.Chance is double chance && !(spot.Chance >= chance))
                {
                    spot.Chance = chance;
                }
                spots[key] = spot;
            }
            List<ScoutSpot>[] scoutSpots = CreateEmptyLists<ScoutSpot>(monsters.Length);
            foreach (((int monsterId, int level, bool isMiniBoss), (int[] masks, double? spotChance)) in spots.OrderBy(spot => spot.Key.Level).ThenBy(spot => spot.Key.IsMiniBoss))
            {
                scoutSpots[monsterId].Add(new ScoutSpot(locations[level], isMiniBoss, spotChance, masks));
            }

            // The eggs that Monsters hatch from.
            Dictionary<int, string> eggTypeIdToGrade = json.EggTypes.ToDictionary(eggType => eggType.EggTypeId, eggType => eggType.Name);
            Dictionary<string, string> gradeToLocationName = json.EggGradeUnlocks.ToDictionary(unlock => unlock.Grade, unlock => unlock.UnlockLocation);
            EggSource?[] eggSources = new EggSource?[monsters.Length];
            foreach (MonsterJson monsterJson in json.Monsters)
            {
                if (monsterJson.EggTypeId is int eggTypeId &&
                    jsonIdToMonster.TryGetValue(monsterJson.MonsterId, out Monster? monster) &&
                    eggTypeIdToGrade.TryGetValue(eggTypeId, out string? grade))
                {
                    Location? unlockLocation = gradeToLocationName.TryGetValue(grade, out string? locationName) ? nameToLocation.GetValueOrDefault(locationName) : null;
                    eggSources[monster.ID] = new EggSource(grade, unlockLocation);
                }
            }

            // The recipes, the way the game states them.
            RecipeIngredient? GetIngredient(int jsonId) =>
                jsonIdToMonster.TryGetValue(jsonId, out Monster? monster) ? new MonsterIngredient(monster) : jsonIdToFamily.GetValueOrDefault(jsonId);

            List<Recipe> recipes = [];
            foreach (MonsterSynthesisJson row in json.MonsterSyntheses)
            {
                if (!jsonIdToMonster.TryGetValue(row.MonsterResultId, out Monster? result))
                {
                    continue;
                }
                RecipeIngredient?[] ingredients;
                if (row.MonsterParent1Id is int parent1 && row.MonsterParent2Id is int parent2)
                {
                    ingredients = [GetIngredient(parent1), GetIngredient(parent2)];
                }
                else if (row.MonsterGrandParent1AId is int grandparent1A && row.MonsterGrandParent1BId is int grandparent1B &&
                    row.MonsterGrandParent2AId is int grandparent2A && row.MonsterGrandParent2BId is int grandparent2B)
                {
                    ingredients = [GetIngredient(grandparent1A), GetIngredient(grandparent1B), GetIngredient(grandparent2A), GetIngredient(grandparent2B)];
                    if (ingredients.Any(ingredient => ingredient is not MonsterIngredient))
                    {
                        continue;
                    }
                }
                else
                {
                    continue;
                }
                if (ingredients.All(ingredient => ingredient != null))
                {
                    recipes.Add(new Recipe(recipes.Count, result, ingredients.Select(ingredient => ingredient!).ToArray(), Math.Max(0, row.MinPlusTotal)));
                }
            }

            // The Monsters that are hard to scout.
            Dictionary<string, Monster> nameToMonster = monsters.ToDictionary(monster => monster.Name);
            bool[] isHardToScout = new bool[monsters.Length];
            foreach (HardToScoutJson row in json.HardToScout)
            {
                if (nameToMonster.TryGetValue(row.Monster, out Monster? monster))
                {
                    isHardToScout[monster.ID] = true;
                }
            }

            return new GameData(game, monsters, locations, axisReaders.Select(reader => reader.Axis).ToArray(), scoutSpots.Select(list => list.ToArray()).ToArray(), eggSources, isHardToScout, recipes.ToArray());
        }

        /// <summary>
        /// Helper method that creates the GameData of a game from its json sources.
        /// </summary>
        /// <returns></returns>
        public static GameData GetGameData(Game game) => GetGameData(game, GetGameJson(game));

        /// <summary>
        /// The places where a Monster can be scouted by a player who has unlocked the locations up to a progress level, earliest location first.
        /// </summary>
        public static IEnumerable<ScoutSpot> GetScoutSpots(this GameData gameData, Monster monster, int progressLevel)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(monster);
            return gameData.MonsterIdToScoutSpots[monster.ID].Where(spot => spot.Location.ProgressLevel <= progressLevel);
        }

        /// <summary>
        /// What a player has to know about a ScoutSpot besides the location, as short pieces of text:
        /// the conditions under which the Monster appears there ("Spring, Summer"), whether it is a mini boss, and how likely it is to appear.
        /// A condition that does not restrict anything is left out.
        /// </summary>
        public static List<string> GetScoutNotes(this GameData gameData, ScoutSpot spot)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(spot);
            List<string> notes = [];
            for (int axisId = 0; axisId < gameData.ConditionAxes.Length; axisId++)
            {
                ConditionAxis axis = gameData.ConditionAxes[axisId];
                int mask = spot.ConditionMasks[axisId];
                if (mask == axis.FullMask)
                {
                    continue;
                }
                List<string> values = [];
                for (int bit = 0; bit < axis.Values.Count; bit++)
                {
                    if ((mask & (1 << bit)) != 0 && axis.Values[bit] != axis.Unremarkable)
                    {
                        values.Add(axis.Values[bit]);
                    }
                }
                if (values.Count > 0)
                {
                    notes.Add(string.Join(", ", values));
                }
            }
            if (spot.IsMiniBoss)
            {
                notes.Add("Mini boss");
            }
            if (spot.Chance is double chance && chance < 100)
            {
                notes.Add(string.Create(CultureInfo.InvariantCulture, $"{chance:0.#}% chance"));
            }
            return notes;
        }

        /// <summary>
        /// Takes the ingredients of a synthesis and flattens them into an IEnumerable.
        /// </summary>
        /// <param name="synthesis"></param>
        /// <returns></returns>
        public static IEnumerable<Monster> GetIngredients(this Synthesis synthesis)
        {
            ArgumentNullException.ThrowIfNull(synthesis);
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
        /// Helper method that turns a Dictionary containing just monster names, into a proper inventory (Dictionary<Monster, int>).
        /// </summary>
        /// <param name="monstersByName"></param>
        /// <param name="nameInventory"></param>
        /// <returns></returns>
        public static Dictionary<Monster, int> InventoryFromNames(this Dictionary<string, Monster> monstersByName, Dictionary<string, int> nameInventory)
        {
            ArgumentNullException.ThrowIfNull(monstersByName);
            ArgumentNullException.ThrowIfNull(nameInventory);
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
    }
}
