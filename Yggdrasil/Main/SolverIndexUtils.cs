using System;
using System.Collections.Generic;
using System.IO;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Yggdrasil.Main
{
    /// <summary>
    /// A compact, array based copy of the synthesis graph, plus per progress level tables, for the Solver.
    /// Everything is indexed by Monster ID, Synthesis ID or progress level, so the Solver never has to chase object references.
    ///
    /// What an index holds is of three kinds:
    /// - What the rules of the game decide: its Syntheses, how each Monster can be acquired at each progress level, how hard each Monster is, and what each Monster costs from scratch.
    ///   None of that is worked out here. It is handed to the constructor: for the real games as constants that Yggdrasil.Baker wrote when the program was built (Yggdrasil.Games),
    ///   and for a made up game by the Baker's rules themselves (SolverIndexBuilder).
    /// - The same Syntheses in the other arrangements that the Solver reads (where each one's ingredients start, the Syntheses that use a Monster, the ones that make it).
    ///   Those are a few passes over the Syntheses when the index is made, a millisecond or two. As constants they would be twice the size of everything else together,
    ///   and six times as much to download: they do not compress like what they are made from.
    /// - The partner limits of a progress level, which follow from its from-scratch costs, when the level is first asked about (GetPartnerLimits).
    /// </summary>
    public sealed class SolverIndex
    {
        private readonly Lazy<ushort[]>[] partnerLimits;

        /// <summary>
        /// An index out of the Syntheses of a game and its acquisition table, with what takes the rules of the game to work out left to two functions,
        /// which are asked when their answer is needed: the hardness of every Monster at once, and the from-scratch costs one progress level at a time.
        /// </summary>
        /// <param name="monsterCount"></param>
        /// <param name="synthResults">See SynthResults. The Syntheses are in the order of their results.</param>
        /// <param name="synthIngredients">See SynthIngredients.</param>
        /// <param name="synthSpecialFlags">See SynthSpecialFlags. This is also what says how many ingredients each Synthesis has.</param>
        /// <param name="synthMinPlusTotals">See SynthMinPlusTotals.</param>
        /// <param name="acquireKinds">See AcquireKinds.</param>
        /// <param name="isHardToScout">See IsHardToScout.</param>
        /// <param name="getHardness">Given this index, the hardness of every Monster (see Hardness).</param>
        /// <param name="getScratchCosts">Given this index and a progress level, the from-scratch cost of every Monster and the Synthesis that it comes from (see ScratchCosts and ScratchSynths).</param>
        internal SolverIndex(
            int monsterCount,
            ushort[] synthResults,
            ushort[] synthIngredients,
            byte[] synthSpecialFlags,
            Dictionary<int, int> synthMinPlusTotals,
            byte[][] acquireKinds,
            bool[] isHardToScout,
            Func<SolverIndex, int[]> getHardness,
            Func<SolverIndex, int, (int[] Costs, int[] Synths)> getScratchCosts)
        {
            int synthCount = synthResults.Length;
            if (synthSpecialFlags.Length != synthCount)
            {
                throw new InvalidDataException($"There are {synthCount} Syntheses, and flags for {synthSpecialFlags.Length}.");
            }

            MonsterCount = monsterCount;
            SynthResults = synthResults;
            SynthIngredients = synthIngredients;
            SynthSpecialFlags = synthSpecialFlags;
            SynthMinPlusTotals = synthMinPlusTotals;
            AcquireKinds = acquireKinds;
            IsHardToScout = isHardToScout;

            // Where the ingredients of each Synthesis start: a Synthesis of four grandparents has four, and every other one two.
            int[] ingredientStarts = new int[synthCount + 1];
            for (int synthId = 0; synthId < synthCount; synthId++)
            {
                ingredientStarts[synthId + 1] = ingredientStarts[synthId] + (synthSpecialFlags[synthId] == SolverIndexUtils.GrandparentFlags ? 4 : 2);
            }
            if (ingredientStarts[synthCount] != synthIngredients.Length)
            {
                throw new InvalidDataException($"The {synthCount} Syntheses have {ingredientStarts[synthCount]} ingredients by their flags, and there are {synthIngredients.Length}.");
            }
            SynthIngredientStarts = ingredientStarts;

            // The lists of the Syntheses that make and that use each Monster.
            int[] usedInStarts = new int[monsterCount + 1];
            int[] producedByStarts = new int[monsterCount + 1];
            for (int synthId = 0; synthId < synthCount; synthId++)
            {
                producedByStarts[synthResults[synthId] + 1]++;
                int start = ingredientStarts[synthId];
                int end = ingredientStarts[synthId + 1];
                for (int i = start; i < end; i++)
                {
                    // Ingredients are sorted, so a repeat follows the first one directly.
                    if (i == start || synthIngredients[i] != synthIngredients[i - 1])
                    {
                        usedInStarts[synthIngredients[i] + 1]++;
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
                producedBy[producedByNext[synthResults[synthId]]++] = synthId;
                int start = ingredientStarts[synthId];
                int end = ingredientStarts[synthId + 1];
                for (int i = start; i < end; i++)
                {
                    if (i == start || synthIngredients[i] != synthIngredients[i - 1])
                    {
                        usedIn[usedInNext[synthIngredients[i]]++] = synthId;
                    }
                }
            }
            UsedInStarts = usedInStarts;
            UsedIn = usedIn;
            ProducedByStarts = producedByStarts;
            ProducedBy = producedBy;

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

            Hardness = getHardness(this);
            if (Hardness.Length != monsterCount)
            {
                throw new InvalidDataException($"There are {monsterCount} Monsters, and the hardness of {Hardness.Length}.");
            }

            Lazy<(int[] Costs, int[] Synths)>[] scratchTables = new Lazy<(int[] Costs, int[] Synths)>[acquireKinds.Length];
            for (int level = 0; level < scratchTables.Length; level++)
            {
                int tableLevel = level;
                scratchTables[level] = new Lazy<(int[] Costs, int[] Synths)>(() => getScratchCosts(this, tableLevel));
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

        /// <summary>
        /// An index of which everything that takes the rules of the game is known already. This is the one that the code of Yggdrasil.Games calls.
        /// </summary>
        /// <param name="hardness">See Hardness.</param>
        /// <param name="scratchCosts">See ScratchCosts: one array per progress level.</param>
        /// <param name="scratchSynths">See ScratchSynths: one array per progress level.</param>
        internal SolverIndex(
            int monsterCount,
            ushort[] synthResults,
            ushort[] synthIngredients,
            byte[] synthSpecialFlags,
            Dictionary<int, int> synthMinPlusTotals,
            byte[][] acquireKinds,
            bool[] isHardToScout,
            int[] hardness,
            int[][] scratchCosts,
            int[][] scratchSynths)
            : this(monsterCount, synthResults, synthIngredients, synthSpecialFlags, synthMinPlusTotals, acquireKinds, isHardToScout, _ => hardness, (_, level) => (scratchCosts[level], scratchSynths[level]))
        {
            if (scratchCosts.Length != acquireKinds.Length || scratchSynths.Length != acquireKinds.Length)
            {
                throw new InvalidDataException($"There are {acquireKinds.Length} progress levels, and from-scratch costs for {scratchCosts.Length} and {scratchSynths.Length}.");
            }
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
        /// A Synthesis of four grandparents names all four (SolverIndexUtils.GrandparentFlags), and one of two parents has no more than its two bits:
        /// so the flags also say how many ingredients a Synthesis has, and SynthIngredientStarts is made from them.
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
        /// an egg-only Monster or a specially obtained one. Unobtainable for a Monster that cannot be made at all.
        ///
        /// The Solver does not look at this. It is what the Baker's rules decided by (SolverIndexBuilder), when they left out the Syntheses that take a hard Monster without needing to.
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
        /// that make the same Monster with the same partner. See SolverIndexUtils.ComputePartnerLimits. A level's table is made when it is first asked for.
        ///
        /// This is the one table of the index that is worked out while the program runs. It takes about a millisecond per level, and it is as large as SynthIngredients:
        /// for every level of both games that would be 46 megabytes of constants.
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
        /// A table with one array per progress level. The array of a level is asked for the first time that it is used (see the constructors of SolverIndex).
        /// For the real games it is a constant that is there already. For a made up game it is worked out then, by the Baker's rules: such a game is usually asked about one level only.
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

        /// <summary>
        /// The SynthSpecialFlags of a Synthesis of four grandparents: all four are named by the recipe.
        /// </summary>
        public const byte GrandparentFlags = 0b1111;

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
    }
}
