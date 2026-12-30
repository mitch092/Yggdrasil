using System;
using System.Collections.Generic;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Yggdrasil.Main
{
    /// <summary>
    /// A compact, array based copy of the synthesis graph, plus per progress level tables, built once for the Solver.
    /// Everything is indexed by Monster ID, Synthesis ID or progress level, so the Solver never has to chase object references.
    /// </summary>
    /// <param name="MonsterCount">The number of Monsters.</param>
    /// <param name="SynthResults">Given a Synthesis ID, the ID of the Monster it produces.</param>
    /// <param name="SynthIngredientStarts">Given a Synthesis ID i, its ingredients are SynthIngredients[SynthIngredientStarts[i] .. SynthIngredientStarts[i + 1]].</param>
    /// <param name="SynthIngredients">The ingredient Monster IDs of every Synthesis, back to back. A Monster needed twice is listed twice.</param>
    /// <param name="UsedInStarts">Given a Monster ID m, the Syntheses that consume it are UsedIn[UsedInStarts[m] .. UsedInStarts[m + 1]].</param>
    /// <param name="UsedIn">Synthesis IDs grouped by ingredient. Each Synthesis is listed once per distinct ingredient.</param>
    /// <param name="ProducedByStarts">Given a Monster ID m, the Syntheses that produce it are ProducedBy[ProducedByStarts[m] .. ProducedByStarts[m + 1]].</param>
    /// <param name="ProducedBy">Synthesis IDs grouped by result, ascending within each group.</param>
    /// <param name="AcquireKinds">[progress level][Monster ID]: NotAcquirable, or how the Monster can be acquired at that level (see ToAcquireKind).</param>
    /// <param name="ScratchCosts">[progress level][Monster ID]: the fewest actions needed to get the Monster starting from an empty inventory, or Unobtainable.</param>
    /// <param name="ScratchSynths">[progress level][Monster ID]: the Synthesis that the cheapest from-scratch plan ends with, or NoSynthesis if the Monster is acquired directly (or is unobtainable).</param>
    public sealed record SolverIndex(
        int MonsterCount,
        ushort[] SynthResults,
        int[] SynthIngredientStarts,
        ushort[] SynthIngredients,
        int[] UsedInStarts,
        int[] UsedIn,
        int[] ProducedByStarts,
        int[] ProducedBy,
        byte[][] AcquireKinds,
        int[][] ScratchCosts,
        int[][] ScratchSynths);

    public static class SolverIndexUtils
    {
        public const int Unobtainable = int.MaxValue;
        public const int NoSynthesis = -1;
        public const byte NotAcquirable = 0;

        public static byte ToAcquireKind(AcquireType acquireType) => (byte)((int)acquireType + 1);

        public static AcquireType ToAcquireType(byte acquireKind) => (AcquireType)(acquireKind - 1);

        /// <summary>
        /// Builds the SolverIndex. Syntheses must be indexed by their ID.
        /// </summary>
        public static SolverIndex CreateSolverIndex(
            Monster[] monsterIdToMonster,
            Synthesis[] synthIdToSynth,
            HashSet<Monster>[] locationProgressIdToScoutableMonsters,
            HashSet<Monster>[] locationProgressIdToEggOnlyMonsters,
            HashSet<Monster> speciallyObtainedMonsters)
        {
            ArgumentNullException.ThrowIfNull(monsterIdToMonster);
            ArgumentNullException.ThrowIfNull(synthIdToSynth);
            ArgumentNullException.ThrowIfNull(locationProgressIdToScoutableMonsters);
            ArgumentNullException.ThrowIfNull(locationProgressIdToEggOnlyMonsters);
            ArgumentNullException.ThrowIfNull(speciallyObtainedMonsters);

            int monsterCount = monsterIdToMonster.Length;
            int synthCount = synthIdToSynth.Length;

            ushort[] synthResults = new ushort[synthCount];
            int[] synthIngredientStarts = new int[synthCount + 1];
            List<ushort> synthIngredients = new(synthCount * 2);
            int[] usedInStarts = new int[monsterCount + 1];
            int[] producedByStarts = new int[monsterCount + 1];

            for (int synthId = 0; synthId < synthCount; synthId++)
            {
                Synthesis synth = synthIdToSynth[synthId];
                synthResults[synthId] = (ushort)synth.Result.ID;
                producedByStarts[synth.Result.ID + 1]++;
                int start = synthIngredients.Count;
                foreach (Monster ingredient in synth.GetIngredients())
                {
                    ushort ingredientId = (ushort)ingredient.ID;
                    if (synthIngredients.IndexOf(ingredientId, start) < 0)
                    {
                        usedInStarts[ingredientId + 1]++;
                    }
                    synthIngredients.Add(ingredientId);
                }
                synthIngredientStarts[synthId + 1] = synthIngredients.Count;
            }

            for (int monsterId = 0; monsterId < monsterCount; monsterId++)
            {
                usedInStarts[monsterId + 1] += usedInStarts[monsterId];
                producedByStarts[monsterId + 1] += producedByStarts[monsterId];
            }

            ushort[] ingredients = synthIngredients.ToArray();
            int[] usedIn = new int[usedInStarts[monsterCount]];
            int[] producedBy = new int[synthCount];
            int[] usedInNext = usedInStarts.AsSpan(0, monsterCount).ToArray();
            int[] producedByNext = producedByStarts.AsSpan(0, monsterCount).ToArray();
            for (int synthId = 0; synthId < synthCount; synthId++)
            {
                producedBy[producedByNext[synthResults[synthId]]++] = synthId;
                int start = synthIngredientStarts[synthId];
                int end = synthIngredientStarts[synthId + 1];
                for (int i = start; i < end; i++)
                {
                    ushort ingredientId = ingredients[i];
                    if (Array.IndexOf(ingredients, ingredientId, start, i - start) < 0)
                    {
                        usedIn[usedInNext[ingredientId]++] = synthId;
                    }
                }
            }

            int levelCount = locationProgressIdToScoutableMonsters.Length;
            byte[][] acquireKinds = new byte[levelCount][];
            int[][] scratchCosts = new int[levelCount][];
            int[][] scratchSynths = new int[levelCount][];
            SolverIndex index = new(monsterCount, synthResults, synthIngredientStarts, ingredients, usedInStarts, usedIn, producedByStarts, producedBy, acquireKinds, scratchCosts, scratchSynths);

            for (int level = 0; level < levelCount; level++)
            {
                byte[] kinds = new byte[monsterCount];
                // Later assignments win, so scouting is preferred over eggs, and eggs over special means.
                foreach (Monster monster in speciallyObtainedMonsters)
                {
                    kinds[monster.ID] = ToAcquireKind(AcquireType.Special);
                }
                foreach (Monster monster in locationProgressIdToEggOnlyMonsters[level])
                {
                    kinds[monster.ID] = ToAcquireKind(AcquireType.Egg);
                }
                foreach (Monster monster in locationProgressIdToScoutableMonsters[level])
                {
                    kinds[monster.ID] = ToAcquireKind(AcquireType.Scout);
                }
                acquireKinds[level] = kinds;
                (scratchCosts[level], scratchSynths[level]) = index.ComputeScratchCosts(kinds);
            }

            return index;
        }

        /// <summary>
        /// For every Monster, finds the fewest actions needed to get it starting from an empty inventory, and the Synthesis that plan ends with.
        /// Because nothing is owned, every ingredient has to be made separately, so a Monster's cost is 1 if it can be acquired,
        /// and otherwise 1 + the costs of the ingredients of its cheapest Synthesis. Costs are finalized cheapest first (Knuth's generalization of Dijkstra's algorithm).
        /// </summary>
        private static (int[] Costs, int[] Synths) ComputeScratchCosts(this SolverIndex index, byte[] acquireKinds)
        {
            int monsterCount = index.MonsterCount;
            int[] costs = new int[monsterCount];
            int[] synths = new int[monsterCount];
            bool[] finalized = new bool[monsterCount];
            for (int monsterId = 0; monsterId < monsterCount; monsterId++)
            {
                costs[monsterId] = acquireKinds[monsterId] != NotAcquirable ? 1 : Unobtainable;
                synths[monsterId] = NoSynthesis;
            }

            while (true)
            {
                int cheapest = -1;
                for (int monsterId = 0; monsterId < monsterCount; monsterId++)
                {
                    if (!finalized[monsterId] && costs[monsterId] != Unobtainable && (cheapest < 0 || costs[monsterId] < costs[cheapest]))
                    {
                        cheapest = monsterId;
                    }
                }
                if (cheapest < 0)
                {
                    break;
                }
                finalized[cheapest] = true;

                for (int i = index.UsedInStarts[cheapest]; i < index.UsedInStarts[cheapest + 1]; i++)
                {
                    int synthId = index.UsedIn[i];
                    int result = index.SynthResults[synthId];
                    if (finalized[result])
                    {
                        continue;
                    }
                    long cost = 1;
                    bool ready = true;
                    for (int j = index.SynthIngredientStarts[synthId]; j < index.SynthIngredientStarts[synthId + 1]; j++)
                    {
                        int ingredient = index.SynthIngredients[j];
                        if (!finalized[ingredient])
                        {
                            ready = false;
                            break;
                        }
                        cost += costs[ingredient];
                    }
                    // Ties go to the lowest Synthesis ID, so the result does not depend on the order in which Syntheses are visited.
                    if (ready && cost < Unobtainable && (cost < costs[result] || (cost == costs[result] && synths[result] > synthId)))
                    {
                        costs[result] = (int)cost;
                        synths[result] = synthId;
                    }
                }
            }

            return (costs, synths);
        }
    }
}
