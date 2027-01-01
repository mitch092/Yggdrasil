using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Yggdrasil.Main;
using static Yggdrasil.Baker.Json.GameJsonUtils;
using static Yggdrasil.Baker.Json.HardToScoutJsonUtils;
using static Yggdrasil.Baker.Json.LocationJsonUtils;
using static Yggdrasil.Baker.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Baker.Json.MonsterJsonUtils;
using static Yggdrasil.Baker.Json.MonsterLocationJsonUtils;
using static Yggdrasil.Baker.Json.MonsterSynthesisJsonUtils;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Baker.Rules
{
    /// <summary>
    /// The first half of the rules: what a game's tables say, as a GameData. The second half is SolverIndexBuilder, which turns the recipes of that GameData into what the Solver reads.
    ///
    /// This runs when the program is built, for the two real games (see Program), and it runs in the tests, for the games that they make up.
    /// It never runs in the web app, which gets the real games as code (Yggdrasil.Games).
    /// </summary>
    public static class GameDataBuilder
    {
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
        /// Makes a game out of its tables: the catalog here, and the SolverIndex by SolverIndexBuilder when it is first asked for.
        ///
        /// The json tables refer to each other by ID. This resolves all of that:
        /// - Monster IDs are Monster.json's Number minus 1. A row without a Number is a placeholder for a family and rank that recipes use, not a Monster.
        /// - Progress levels are the rows of LocationProgression.json ordered by unlock_order. A location that is not listed there does not count.
        /// - A Monster can be scouted wherever MonsterLocation.json says it appears, as a mini boss or not.
        /// - A recipe is kept if its result and all of its ingredients are known. A grandparent recipe has to name four Monsters.
        /// </summary>
        /// <param name="game">The game that the data is of.</param>
        /// <param name="json">The game's tables.</param>
        /// <returns></returns>
        public static GameData Build(Game game, GameJson json)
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

            return new GameData(game, monsters, locations, axisReaders.Select(reader => reader.Axis).ToArray(), scoutSpots.Select(list => list.ToArray()).ToArray(), eggSources, isHardToScout, recipes.ToArray(), SolverIndexBuilder.Build);
        }

        /// <summary>
        /// Makes one of the real games out of its data files. This is what the Baker does for each of them, before it writes the game down as code.
        /// </summary>
        /// <returns></returns>
        public static GameData Build(Game game) => Build(game, GetGameJson(game));

        private static List<T>[] CreateEmptyLists<T>(int count)
        {
            List<T>[] lists = new List<T>[count];
            for (int i = 0; i < count; i++)
            {
                lists[i] = [];
            }
            return lists;
        }
    }
}
