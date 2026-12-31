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
            byte[][] acquireKinds,
            bool[] isHardToScout)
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
            IsHardToScout = isHardToScout;
            Hardness = this.ComputeHardness();

            // The Syntheses that use a Monster are in the order of their IDs, which is the order of their results: the ones that make the same Monster follow each other.
            List<ushort> groupResults = [];
            List<int> groupEnds = [];
            UsedInGroupStarts = new int[monsterCount + 1];
            for (int monster = 0; monster < monsterCount; monster++)
            {
                UsedInGroupStarts[monster] = groupResults.Count;
                for (int i = usedInStarts[monster]; i < usedInStarts[monster + 1]; i++)
                {
                    ushort result = synthResults[usedIn[i]];
                    if (i > usedInStarts[monster] && groupResults[^1] == result)
                    {
                        groupEnds[^1] = i + 1;
                    }
                    else
                    {
                        groupResults.Add(result);
                        groupEnds.Add(i + 1);
                    }
                }
            }
            UsedInGroupStarts[monsterCount] = groupResults.Count;
            UsedInGroupResults = groupResults.ToArray();
            UsedInGroupEnds = groupEnds.ToArray();

            Lazy<(int[] Costs, int[] Synths)>[] scratchTables = new Lazy<(int[] Costs, int[] Synths)>[acquireKinds.Length];
            for (int level = 0; level < scratchTables.Length; level++)
            {
                byte[] kinds = acquireKinds[level];
                scratchTables[level] = new Lazy<(int[] Costs, int[] Synths)>(() => this.ComputeScratchCosts(kinds));
            }
            ScratchCosts = new LevelTable(scratchTables, synths: false);
            ScratchSynths = new LevelTable(scratchTables, synths: true);

            partnerLimits = new Lazy<ushort[]>[acquireKinds.Length];
            for (int level = 0; level < partnerLimits.Length; level++)
            {
                int tableLevel = level;
                partnerLimits[level] = new Lazy<ushort[]>(() => this.ComputePartnerLimits(ScratchCosts[tableLevel]));
            }
        }

        private readonly Lazy<ushort[]>[] partnerLimits;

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
        /// The Solver cannot count what that takes, so such a Synthesis is only kept if its result has no Synthesis without one.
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
        /// The Syntheses that consume a Monster m, in groups that make the same Monster: the groups of m are UsedInGroupStarts[m] .. UsedInGroupStarts[m + 1].
        /// A search that goes from ingredients to results can skip a whole group whose result it has no use for, which is most of them.
        /// </summary>
        public int[] UsedInGroupStarts { get; }

        /// <summary>
        /// Given a group, the Monster that its Syntheses make.
        /// </summary>
        public ushort[] UsedInGroupResults { get; }

        /// <summary>
        /// Given a group, where it ends in UsedIn. It starts where the group before it ends, and the first group of a Monster m at UsedInStarts[m].
        /// </summary>
        public int[] UsedInGroupEnds { get; }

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
        /// Given a Monster ID, whether scouting that Monster is a hard acquisition: see GameData.MonsterIdToIsHardToScout.
        /// </summary>
        public bool[] IsHardToScout { get; }

        /// <summary>
        /// Given a Monster ID, the Monster's hardness: the fewest hard acquisitions that it takes to make the Monster out of nothing, with every location unlocked.
        /// It is 0 for a Monster that can be made without any, and a Monster with a hardness above 0 is a "hard Monster": there is no way to make it that does not go through a metal slime,
        /// an egg-only Monster or a specially obtained one. Unobtainable for a Monster that cannot be made at all. See SolverIndexUtils.ComputeHardness.
        ///
        /// The Solver does not look at this. It is what CreateSolverIndex decided by, when it left out the Syntheses that take a hard Monster without needing to.
        /// </summary>
        public int[] Hardness { get; }

        /// <summary>
        /// [progress level][Monster ID]: the fewest actions needed to get the Monster starting from an empty inventory, or Unobtainable.
        /// </summary>
        public LevelTable ScratchCosts { get; }

        /// <summary>
        /// [progress level][Monster ID]: the Synthesis that the cheapest from-scratch plan ends with, or NoSynthesis if the Monster is acquired directly (or is unobtainable).
        /// </summary>
        public LevelTable ScratchSynths { get; }

        /// <summary>
        /// [progress level]: for every ingredient of every 2 ingredient Synthesis (in the positions of SynthIngredients), what the Solver needs to know about the other Syntheses
        /// that make the same Monster with the same partner. See SolverIndexUtils.ComputePartnerLimits. Like the from-scratch costs, a level's table is made when it is first asked for.
        /// </summary>
        internal ushort[] GetPartnerLimits(int level) => partnerLimits[level].Value;

        /// <summary>
        /// True if the Monster can be acquired at the progress level, and doing so is a hard acquisition: scouting a Monster that is hard to scout, hatching an egg, or obtaining it by special means.
        /// </summary>
        public bool IsHardAcquisition(int level, int monster)
        {
            byte kind = AcquireKinds[level][monster];
            return kind != SolverIndexUtils.NotAcquirable && (kind != SolverIndexUtils.ScoutKind || IsHardToScout[monster]);
        }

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
        internal const byte ScoutKind = (byte)AcquireType.Scout + 1;

        // For a Monster that no location or egg ever unlocks.
        private const int NeverUnlocked = int.MaxValue;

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
        /// True if acquiring the Monster in this way is a hard acquisition: any egg, anything obtained by special means, and scouting a Monster that is hard to scout.
        /// This does not need the SolverIndex.
        /// </summary>
        public static bool IsHardAcquisition(this GameData gameData, Monster monster, AcquireType acquireType)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(monster);
            return acquireType != AcquireType.Scout || gameData.MonsterIdToIsHardToScout[monster.ID];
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
        /// 4. Per result, the Syntheses that need a plus total are dropped, unless that would leave the result with no Synthesis at all.
        /// 5. Per result, the Syntheses that take more of the hard Monsters than the result needs are dropped: only those stay whose ingredients are the least hard, added up.
        /// 6. Syntheses are ordered by result, two parent ones before grandparent ones, and then by ingredients. The position is the Synthesis ID.
        ///
        /// Step 5 is all there is to keeping hard Monsters out of plans. The Solver knows nothing about them: it returns the shortest plan that the Syntheses of this index allow.
        /// A hard Monster is one that cannot be made out of nothing without a hard acquisition (scouting a metal slime, hatching an egg-only Monster, obtaining a Monster by special means),
        /// and its hardness is how many of those it takes at the least (SolverIndex.Hardness). How hard a Synthesis is, is the hardness of its ingredients added up. So:
        /// - If a Monster has a Synthesis without hard ingredients, every Synthesis of it that has one is dropped. No plan gets a metal slime to make it, and no plan uses up one that the player owns,
        ///   not even where the recipe asks for it by name (a King Bubble Slime out of a Liquid Metal Slime).
        /// - If every Synthesis of a Monster has a hard ingredient, then synthesizing it takes a hard Monster, and the least hard Syntheses stay. One with a hard Monster too many
        ///   (a hard Monster where the recipe would take any Monster of a family) goes.
        /// - No Monster loses its last Synthesis, and none gets harder: a way of making it with the fewest hard acquisitions is always left whole.
        ///
        /// What that comes to for the plans is a property of the games' data, which the tests pin down (TestHardSynthesesAreNotNeeded): for every Monster at every progress level, in both games,
        /// the shortest plan that is left with an empty inventory has the fewest hard acquisitions that any plan has in the graph before step 5, and is as short as the shortest of those.
        /// The rule alone does not promise that. Hardness is worked out with every location unlocked, so a Synthesis that is dropped could have been the only way to make its result earlier on,
        /// and where every Synthesis of a result is hard, the shortest plan could be one with more hard acquisitions than another. Neither happens in the data.
        /// What the rule cannot do is weigh a hard Monster that the player owns against one that the plan would have to get: with an inventory, the plan is the shortest one in what is left, no more.
        /// </summary>
        public static SolverIndex CreateSolverIndex(GameData gameData) => CreateSolverIndex(gameData, dropHardSyntheses: true);

        /// <summary>
        /// CreateSolverIndex, with a choice of whether step 5 is done. Without it the index has the Syntheses that step 5 decides about, which is what the tests check that step against.
        /// </summary>
        internal static SolverIndex CreateSolverIndex(GameData gameData, bool dropHardSyntheses)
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

            // Drop the Syntheses that need a plus total, per result.
            List<Candidate> withoutPlus = new(candidates.Count);
            for (int start = 0; start < candidates.Count;)
            {
                int end = start;
                bool anyWithoutPlus = false;
                for (; end < candidates.Count && candidates[end].Result == candidates[start].Result; end++)
                {
                    anyWithoutPlus |= candidates[end].MinPlusTotal == 0;
                }
                for (int i = start; i < end; i++)
                {
                    if (!anyWithoutPlus || candidates[i].MinPlusTotal == 0)
                    {
                        withoutPlus.Add(candidates[i]);
                    }
                }
                start = end;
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

            // The index of everything that is left so far. It is what says how hard each Monster is.
            SolverIndex all = LayOut(monsterCount, withoutPlus, acquireKinds, gameData.MonsterIdToIsHardToScout);
            if (!dropHardSyntheses)
            {
                return all;
            }

            // Drop the Syntheses that take more of the hard Monsters than their result needs, per result.
            int[] hardness = all.Hardness;
            List<Candidate> kept = new(withoutPlus.Count);
            for (int start = 0; start < withoutPlus.Count;)
            {
                int end = start;
                long least = long.MaxValue;
                for (; end < withoutPlus.Count && withoutPlus[end].Result == withoutPlus[start].Result; end++)
                {
                    least = Math.Min(least, GetIngredientHardness(withoutPlus[end], hardness));
                }
                for (int i = start; i < end; i++)
                {
                    if (GetIngredientHardness(withoutPlus[i], hardness) == least)
                    {
                        kept.Add(withoutPlus[i]);
                    }
                }
                start = end;
            }

            // The Monsters are as hard in what is kept as they were: the Synthesis that a Monster's hardness came from is one of its least hard ones.
            return kept.Count == withoutPlus.Count ? all : LayOut(monsterCount, kept, acquireKinds, gameData.MonsterIdToIsHardToScout);
        }

        /// <summary>
        /// How hard a Synthesis is: the hardness of its ingredients, added up. That is the fewest hard acquisitions that it takes to make its result this way out of nothing.
        /// long.MaxValue if one of the ingredients cannot be made at all, which is harder than anything.
        /// </summary>
        private static long GetIngredientHardness(Candidate candidate, int[] hardness)
        {
            long sum = 0;
            foreach (int ingredient in (ReadOnlySpan<int>)[candidate.Ingredient1, candidate.Ingredient2, candidate.Ingredient3, candidate.Ingredient4])
            {
                if (ingredient >= 0)
                {
                    if (hardness[ingredient] == Unobtainable)
                    {
                        return long.MaxValue;
                    }
                    sum += hardness[ingredient];
                }
            }
            return sum;
        }

        /// <summary>
        /// Lays a list of Syntheses out in the arrays of a SolverIndex. The list is in its final order, and the position of a Synthesis in it is its Synthesis ID.
        /// </summary>
        private static SolverIndex LayOut(int monsterCount, List<Candidate> candidates, byte[][] acquireKinds, bool[] isHardToScout)
        {
            int synthCount = candidates.Count;
            ushort[] results = new ushort[synthCount];
            int[] ingredientStarts = new int[synthCount + 1];
            List<ushort> synthIngredients = new(synthCount * 2);
            byte[] specialFlags = new byte[synthCount];
            Dictionary<int, int> synthMinPlusTotals = [];
            for (int synthId = 0; synthId < synthCount; synthId++)
            {
                Candidate candidate = candidates[synthId];
                if (candidate.MinPlusTotal > 0)
                {
                    synthMinPlusTotals[synthId] = candidate.MinPlusTotal;
                }
                results[synthId] = (ushort)candidate.Result;
                specialFlags[synthId] = candidate.SpecialFlags;
                synthIngredients.Add((ushort)candidate.Ingredient1);
                synthIngredients.Add((ushort)candidate.Ingredient2);
                if (candidate.Ingredient3 >= 0)
                {
                    synthIngredients.Add((ushort)candidate.Ingredient3);
                    synthIngredients.Add((ushort)candidate.Ingredient4);
                }
                ingredientStarts[synthId + 1] = synthIngredients.Count;
            }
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

            return new SolverIndex(monsterCount, results, ingredientStarts, ingredients, specialFlags, synthMinPlusTotals, usedInStarts, usedIn, producedByStarts, producedBy, acquireKinds, isHardToScout);
        }

        /// <summary>
        /// For every Monster, finds its hardness: the fewest hard acquisitions that it takes to make the Monster out of nothing, with every location unlocked.
        /// A Monster that can be acquired takes 0 or 1 (see SolverIndex.IsHardAcquisition), and a Synthesis takes what its ingredients take, added up.
        /// Monsters are finalized lowest first, like the costs in ComputeScratchCosts.
        /// A Monster that cannot be made at all, which the real games do not have, is Unobtainable.
        /// </summary>
        internal static int[] ComputeHardness(this SolverIndex index)
        {
            int monsterCount = index.MonsterCount;
            int lastLevel = index.AcquireKinds.Length - 1;
            int[] hardness = new int[monsterCount];
            bool[] finalized = new bool[monsterCount];
            for (int monsterId = 0; monsterId < monsterCount; monsterId++)
            {
                hardness[monsterId] = lastLevel < 0 || index.AcquireKinds[lastLevel][monsterId] == NotAcquirable ? Unobtainable
                    : index.IsHardAcquisition(lastLevel, monsterId) ? 1 : 0;
            }

            while (true)
            {
                int lowest = -1;
                for (int monsterId = 0; monsterId < monsterCount; monsterId++)
                {
                    if (!finalized[monsterId] && hardness[monsterId] != Unobtainable && (lowest < 0 || hardness[monsterId] < hardness[lowest]))
                    {
                        lowest = monsterId;
                    }
                }
                if (lowest < 0)
                {
                    break;
                }
                finalized[lowest] = true;

                for (int i = index.UsedInStarts[lowest]; i < index.UsedInStarts[lowest + 1]; i++)
                {
                    int synthId = index.UsedIn[i];
                    int result = index.SynthResults[synthId];
                    if (finalized[result])
                    {
                        continue;
                    }
                    long sum = 0;
                    bool ready = true;
                    for (int j = index.SynthIngredientStarts[synthId]; j < index.SynthIngredientStarts[synthId + 1]; j++)
                    {
                        int ingredient = index.SynthIngredients[j];
                        if (!finalized[ingredient])
                        {
                            ready = false;
                            break;
                        }
                        sum += hardness[ingredient];
                    }
                    if (ready && sum < hardness[result])
                    {
                        hardness[result] = (int)sum;
                    }
                }
            }
            return hardness;
        }

        // How a partner limit is packed: the cost in the upper bits, and two flags.
        internal const int PartnerCostShift = 2;
        internal const int PartnerCostCap = (1 << (16 - PartnerCostShift)) - 1;
        internal const int PartnerTied = 1;
        internal const int PartnerFirstTied = 2;

        /// <summary>
        /// For the Solver's reduced graph. Take a 2 ingredient Synthesis of a Monster out of X and Y. If Y can also be combined with a Monster that costs no more to make from scratch
        /// than X costs at the least, then that other Synthesis is always at least as good, and this one can be left out (see ReducedSearch). So what matters about X here is
        /// how it compares to the cheapest partner that Y has among the Syntheses of the same result. That does not depend on the inventory, so it is worked out once per progress level:
        /// - the from-scratch cost of Y's cheapest partner (PartnerCostCap stands for that much or more, or for none that can be made),
        /// - PartnerTied: X is one of the partners that cost exactly that,
        /// - PartnerFirstTied: of those, X is the one with the lowest ID.
        /// The result has this for X in the position of X in SynthIngredients, and for Y in the position of Y. The positions of grandparent Syntheses are not used.
        /// </summary>
        internal static ushort[] ComputePartnerLimits(this SolverIndex index, int[] scratchCosts)
        {
            ushort[] limits = new ushort[index.SynthIngredients.Length];
            int monsterCount = index.MonsterCount;
            // Per Monster, as the partner-taking side of the Syntheses of one result: the lowest from-scratch cost among its partners, and the lowest ID among the partners that cost that.
            int[] lowest = new int[monsterCount];
            int[] first = new int[monsterCount];
            int[] stamps = new int[monsterCount];

            for (int result = 0; result < monsterCount; result++)
            {
                int start = index.ProducedByStarts[result];
                int end = index.ProducedByStarts[result + 1];
                int stamp = result + 1;

                void Note(int monster, int partner)
                {
                    int cost = scratchCosts[partner];
                    if (stamps[monster] != stamp || cost < lowest[monster])
                    {
                        stamps[monster] = stamp;
                        lowest[monster] = cost;
                        first[monster] = partner;
                    }
                    else if (cost == lowest[monster] && partner < first[monster])
                    {
                        first[monster] = partner;
                    }
                }

                ushort Pack(int monster, int partner)
                {
                    int limit = Math.Min(lowest[monster], PartnerCostCap) << PartnerCostShift;
                    if (scratchCosts[partner] == lowest[monster])
                    {
                        limit |= PartnerTied | (first[monster] == partner ? PartnerFirstTied : 0);
                    }
                    return (ushort)limit;
                }

                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = start; i < end; i++)
                    {
                        int synthId = index.ProducedBy[i];
                        int at = index.SynthIngredientStarts[synthId];
                        if (index.SynthIngredientStarts[synthId + 1] - at != 2)
                        {
                            continue;
                        }
                        int x = index.SynthIngredients[at];
                        int y = index.SynthIngredients[at + 1];
                        if (pass == 0)
                        {
                            Note(y, x);
                            Note(x, y);
                        }
                        else
                        {
                            limits[at] = Pack(y, x);
                            limits[at + 1] = Pack(x, y);
                        }
                    }
                }
            }
            return limits;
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
