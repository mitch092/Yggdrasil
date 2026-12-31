using System;
using System.Collections.Generic;
using System.Linq;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverIndexUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Tests
{
    /// <summary>
    /// What the tests need to know about hard acquisitions and hard Monsters, worked out here in the plainest way there is, and not with the Solver's own code:
    /// the tests compare the two.
    /// </summary>
    internal static class HardMonsters
    {
        /// <summary>
        /// How the Monster is acquired at a progress level, or null if it cannot be.
        /// </summary>
        public static AcquireType? Acquisition(GameData gameData, Monster monster, int progressLevel) => gameData.GetAcquireType(monster, progressLevel);

        /// <summary>
        /// True if the Monster can be acquired at the progress level, but only by a hard acquisition: an egg, special means, or scouting a Monster that is hard to scout.
        /// </summary>
        public static bool IsHardToAcquire(GameData gameData, Monster monster, int progressLevel) =>
            Acquisition(gameData, monster, progressLevel) is AcquireType acquireType && (acquireType != AcquireType.Scout || gameData.MonsterIdToIsHardToScout[monster.ID]);

        /// <summary>
        /// The hardness of every Monster: the fewest hard acquisitions that making it out of nothing takes, with every location unlocked.
        /// Found by going over all Syntheses again and again until nothing gets lower. A Monster that cannot be made at all gets the highest hardness that there is.
        /// </summary>
        public static int[] ComputeHardness(GameData gameData)
        {
            Monster[] monsters = gameData.MonsterIdToMonster;
            int lastLevel = gameData.Locations.Length - 1;
            int[] hardness = new int[monsters.Length];
            foreach (Monster monster in monsters)
            {
                hardness[monster.ID] = lastLevel < 0 || Acquisition(gameData, monster, lastLevel) == null ? int.MaxValue : IsHardToAcquire(gameData, monster, lastLevel) ? 1 : 0;
            }
            List<(int Result, int[] Ingredients)> synths = gameData.SynthIdToSynth
                .Select(synth => (synth.Result.ID, synth.GetIngredients().Select(monster => monster.ID).ToArray()))
                .ToList();
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach ((int result, int[] ingredients) in synths)
                {
                    if (ingredients.All(ingredient => hardness[ingredient] != int.MaxValue) && ingredients.Sum(ingredient => (long)hardness[ingredient]) < hardness[result])
                    {
                        hardness[result] = ingredients.Sum(ingredient => hardness[ingredient]);
                        changed = true;
                    }
                }
            }
            int highest = hardness.Where(value => value != int.MaxValue).DefaultIfEmpty(0).Max();
            return hardness.Select(value => value == int.MaxValue ? highest : value).ToArray();
        }

        /// <summary>
        /// For every Monster, the best that can be done with an empty inventory at a progress level when hard acquisitions are avoided at any price:
        /// the fewest hard acquisitions, and the fewest actions that a plan with that many hard acquisitions takes. Null for a Monster that cannot be had.
        /// The two numbers are kept apart and compared one after the other, so no weight comes into it. A hard acquisition can also be given a weight in actions (weight > 0),
        /// which turns the pair into what a Solver that weighs them would find: (hard acquisitions, actions) of the plan with the lowest actions + weight * hard acquisitions.
        /// </summary>
        public static (int Hard, int Actions)?[] FromScratch(GameData gameData, int progressLevel, int weight = 0)
        {
            SolverIndex index = gameData.SolverIndex;
            Monster[] monsters = gameData.MonsterIdToMonster;
            int monsterCount = monsters.Length;
            (int Hard, int Actions)?[] best = new (int Hard, int Actions)?[monsterCount];
            bool[] finalized = new bool[monsterCount];

            // Lower is better: hard acquisitions first, or the weighted sum.
            bool Better((int Hard, int Actions) a, (int Hard, int Actions) b) => weight > 0
                ? a.Actions + ((long)weight * a.Hard) < b.Actions + ((long)weight * b.Hard)
                : a.Hard != b.Hard ? a.Hard < b.Hard : a.Actions < b.Actions;

            foreach (Monster monster in monsters)
            {
                if (Acquisition(gameData, monster, progressLevel) != null)
                {
                    best[monster.ID] = (IsHardToAcquire(gameData, monster, progressLevel) ? 1 : 0, 1);
                }
            }
            while (true)
            {
                int next = -1;
                for (int monsterId = 0; monsterId < monsterCount; monsterId++)
                {
                    if (!finalized[monsterId] && best[monsterId] is (int, int) candidate && (next < 0 || Better(candidate, best[next]!.Value)))
                    {
                        next = monsterId;
                    }
                }
                if (next < 0)
                {
                    break;
                }
                finalized[next] = true;
                for (int i = index.UsedInStarts[next]; i < index.UsedInStarts[next + 1]; i++)
                {
                    int synthId = index.UsedIn[i];
                    int result = index.SynthResults[synthId];
                    if (finalized[result])
                    {
                        continue;
                    }
                    (int Hard, int Actions) total = (0, 1);
                    bool ready = true;
                    for (int j = index.SynthIngredientStarts[synthId]; j < index.SynthIngredientStarts[synthId + 1] && ready; j++)
                    {
                        int ingredient = index.SynthIngredients[j];
                        ready = finalized[ingredient];
                        if (ready)
                        {
                            total = (total.Hard + best[ingredient]!.Value.Hard, total.Actions + best[ingredient]!.Value.Actions);
                        }
                    }
                    if (ready && (best[result] is not (int, int) known || Better(total, known)))
                    {
                        best[result] = total;
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// The number of hard acquisitions in a list of actions.
        /// </summary>
        public static int CountHardAcquisitions(GameData gameData, List<GameAction> actions) =>
            actions.Count(action => action is AcquireAction acquire && (acquire.AcquireType != AcquireType.Scout || gameData.MonsterIdToIsHardToScout[acquire.Monster.ID]));

        /// <summary>
        /// How many of each Monster a plan takes out of the inventory for good: what its Syntheses use of a Monster, less what the plan itself gets or makes of it.
        /// </summary>
        public static Dictionary<Monster, int> UsedUp(List<GameAction> actions, Monster target)
        {
            Dictionary<Monster, int> balance = new() { [target] = 1 };
            foreach (GameAction action in actions)
            {
                if (action is AcquireAction acquire)
                {
                    balance[acquire.Monster] = balance.GetValueOrDefault(acquire.Monster) - 1;
                }
                else if (action is SynthAction synth)
                {
                    balance[synth.Synthesis.Result] = balance.GetValueOrDefault(synth.Synthesis.Result) - 1;
                    foreach (Monster ingredient in synth.Synthesis.GetIngredients())
                    {
                        balance[ingredient] = balance.GetValueOrDefault(ingredient) + 1;
                    }
                }
            }
            return balance.Where(pair => pair.Value > 0).ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        /// <summary>
        /// What a plan costs, the way SolverIndexUtils.HardAcquisitionWeight puts it in words:
        /// its actions, plus the weight of its hard acquisitions, plus the weight of the hardness of the Monsters that it takes out of the inventory.
        /// </summary>
        public static long PlanCost(GameData gameData, int[] hardness, List<GameAction> actions, Monster target)
        {
            long cost = actions.Count + ((long)HardAcquisitionWeight * CountHardAcquisitions(gameData, actions));
            foreach ((Monster monster, int count) in UsedUp(actions, target))
            {
                cost += (long)HardnessWeight * hardness[monster.ID] * count;
            }
            return cost;
        }

        /// <summary>
        /// What the Solver reports as the cost of a plan that costs PlanCost: the same, less the weight of the target's hardness, which no plan for that target can do anything about.
        /// </summary>
        public static long SolverCost(GameData gameData, int[] hardness, List<GameAction> actions, Monster target) =>
            actions.Count == 0 ? 0 : PlanCost(gameData, hardness, actions, target) - ((long)HardnessWeight * hardness[target.ID]);

        /// <summary>
        /// What one action costs when costs are counted per action (SolverUtils.GetActionCost), from the hardness of the Monsters involved.
        /// </summary>
        public static int ActionCost(GameData gameData, int[] hardness, GameAction action) => action switch
        {
            AcquireAction acquire => acquire.AcquireType != AcquireType.Scout || gameData.MonsterIdToIsHardToScout[acquire.Monster.ID]
                ? 1 + HardAcquisitionWeight - (HardnessWeight * hardness[acquire.Monster.ID])
                : 1,
            SynthAction synth => 1 + (HardnessWeight * (synth.Synthesis.GetIngredients().Sum(monster => hardness[monster.ID]) - hardness[synth.Synthesis.Result.ID])),
            _ => throw new ArgumentException("This kind of action is not known.", nameof(action)),
        };
    }
}
