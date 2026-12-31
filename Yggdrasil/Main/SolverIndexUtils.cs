using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Yggdrasil.Main
{
    /// <summary>
    /// A compact, array based copy of the synthesis graph, plus per progress level tables, built once for the Solver.
    /// Everything is indexed by Monster ID, Synthesis ID or progress level, so the Solver never has to chase object references.
    /// </summary>
    public sealed class SolverIndex
    {
        internal SolverIndex(
            int monsterCount,
            ushort[] synthResults,
            int[] synthIngredientStarts,
            ushort[] synthIngredients,
            byte[] synthSpecialFlags,
            Dictionary<int, int> synthMinPlusTotals,
            int[] usedInStarts,
            int[] usedIn,
            int[] producedByStarts,
            int[] producedBy,
            byte[][] acquireKinds)
        {
            MonsterCount = monsterCount;
            SynthResults = synthResults;
            SynthIngredientStarts = synthIngredientStarts;
            SynthIngredients = synthIngredients;
            SynthSpecialFlags = synthSpecialFlags;
            SynthMinPlusTotals = synthMinPlusTotals;
            UsedInStarts = usedInStarts;
            UsedIn = usedIn;
            ProducedByStarts = producedByStarts;
            ProducedBy = producedBy;
            AcquireKinds = acquireKinds;

            Lazy<(int[] Costs, int[] Synths)>[] scratchTables = new Lazy<(int[] Costs, int[] Synths)>[acquireKinds.Length];
            for (int level = 0; level < scratchTables.Length; level++)
            {
                byte[] kinds = acquireKinds[level];
                scratchTables[level] = new Lazy<(int[] Costs, int[] Synths)>(() => this.ComputeScratchCosts(kinds));
            }
            ScratchCosts = new LevelTable(scratchTables, synths: false);
            ScratchSynths = new LevelTable(scratchTables, synths: true);
        }

        /// <summary>
        /// The number of Monsters.
        /// </summary>
        public int MonsterCount { get; }

        /// <summary>
        /// Given a Synthesis ID, the ID of the Monster it produces.
        /// </summary>
        public ushort[] SynthResults { get; }

        /// <summary>
        /// Given a Synthesis ID i, its ingredients are SynthIngredients[SynthIngredientStarts[i] .. SynthIngredientStarts[i + 1]].
        /// </summary>
        public int[] SynthIngredientStarts { get; }

        /// <summary>
        /// The ingredient Monster IDs of every Synthesis, back to back, ascending within a Synthesis. A Monster needed twice is listed twice.
        /// </summary>
        public ushort[] SynthIngredients { get; }

        /// <summary>
        /// Given a Synthesis ID, which of its ingredients its recipe names (bit i for ingredient i), as opposed to taking any Monster of a family.
        /// </summary>
        public byte[] SynthSpecialFlags { get; }

        /// <summary>
        /// The Syntheses that need the plus values of their ingredients to add up to some number, and that number.
        /// The Solver cannot count what that takes, so such a Synthesis is only kept if its result could not be made at all without it.
        /// </summary>
        public IReadOnlyDictionary<int, int> SynthMinPlusTotals { get; }

        /// <summary>
        /// Given a Monster ID m, the Syntheses that consume it are UsedIn[UsedInStarts[m] .. UsedInStarts[m + 1]].
        /// </summary>
        public int[] UsedInStarts { get; }

        /// <summary>
        /// Synthesis IDs grouped by ingredient. Each Synthesis is listed once per distinct ingredient.
        /// </summary>
        public int[] UsedIn { get; }

        /// <summary>
        /// Given a Monster ID m, the Syntheses that produce it are ProducedBy[ProducedByStarts[m] .. ProducedByStarts[m + 1]].
        /// </summary>
        public int[] ProducedByStarts { get; }

        /// <summary>
        /// Synthesis IDs grouped by result, ascending within each group.
        /// </summary>
        public int[] ProducedBy { get; }

        /// <summary>
        /// [progress level][Monster ID]: NotAcquirable, or how the Monster can be acquired at that level (see ToAcquireKind).
        /// </summary>
        public byte[][] AcquireKinds { get; }

        /// <summary>
        /// [progress level][Monster ID]: the fewest actions needed to get the Monster starting from an empty inventory, or Unobtainable.
        /// </summary>
        public LevelTable ScratchCosts { get; }

        /// <summary>
        /// [progress level][Monster ID]: the Synthesis that the cheapest from-scratch plan ends with, or NoSynthesis if the Monster is acquired directly (or is unobtainable).
        /// </summary>
        public LevelTable ScratchSynths { get; }

        /// <summary>
        /// A table with one array per progress level. The array of a level is computed the first time that it is asked for:
        /// a player is at one level at a time, and a level takes long enough in a browser that computing all of them up front would be felt.
        /// </summary>
        public sealed class LevelTable
        {
            private readonly Lazy<(int[] Costs, int[] Synths)>[] tables;
            private readonly bool synths;

            internal LevelTable(Lazy<(int[] Costs, int[] Synths)>[] tables, bool synths)
            {
                this.tables = tables;
                this.synths = synths;
            }

            /// <summary>
            /// The number of progress levels.
            /// </summary>
            public int Length => tables.Length;

            public int[] this[int level] => synths ? tables[level].Value.Synths : tables[level].Value.Costs;
        }
    }

    public static class SolverIndexUtils
    {
        public const int Unobtainable = int.MaxValue;
        public const int NoSynthesis = -1;
        public const byte NotAcquirable = 0;

        // For a Monster that no location or egg ever unlocks.
        private const int NeverUnlocked = int.MaxValue;

        // The reasons to leave a Synthesis out if its result can be made without it. See CreateSolverIndex.
        private const int NeedsPlus = 1;
        private const int NeedsSpeciallyObtained = 2;
        private const int NeedsEggOnly = 4;

        public static byte ToAcquireKind(AcquireType acquireType) => (byte)((int)acquireType + 1);

        public static AcquireType ToAcquireType(byte acquireKind) => (AcquireType)(acquireKind - 1);

        /// <summary>
        /// How a Monster can be acquired at a progress level, or null if it can only be synthesized (or not be had at all).
        /// </summary>
        public static AcquireType? GetAcquireType(this GameData gameData, Monster monster, int progressLevel)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(monster);
            byte[][] acquireKinds = gameData.SolverIndex.AcquireKinds;
            if (acquireKinds.Length == 0)
            {
                return null;
            }
            byte kind = acquireKinds[Math.Clamp(progressLevel, 0, acquireKinds.Length - 1)][monster.ID];
            return kind == NotAcquirable ? null : ToAcquireType(kind);
        }

        /// <summary>
        /// One Synthesis while the index is being built. A two parent Synthesis has -1 for its last two ingredients.
        /// </summary>
        private readonly record struct Candidate(int Result, int Ingredient1, int Ingredient2, int Ingredient3, int Ingredient4, byte SpecialFlags, int MinPlusTotal);

        /// <summary>
        /// Builds the SolverIndex of a game: flattens its recipes into Syntheses, decides how each Monster can be acquired, and lays it all out in arrays.
        ///
        /// Recipes are flattened to concrete Monsters. A recipe's two parents are each a Monster or "any Monster of a family", which gives three cases:
        /// - Monster x Monster: one Synthesis. Both ingredients are special, i.e. named by the recipe.
        /// - Monster x family: one Synthesis per Monster of that family whose rank is at most the rank of the named Monster and at most the rank that the recipe gives.
        /// - family x family: one Synthesis per pair of Monsters of those families of which one has exactly the recipe's rank (the lower one, if the two sides differ), and the other at most that rank.
        /// A recipe with four grandparents names four Monsters and is one Synthesis.
        ///
        /// Then, in this order:
        /// 1. A Synthesis whose result is also one of its ingredients is dropped.
        /// 2. The same result out of the same ingredients is one Synthesis. If recipes disagree on which ingredients are special, the most special one stays.
        /// 3. Monsters are classified. One that can be scouted nowhere and is the result of no Synthesis is "special":
        ///    egg-only if it hatches from an egg whose grade unlocks somewhere, and otherwise specially obtained.
        /// 4. Per result, Syntheses are dropped that need a plus total, then those with a specially obtained ingredient, then those with an egg-only ingredient.
        ///    Each of these three is skipped for a result that it would leave with no Synthesis at all.
        /// 5. Syntheses are ordered by result, two parent ones before grandparent ones, and then by ingredients. The position is the Synthesis ID.
        /// </summary>
        public static SolverIndex CreateSolverIndex(GameData gameData)
        {
            ArgumentNullException.ThrowIfNull(gameData);

            Monster[] monsters = gameData.MonsterIdToMonster;
            int monsterCount = monsters.Length;
            int levelCount = gameData.Locations.Length;
            if (monsterCount > ushort.MaxValue)
            {
                throw new InvalidDataException($"There are {monsterCount} Monsters, and at most {ushort.MaxValue} fit.");
            }

            List<int>[] familyMembers = new List<int>[byte.MaxValue + 1];
            for (int family = 0; family < familyMembers.Length; family++)
            {
                familyMembers[family] = [];
            }
            foreach (Monster monster in monsters)
            {
                familyMembers[(int)monster.Family].Add(monster.ID);
            }

            // Flatten. A two parent Synthesis is packed into one number, so that sorting the numbers groups the duplicates and puts the Syntheses in their final order:
            // result, first ingredient, second ingredient, how special (0 = both, 1 = first, 2 = second, 3 = neither), plus total.
            List<long> pairs = new(1 << 18);
            List<(int Result, int Ingredient1, int Ingredient2, int Ingredient3, int Ingredient4, int MinPlusTotal)> quads = [];

            void AddPair(int result, int ingredient1, int ingredient2, bool special1, bool special2, int minPlusTotal)
            {
                if (ingredient1 == result || ingredient2 == result)
                {
                    return;
                }
                // The same order as the Parents record.
                if (ingredient1 > ingredient2 || (ingredient1 == ingredient2 && !special1 && special2))
                {
                    (ingredient1, ingredient2) = (ingredient2, ingredient1);
                    (special1, special2) = (special2, special1);
                }
                long special = special1 ? (special2 ? 0 : 1) : (special2 ? 2 : 3);
                pairs.Add(((long)result << 42) | ((long)ingredient1 << 26) | ((long)ingredient2 << 10) | (special << 8) | (long)minPlusTotal);
            }

            foreach (Recipe recipe in gameData.Recipes)
            {
                int result = recipe.Result.ID;
                int minPlusTotal = Math.Min(recipe.MinPlusTotal, byte.MaxValue);
                if (recipe.Ingredients.Count == 4)
                {
                    int[] grandparents = recipe.Ingredients.Select(ingredient => ((MonsterIngredient)ingredient).Monster.ID).Order().ToArray();
                    if (!grandparents.Contains(result))
                    {
                        quads.Add((result, grandparents[0], grandparents[1], grandparents[2], grandparents[3], minPlusTotal));
                    }
                    continue;
                }

                RecipeIngredient first = recipe.Ingredients[0];
                RecipeIngredient second = recipe.Ingredients[1];
                if (first is FamilyIngredient && second is MonsterIngredient)
                {
                    (first, second) = (second, first);
                }
                if (first is MonsterIngredient named1 && second is MonsterIngredient named2)
                {
                    AddPair(result, named1.Monster.ID, named2.Monster.ID, true, true, minPlusTotal);
                }
                else if (first is MonsterIngredient named && second is FamilyIngredient family)
                {
                    RankType maxRank = MinRank(named.Monster.Rank, family.Rank);
                    foreach (int member in familyMembers[(int)family.Family])
                    {
                        if (monsters[member].Rank <= maxRank)
                        {
                            AddPair(result, named.Monster.ID, member, true, false, minPlusTotal);
                        }
                    }
                }
                else if (first is FamilyIngredient family1 && second is FamilyIngredient family2)
                {
                    RankType rank = MinRank(family1.Rank, family2.Rank);
                    foreach (int member1 in familyMembers[(int)family1.Family])
                    {
                        RankType rank1 = monsters[member1].Rank;
                        if (rank1 > rank)
                        {
                            continue;
                        }
                        foreach (int member2 in familyMembers[(int)family2.Family])
                        {
                            RankType rank2 = monsters[member2].Rank;
                            if ((rank1 == rank && rank2 <= rank) || (rank2 == rank && rank1 <= rank))
                            {
                                AddPair(result, member1, member2, false, false, minPlusTotal);
                            }
                        }
                    }
                }
            }

            // Merge the duplicates. The candidates are the Syntheses that are left, in their final order; some of them are dropped further down.
            pairs.Sort();
            quads.Sort();
            List<Candidate> candidates = new(pairs.Count + quads.Count);
            int nextQuad = 0;

            // Adds the grandparent Syntheses of the results up to a Monster ID.
            void AddQuadsUpTo(int lastResult)
            {
                for (; nextQuad < quads.Count && quads[nextQuad].Result <= lastResult; nextQuad++)
                {
                    (int result, int ingredient1, int ingredient2, int ingredient3, int ingredient4, int minPlusTotal) = quads[nextQuad];
                    // Sorted, so of the copies of one Synthesis the one with the lowest plus total comes first, and that is the one to keep.
                    bool isRepeat = nextQuad > 0 && (quads[nextQuad - 1].Result, quads[nextQuad - 1].Ingredient1, quads[nextQuad - 1].Ingredient2, quads[nextQuad - 1].Ingredient3, quads[nextQuad - 1].Ingredient4) == (result, ingredient1, ingredient2, ingredient3, ingredient4);
                    if (!isRepeat)
                    {
                        candidates.Add(new Candidate(result, ingredient1, ingredient2, ingredient3, ingredient4, 0b1111, minPlusTotal));
                    }
                }
            }

            for (int start = 0; start < pairs.Count;)
            {
                // One group is one result out of one pair of ingredients.
                long group = pairs[start] >> 10;
                int end = start;
                int minPlusTotal = int.MaxValue;
                bool firstIsSpecial = false;
                bool secondIsSpecial = false;
                for (; end < pairs.Count && pairs[end] >> 10 == group; end++)
                {
                    // A pair that some recipe accepts without a plus total can be synthesized without one.
                    minPlusTotal = Math.Min(minPlusTotal, (int)(pairs[end] & 0xFF));
                    firstIsSpecial |= ((pairs[end] >> 8) & 3) == 1;
                    secondIsSpecial |= ((pairs[end] >> 8) & 3) == 2;
                }
                int result = (int)(group >> 32);
                int ingredient1 = (int)((group >> 16) & 0xFFFF);
                int ingredient2 = (int)(group & 0xFFFF);
                // The grandparent Syntheses of a result come after its two parent ones.
                AddQuadsUpTo(result - 1);

                // The most special version of the pair comes first in its group.
                // Both special replaces all others, and one special replaces neither special.
                long mostSpecial = (pairs[start] >> 8) & 3;
                if (mostSpecial == 0)
                {
                    candidates.Add(new Candidate(result, ingredient1, ingredient2, -1, -1, 0b11, minPlusTotal));
                }
                else if (mostSpecial == 3)
                {
                    candidates.Add(new Candidate(result, ingredient1, ingredient2, -1, -1, 0b00, minPlusTotal));
                }
                else
                {
                    if (firstIsSpecial)
                    {
                        candidates.Add(new Candidate(result, ingredient1, ingredient2, -1, -1, 0b01, minPlusTotal));
                    }
                    if (secondIsSpecial)
                    {
                        candidates.Add(new Candidate(result, ingredient1, ingredient2, -1, -1, 0b10, minPlusTotal));
                    }
                }
                start = end;
            }
            AddQuadsUpTo(int.MaxValue);

            // Classify the Monsters.
            bool[] isResult = new bool[monsterCount];
            foreach (Candidate candidate in candidates)
            {
                isResult[candidate.Result] = true;
            }
            int[] scoutLevels = new int[monsterCount];
            int[] eggLevels = new int[monsterCount];
            bool[] isSpeciallyObtained = new bool[monsterCount];
            for (int monsterId = 0; monsterId < monsterCount; monsterId++)
            {
                ScoutSpot[] spots = gameData.MonsterIdToScoutSpots[monsterId];
                scoutLevels[monsterId] = spots.Length > 0 ? spots.Min(spot => spot.Location.ProgressLevel) : NeverUnlocked;
                bool isSpecial = spots.Length == 0 && !isResult[monsterId];
                // Only a Monster that can be had in no other way is acquired from an egg.
                eggLevels[monsterId] = isSpecial && gameData.MonsterIdToEggSource[monsterId]?.UnlockLocation is Location unlockLocation ? unlockLocation.ProgressLevel : NeverUnlocked;
                isSpeciallyObtained[monsterId] = isSpecial && eggLevels[monsterId] == NeverUnlocked;
            }

            // Drop the Syntheses that a player would rather not use, per result, and lay out the rest.
            List<ushort> synthResults = new(candidates.Count);
            List<int> synthIngredientStarts = new(candidates.Count + 1) { 0 };
            List<ushort> synthIngredients = new(candidates.Count * 2);
            List<byte> synthSpecialFlags = new(candidates.Count);
            Dictionary<int, int> synthMinPlusTotals = [];
            int[] reasons = new int[candidates.Count];
            for (int start = 0; start < candidates.Count;)
            {
                int end = start;
                for (; end < candidates.Count && candidates[end].Result == candidates[start].Result; end++)
                {
                    Candidate candidate = candidates[end];
                    int reason = candidate.MinPlusTotal > 0 ? NeedsPlus : 0;
                    foreach (int ingredient in (ReadOnlySpan<int>)[candidate.Ingredient1, candidate.Ingredient2, candidate.Ingredient3, candidate.Ingredient4])
                    {
                        if (ingredient >= 0)
                        {
                            reason |= isSpeciallyObtained[ingredient] ? NeedsSpeciallyObtained : 0;
                            reason |= eggLevels[ingredient] != NeverUnlocked ? NeedsEggOnly : 0;
                        }
                    }
                    reasons[end] = reason;
                }

                // A reason only counts if some Synthesis of this result is free of it and of the reasons before it.
                int dropped = 0;
                foreach (int reason in (ReadOnlySpan<int>)[NeedsPlus, NeedsSpeciallyObtained, NeedsEggOnly])
                {
                    bool anyLeft = false;
                    for (int i = start; i < end && !anyLeft; i++)
                    {
                        anyLeft = (reasons[i] & (dropped | reason)) == 0;
                    }
                    if (anyLeft)
                    {
                        dropped |= reason;
                    }
                }

                for (int i = start; i < end; i++)
                {
                    if ((reasons[i] & dropped) != 0)
                    {
                        continue;
                    }
                    Candidate candidate = candidates[i];
                    if (candidate.MinPlusTotal > 0)
                    {
                        synthMinPlusTotals[synthResults.Count] = candidate.MinPlusTotal;
                    }
                    synthResults.Add((ushort)candidate.Result);
                    synthSpecialFlags.Add(candidate.SpecialFlags);
                    synthIngredients.Add((ushort)candidate.Ingredient1);
                    synthIngredients.Add((ushort)candidate.Ingredient2);
                    if (candidate.Ingredient3 >= 0)
                    {
                        synthIngredients.Add((ushort)candidate.Ingredient3);
                        synthIngredients.Add((ushort)candidate.Ingredient4);
                    }
                    synthIngredientStarts.Add(synthIngredients.Count);
                }
                start = end;
            }

            int synthCount = synthResults.Count;
            ushort[] results = synthResults.ToArray();
            int[] ingredientStarts = synthIngredientStarts.ToArray();
            ushort[] ingredients = synthIngredients.ToArray();

            // The lists of the Syntheses that make and that use each Monster.
            int[] usedInStarts = new int[monsterCount + 1];
            int[] producedByStarts = new int[monsterCount + 1];
            for (int synthId = 0; synthId < synthCount; synthId++)
            {
                producedByStarts[results[synthId] + 1]++;
                int start = ingredientStarts[synthId];
                int end = ingredientStarts[synthId + 1];
                for (int i = start; i < end; i++)
                {
                    // Ingredients are sorted, so a repeat follows the first one directly.
                    if (i == start || ingredients[i] != ingredients[i - 1])
                    {
                        usedInStarts[ingredients[i] + 1]++;
                    }
                }
            }
            for (int monsterId = 0; monsterId < monsterCount; monsterId++)
            {
                usedInStarts[monsterId + 1] += usedInStarts[monsterId];
                producedByStarts[monsterId + 1] += producedByStarts[monsterId];
            }

            int[] usedIn = new int[usedInStarts[monsterCount]];
            int[] producedBy = new int[synthCount];
            int[] usedInNext = usedInStarts.AsSpan(0, monsterCount).ToArray();
            int[] producedByNext = producedByStarts.AsSpan(0, monsterCount).ToArray();
            for (int synthId = 0; synthId < synthCount; synthId++)
            {
                producedBy[producedByNext[results[synthId]]++] = synthId;
                int start = ingredientStarts[synthId];
                int end = ingredientStarts[synthId + 1];
                for (int i = start; i < end; i++)
                {
                    if (i == start || ingredients[i] != ingredients[i - 1])
                    {
                        usedIn[usedInNext[ingredients[i]]++] = synthId;
                    }
                }
            }

            // How each Monster can be acquired at each progress level. Scouting is preferred over eggs, and eggs over special means.
            byte[][] acquireKinds = new byte[levelCount][];
            for (int level = 0; level < levelCount; level++)
            {
                byte[] kinds = new byte[monsterCount];
                for (int monsterId = 0; monsterId < monsterCount; monsterId++)
                {
                    if (scoutLevels[monsterId] <= level)
                    {
                        kinds[monsterId] = ToAcquireKind(AcquireType.Scout);
                    }
                    else if (eggLevels[monsterId] <= level)
                    {
                        kinds[monsterId] = ToAcquireKind(AcquireType.Egg);
                    }
                    else if (isSpeciallyObtained[monsterId])
                    {
                        kinds[monsterId] = ToAcquireKind(AcquireType.Special);
                    }
                }
                acquireKinds[level] = kinds;
            }

            return new SolverIndex(monsterCount, results, ingredientStarts, ingredients, synthSpecialFlags.ToArray(), synthMinPlusTotals, usedInStarts, usedIn, producedByStarts, producedBy, acquireKinds);
        }

        /// <summary>
        /// For every Monster, finds the fewest actions needed to get it starting from an empty inventory, and the Synthesis that plan ends with.
        /// Because nothing is owned, every ingredient has to be made separately, so a Monster's cost is 1 if it can be acquired,
        /// and otherwise 1 + the costs of the ingredients of its cheapest Synthesis. Costs are finalized cheapest first (Knuth's generalization of Dijkstra's algorithm).
        /// </summary>
        internal static (int[] Costs, int[] Synths) ComputeScratchCosts(this SolverIndex index, byte[] acquireKinds)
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
