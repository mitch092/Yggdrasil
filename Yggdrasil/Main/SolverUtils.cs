using System;
using System.Collections.Generic;
using System.Numerics;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverIndexUtils;

namespace Yggdrasil.Main
{
    public static class SolverUtils
    {

        public enum AcquireType
        {
            /// <summary>
            /// This is an action in which a player scouts one Monster. The Monster is added to the player's Inventory.
            /// The more copies of a certain Monster the player has in their inventory, the harder it gets to scout more copies of that Monster.
            /// </summary>
            Scout,

            /// <summary>
            /// This is an action in which a player searches for an egg that contains a Monster.
            /// This should only ever be used for Monsters that are required as Ingredients for Syntheses, but could only be acquired from eggs, and from no other method.
            /// Example Monster: Ethereal Serpent. Cannot be synthesized (no recipe), and cannot be scouted (no location). But is in eggs.
            /// </summary>
            Egg,

            /// <summary>
            /// This is an action in which a player does something special to obtain a monster.
            /// Fuzzy is the only monster that is obtained this way.
            /// This is basically a catch-all for any monster that cannot be obtained from scouting, fusion, or eggs, at any point in the game.
            /// </summary>
            Special
        }

        /// <summary>
        /// An in game action.
        /// </summary>
        public abstract record GameAction;

        /// <summary>
        /// This is an action in which the player acquires a monster through some method.
        /// </summary>
        /// <param name="Monster"></param>
        /// <param name="AcquireType"></param>
        public sealed record AcquireAction(Monster Monster, AcquireType AcquireType) : GameAction;

        /// <summary>
        /// This is an action in which a player synthesizes either 2 or 4 Ingredient Monsters to create a new Result Monster.
        /// The ingredients are consumed from the Inventory and the Result is added to the Inventory.
        /// </summary>
        /// <param name="Synthesis"></param>
        public sealed record SynthAction(Synthesis Synthesis) : GameAction;

        /// <summary>
        /// The result of SolveWithLimit.
        /// </summary>
        /// <param name="Actions">The actions that the player has to do, in order. Empty if the target is already owned, or if no way to get it was found.</param>
        /// <param name="IsShortest">True if Actions is proven to be the shortest possible list (or, when it is empty, that the target is owned or impossible to get). False if the search limit was reached first, in which case Actions is the best list that was found.</param>
        public sealed record Solution(List<GameAction> Actions, bool IsShortest);

        /// <summary>
        /// The search limit that Solve uses. See SolveWithLimit.
        /// </summary>
        public const long DefaultSearchLimit = 8_000_000;

        // The label searches that are tried in turn, while the best plan is not proven to be the shortest. See ReducedSearch.Improve.
        // A search that only keeps a few labels per Monster is fast and finds good plans. A search without that limit is exact.
        private static readonly int[] StageLabelsPerNode = [4, int.MaxValue, 32, int.MaxValue];
        // The part of the search limit that each of those searches may use: 1 / divisor. The last one gets whatever is left.
        private static readonly int[] StageLimitDivisors = [8, 16, 4, 1];

        /// <summary>
        /// Given the GameData record, an inventory, a target monster and the current progress level,
        /// returns the shortest possible list of actions that the player would have to do to create the target monster, in the exact order that the player would have to do them.
        /// The actions are ordered such that SynthActions are done as early as possible. This is because scouting the same Monster gets harder in the game, the more copies of that Monster the player already has in their inventory.
        /// If the targetMonster is already in the inventory, returns an empty list.
        /// If the targetMonster cannot be created at the current progressLevel, also returns an empty list.
        /// An example of this: Metal King Slime cannot be made at the start of the game, as Metal Slimes cannot be scouted at progressLevel 0. However, Metal Slimes can be scouted at later progressLevels.
        ///
        /// This is a pure function: it does not modify its arguments, keeps no state between calls, and the same arguments always produce the same list.
        ///
        /// This is SolveWithLimit with the DefaultSearchLimit. The list is the shortest possible one, unless the search limit is reached.
        /// That only happens for very long plans in which many different owned Monsters are each wanted more often than the player owns them. The list is then the best one that was found.
        /// Call SolveWithLimit to find out whether that happened, or to search without a limit.
        /// </summary>
        /// <param name="gameData">A record containing pre-computed data structures designed to make this Solve method fast.</param>
        /// <param name="inventory">Contains the monsters the player currently has. I.e. 2 King Slimes, 1 Slime, 3 Platypunks</param>
        /// <param name="targetMonster">Contains the monster the player wants to add to their inventory. I.e., Zoma</param>
        /// <param name="progressLevel">Contains an int between 0 and 34 inclusive, that represents the current progress level in the game.</param>
        /// <returns></returns>
        public static List<GameAction> Solve(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel)
        {
            return SolveWithLimit(gameData, inventory, targetMonster, progressLevel, DefaultSearchLimit).Actions;
        }

        /// <summary>
        /// Does what Solve does, with a search limit of the caller's choice, and also returns whether the list of actions is proven to be the shortest possible one.
        /// With a searchLimit of long.MaxValue the result is always the shortest possible list, however long that takes to prove.
        ///
        /// Finding the shortest list is easy for most inputs and takes well under a millisecond. It gets hard when many different owned Monsters are each wanted more often than the player owns them,
        /// because then every way of dividing them over the plan has to be considered. The search limit bounds the time and memory spent on that.
        /// It counts steps of the search rather than time, so the same arguments always produce the same result. This is a pure function, like Solve.
        ///
        /// How it works:
        /// A plan is a tree. The target is the root, every Monster in the tree is either taken from the inventory (free), acquired (1 action), or synthesized (1 action plus its ingredients).
        /// 1. With an empty inventory every ingredient has to be made separately, so each Monster has one cheapest cost. Those are precomputed per progress level (SolverIndex.ScratchCosts).
        /// 2. Pretending that every owned Monster is available in unlimited supply gives a lower bound on the real cost. If that bound equals the from-scratch cost, the inventory cannot help and the from-scratch plan is returned.
        /// 3. Otherwise only the part of the synthesis graph where the inventory can matter is kept (ReducedSearch).
        ///    The lower bound is tightened by putting a price on the owned Monsters that are in short supply (ReducedSearch.TunePrices), and a greedy search finds a first plan (ReducedSearch.Dive).
        /// 4. While the best plan costs more than the lower bound, label searches (ReducedSearch.Improve) look for a better plan: first a narrow one, which is fast,
        ///    then an exact one, which either finds the shortest plan or proves that the best plan is the shortest. If the exact one runs out of its part of the search limit,
        ///    a wider inexact search tries to find a better plan first, and the exact search gets the rest of the limit.
        /// </summary>
        /// <param name="gameData">A record containing pre-computed data structures designed to make this method fast.</param>
        /// <param name="inventory">Contains the monsters the player currently has. I.e. 2 King Slimes, 1 Slime, 3 Platypunks</param>
        /// <param name="targetMonster">Contains the monster the player wants to add to their inventory. I.e., Zoma</param>
        /// <param name="progressLevel">Contains an int between 0 and 34 inclusive, that represents the current progress level in the game.</param>
        /// <param name="searchLimit">The number of search steps after which the search gives up on proving that its best plan is the shortest. Not negative.</param>
        /// <returns></returns>
        public static Solution SolveWithLimit(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel, long searchLimit)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(inventory);
            ArgumentNullException.ThrowIfNull(targetMonster);
            ArgumentOutOfRangeException.ThrowIfNegative(searchLimit);

            SolverIndex index = gameData.SolverIndex;
            int monsterCount = index.MonsterCount;
            int level = Math.Clamp(progressLevel, 0, index.AcquireKinds.Length - 1);
            int target = targetMonster.ID;
            if (target < 0 || target >= monsterCount)
            {
                return new Solution([], true);
            }

            int[] owned = new int[monsterCount];
            foreach ((Monster monster, int count) in inventory)
            {
                if (count > 0 && monster.ID >= 0 && monster.ID < monsterCount)
                {
                    owned[monster.ID] = (int)Math.Min((long)owned[monster.ID] + count, int.MaxValue);
                }
            }
            if (owned[target] > 0)
            {
                return new Solution([], true);
            }

            int[] scratchCosts = index.ScratchCosts[level];
            int[] relaxedCosts = index.ComputeRelaxedCosts(scratchCosts, owned);
            if (relaxedCosts[target] == Unobtainable)
            {
                return new Solution([], true);
            }

            // The from-scratch plan is the plan to beat. A null plan means "use the from-scratch plan".
            int bestCost = scratchCosts[target];
            PlanTree? bestPlan = null;
            int lowerBound = relaxedCosts[target];

            if (lowerBound < bestCost)
            {
                // A first plan, found greedily. If it costs exactly the lower bound, it is the shortest.
                int builtFor = bestCost;
                ReducedSearch search = new(gameData, level, owned, relaxedCosts, target, bestCost);
                lowerBound = Math.Max(lowerBound, search.TunePrices(bestCost));
                if (lowerBound < bestCost)
                {
                    search.Dive(bestCost);
                    if (search.BestPlan != null)
                    {
                        bestCost = search.BestCost;
                        bestPlan = search.BestPlan;
                    }
                }

                long limitLeft = searchLimit;
                for (int stage = 0; ; stage++)
                {
                    if (builtFor != bestCost)
                    {
                        // A better plan to beat makes the reduced graph smaller, and the lower bound better.
                        builtFor = bestCost;
                        search = new ReducedSearch(gameData, level, owned, relaxedCosts, target, bestCost);
                        lowerBound = Math.Max(lowerBound, search.TunePrices(bestCost));
                    }
                    if (lowerBound >= bestCost || stage == StageLabelsPerNode.Length)
                    {
                        break;
                    }

                    long stageLimit = stage == StageLabelsPerNode.Length - 1 ? limitLeft : Math.Min(limitLeft, searchLimit / StageLimitDivisors[stage]);
                    if (search.Improve(bestCost, StageLabelsPerNode[stage], stageLimit))
                    {
                        bestCost = search.BestCost;
                        bestPlan = search.BestPlan;
                    }
                    limitLeft -= Math.Min(limitLeft, search.Work);
                    if (search.Complete)
                    {
                        // The search left nothing out. So its plan is the shortest, or it found none because there is none shorter than the best plan.
                        lowerBound = bestCost;
                        break;
                    }
                }
            }

            bool isShortest = lowerBound >= bestCost;
            if (bestPlan == null)
            {
                if (bestCost == Unobtainable)
                {
                    return new Solution([], isShortest);
                }
                bestPlan = new PlanTree(gameData, level);
                bestPlan.ExpandFromScratch(bestPlan.Add(target, PlanTree.NoParent));
            }
            return new Solution(bestPlan.ToActions(), isShortest);
        }

        /// <summary>
        /// For every Monster, the fewest actions needed to get it if every owned Monster was available in unlimited supply.
        /// This never overestimates the real cost, because the real inventory is a restriction of that.
        /// Starts from the from-scratch costs, and only lowers the costs of the Monsters that the inventory helps with.
        /// </summary>
        private static int[] ComputeRelaxedCosts(this SolverIndex index, int[] scratchCosts, int[] owned)
        {
            int[] costs = (int[])scratchCosts.Clone();
            PriorityQueue<int, int> queue = new();
            for (int monster = 0; monster < costs.Length; monster++)
            {
                if (owned[monster] > 0)
                {
                    costs[monster] = 0;
                    queue.Enqueue(monster, 0);
                }
            }

            while (queue.TryDequeue(out int monster, out int cost))
            {
                if (cost != costs[monster])
                {
                    continue;
                }
                for (int i = index.UsedInStarts[monster]; i < index.UsedInStarts[monster + 1]; i++)
                {
                    int synthId = index.UsedIn[i];
                    int result = index.SynthResults[synthId];
                    if (costs[result] <= cost + 1)
                    {
                        continue;
                    }
                    long sum = 1;
                    for (int j = index.SynthIngredientStarts[synthId]; j < index.SynthIngredientStarts[synthId + 1]; j++)
                    {
                        sum += costs[index.SynthIngredients[j]];
                    }
                    if (sum < costs[result])
                    {
                        costs[result] = (int)sum;
                        queue.Enqueue(result, (int)sum);
                    }
                }
            }
            return costs;
        }

        /// <summary>
        /// A plan: a tree of Monsters with the target at the root. Each Monster is taken from the inventory, acquired, or synthesized from its children.
        /// </summary>
        private sealed class PlanTree(GameData gameData, int level)
        {
            public const int NoParent = -1;
            private const byte Pending = 0;
            private const byte FromInventory = 1;
            private const byte Acquired = 2;
            private const byte Synthesized = 3;

            private readonly SolverIndex index = gameData.SolverIndex;
            private readonly List<int> monsters = [];
            private readonly List<int> parents = [];
            private readonly List<int> synths = [];
            private readonly List<byte> kinds = [];

            public int Add(int monster, int parent)
            {
                monsters.Add(monster);
                parents.Add(parent);
                synths.Add(NoSynthesis);
                kinds.Add(Pending);
                return monsters.Count - 1;
            }

            public void TakeFromInventory(int node) => kinds[node] = FromInventory;

            public void Acquire(int node) => kinds[node] = Acquired;

            public void Synthesize(int node, int synthId)
            {
                kinds[node] = Synthesized;
                synths[node] = synthId;
            }

            /// <summary>
            /// Fills in the cheapest way to get the node's Monster without using the inventory.
            /// </summary>
            public void ExpandFromScratch(int node)
            {
                int synthId = index.ScratchSynths[level][monsters[node]];
                if (synthId == NoSynthesis)
                {
                    Acquire(node);
                    return;
                }
                Synthesize(node, synthId);
                for (int i = index.SynthIngredientStarts[synthId]; i < index.SynthIngredientStarts[synthId + 1]; i++)
                {
                    ExpandFromScratch(Add(index.SynthIngredients[i], node));
                }
            }

            /// <summary>
            /// Orders the plan's actions. A Synthesis can be performed once the Syntheses below it are done and its remaining ingredients are acquired.
            /// The Synthesis that needs the fewest acquisitions always goes next, so every Synthesis happens as early as the plan allows.
            /// </summary>
            public List<GameAction> ToActions()
            {
                int count = monsters.Count;
                List<GameAction> actions = [];
                if (kinds[0] != Synthesized)
                {
                    if (kinds[0] == Acquired)
                    {
                        actions.Add(NewAcquireAction(0));
                    }
                    return actions;
                }

                int[] childStarts = new int[count + 1];
                for (int node = 1; node < count; node++)
                {
                    childStarts[parents[node] + 1]++;
                }
                for (int node = 0; node < count; node++)
                {
                    childStarts[node + 1] += childStarts[node];
                }
                int[] children = new int[count - 1];
                int[] next = childStarts.AsSpan(0, count).ToArray();
                // Missing acquisitions, and Syntheses that have to be done first, per Synthesis.
                int[] missing = new int[count];
                int[] blockers = new int[count];
                List<int> waiting = [];
                for (int node = 0; node < count; node++)
                {
                    if (kinds[node] == Synthesized)
                    {
                        waiting.Add(node);
                    }
                    if (node > 0)
                    {
                        int parent = parents[node];
                        children[next[parent]++] = node;
                        if (kinds[node] == Acquired)
                        {
                            missing[parent]++;
                        }
                        else if (kinds[node] == Synthesized)
                        {
                            blockers[parent]++;
                        }
                    }
                }

                while (waiting.Count > 0)
                {
                    int best = -1;
                    for (int i = 0; i < waiting.Count; i++)
                    {
                        int node = waiting[i];
                        if (blockers[node] == 0 && (best < 0 || missing[node] < missing[waiting[best]]))
                        {
                            best = i;
                        }
                    }
                    int synthNode = waiting[best];
                    waiting.RemoveAt(best);
                    for (int i = childStarts[synthNode]; i < childStarts[synthNode + 1]; i++)
                    {
                        if (kinds[children[i]] == Acquired)
                        {
                            actions.Add(NewAcquireAction(children[i]));
                        }
                    }
                    actions.Add(new SynthAction(gameData.SynthIdToSynth[synths[synthNode]]));
                    if (synthNode > 0)
                    {
                        blockers[parents[synthNode]]--;
                    }
                }
                return actions;
            }

            private AcquireAction NewAcquireAction(int node)
            {
                int monster = monsters[node];
                return new AcquireAction(gameData.MonsterIdToMonster[monster], ToAcquireType(index.AcquireKinds[level][monster]));
            }
        }

        /// <summary>
        /// The search for plans that use the inventory. It works on a reduced copy of the synthesis graph that only holds what the inventory can influence:
        /// - A node is a Monster that is cheaper to get with the inventory than without it ("reducible"). Every other Monster always costs its from-scratch cost, and is folded into the recipes as a fixed cost.
        /// - A recipe is a Synthesis reduced to its reducible ingredients. Syntheses of the same Monster with the same reducible ingredients only differ in fixed cost, so only the cheapest is kept.
        ///   This collapses the hundreds of interchangeable family * family Syntheses into a handful of recipes.
        /// - Recipes that cannot be part of a plan cheaper than the cost to beat are left out.
        ///
        /// It has three parts:
        /// - TunePrices computes a lower bound on the cost of any plan.
        /// - Dive finds a first plan greedily. It keeps a multiset of goals (Monsters that still have to be made) and the remaining inventory, and repeatedly takes a goal and picks the most promising way to make it.
        ///   Two rules need no choice, because following them never makes a plan worse: an ingredient that is still in the inventory is taken from it, and an ingredient that can be acquired is acquired.
        /// - Improve finds better plans, and the best plan, with a label search (LabelSearch).
        ///
        /// Costs in this class are scaled by Scale, so that prices can be fractions of an action.
        /// </summary>
        private sealed class ReducedSearch
        {
            private const int Scale = 1 << 12;
            // Costs at or above this (about 262000 actions) are treated as impossible. This keeps all sums far from overflowing.
            private const int Infinite = int.MaxValue / 2;
            private const int MaxActions = Infinite / Scale;
            private const int OptionScratch = -1;
            private const int OptionSource = -2;
            private const int OptionAcquire = -3;
            private const int OptionNone = -4;
            private const int MaxIngredients = 4;
            private const int TakeBits = 0;
            private const int AcquireBits = 1;
            private const int GoalBits = 2;
            private const int CostCacheLimit = 4096;
            private const int MaxDiveSteps = 2000;
            private const int DiveStepsPerNode = 8;
            private const int MaxUsageBits = 128;
            private const int MaxTuningIterations = 400;
            private const int TuningPatience = 8;
            private const int Root = 0;

            private readonly GameData gameData;
            private readonly SolverIndex index;
            private readonly int level;
            private readonly int[] relaxedCosts;
            private readonly int[] scratchCosts;

            // The reduced graph.
            private readonly int nodeCount;
            private readonly int[] monsterNodes;
            private readonly int[] nodeMonsters;
            private readonly int[] nodeOwned;
            private readonly bool[] nodeAcquirable;
            private readonly int[] nodeScratch;
            private readonly int[] nodeRecipeStarts;
            private readonly int[] nodeRecipeEnds;
            private readonly int[] recipeResults;
            private readonly int[] recipeSynths;
            private readonly int[] recipeCosts;
            private readonly int[] recipeIngredientStarts;
            private readonly int[] recipeIngredients;
            private readonly int[] usedInStarts;
            private readonly int[] usedIn;

            // Prices. An owned Monster costs its price per use in the lower bound, and the bound is refunded price * remaining. See TunePrices.
            private readonly int[] prices;

            // Scratch space for Relax.
            private readonly PriorityQueue<int, int> queue = new();
            private readonly bool[] finalized;
            private readonly int[] sources;
            private readonly int[] trialCosts;
            private readonly int[] trialOptions;

            // Search state.
            private readonly int[] remaining;
            private readonly int[] goals;
            private readonly ulong[] usedUp;
            private readonly Dictionary<ulong[], int[]> costCache = new(new BitsComparer());
            private readonly List<int> choices = [];
            private readonly List<Frame> frames = [];
            private int[] costs = [];
            private int goalTotal;
            private int impossibleGoals;
            private long goalCost;
            private long spent;
            private long refund;

            public long Work { get; private set; }
            private bool[]? tracked;
            public bool Complete { get; private set; }
            public int BestCost { get; private set; }
            public PlanTree? BestPlan { get; private set; }

            /// <summary>
            /// Builds the reduced graph for plans that cost less than costToBeat actions.
            /// Nodes are discovered from the target downwards, in order of "context": the least that the rest of a plan around that node can cost.
            /// </summary>
            public ReducedSearch(GameData gameData, int level, int[] owned, int[] relaxedCosts, int target, int costToBeat)
            {
                this.gameData = gameData;
                this.level = level;
                this.relaxedCosts = relaxedCosts;
                index = gameData.SolverIndex;
                scratchCosts = index.ScratchCosts[level];
                byte[] acquireKinds = index.AcquireKinds[level];

                monsterNodes = new int[index.MonsterCount];
                Array.Fill(monsterNodes, -1);
                List<int> monsters = [];
                List<int> contexts = [];
                List<bool> expanded = [];
                List<int> starts = [];
                List<int> ends = [];
                List<int> results = [];
                List<int> synths = [];
                List<int> fixedCosts = [];
                List<int> ingredientStarts = [0];
                List<int> ingredients = [];
                Dictionary<ulong, int> candidateByKey = [];
                Dictionary<int, int> bestPartners = [];
                List<(int Synth, int Fixed, int Lower)> candidates = [];
                Span<int> reducible = stackalloc int[MaxIngredients];

                void Reach(int monster, int context)
                {
                    int node = monsterNodes[monster];
                    if (node < 0)
                    {
                        node = monsters.Count;
                        monsterNodes[monster] = node;
                        monsters.Add(monster);
                        contexts.Add(context);
                        expanded.Add(false);
                        starts.Add(0);
                        ends.Add(0);
                        queue.Enqueue(node, context);
                    }
                    else if (!expanded[node] && context < contexts[node])
                    {
                        contexts[node] = context;
                        queue.Enqueue(node, context);
                    }
                }

                Reach(target, 0);
                while (queue.TryDequeue(out int node, out int context))
                {
                    if (expanded[node] || context != contexts[node])
                    {
                        continue;
                    }
                    expanded[node] = true;
                    int monster = monsters[node];
                    starts[node] = results.Count;
                    if (acquireKinds[monster] == NotAcquirable)
                    {
                        candidates.Clear();
                        candidateByKey.Clear();

                        // For every ingredient of a 2 ingredient Synthesis of this Monster, find the partner that is cheapest to make from scratch.
                        bestPartners.Clear();
                        void Partner(int ingredient, int partner)
                        {
                            if (!bestPartners.TryGetValue(ingredient, out int best)
                                || (scratchCosts[partner], relaxedCosts[partner], partner).CompareTo((scratchCosts[best], relaxedCosts[best], best)) < 0)
                            {
                                bestPartners[ingredient] = partner;
                            }
                        }
                        // An ingredient that is not owned always has to be made, which costs at least its relaxed cost.
                        // If its partner can also be combined with a Monster that costs no more than that from scratch, the Synthesis can never be the better choice.
                        bool Dominated(int ingredient, int partner) =>
                            owned[ingredient] == 0 && bestPartners[partner] != ingredient && scratchCosts[bestPartners[partner]] <= relaxedCosts[ingredient];

                        for (int i = index.ProducedByStarts[monster]; i < index.ProducedByStarts[monster + 1]; i++)
                        {
                            int first = index.SynthIngredientStarts[index.ProducedBy[i]];
                            if (index.SynthIngredientStarts[index.ProducedBy[i] + 1] - first == 2)
                            {
                                Partner(index.SynthIngredients[first], index.SynthIngredients[first + 1]);
                                Partner(index.SynthIngredients[first + 1], index.SynthIngredients[first]);
                            }
                        }

                        for (int i = index.ProducedByStarts[monster]; i < index.ProducedByStarts[monster + 1]; i++)
                        {
                            int synthId = index.ProducedBy[i];
                            int firstIngredient = index.SynthIngredientStarts[synthId];
                            if (index.SynthIngredientStarts[synthId + 1] - firstIngredient == 2
                                && (Dominated(index.SynthIngredients[firstIngredient], index.SynthIngredients[firstIngredient + 1])
                                    || Dominated(index.SynthIngredients[firstIngredient + 1], index.SynthIngredients[firstIngredient])))
                            {
                                continue;
                            }
                            long lower = 1;
                            long fixedCost = 1;
                            int count = 0;
                            bool usable = true;
                            for (int j = index.SynthIngredientStarts[synthId]; j < index.SynthIngredientStarts[synthId + 1]; j++)
                            {
                                int ingredient = index.SynthIngredients[j];
                                int relaxed = relaxedCosts[ingredient];
                                if (relaxed == Unobtainable)
                                {
                                    usable = false;
                                    break;
                                }
                                lower += relaxed;
                                if (relaxed < scratchCosts[ingredient])
                                {
                                    reducible[count++] = ingredient;
                                }
                                else
                                {
                                    fixedCost += relaxed;
                                }
                            }
                            // A Synthesis without reducible ingredients is never cheaper than the node's from-scratch plan, which is always an option.
                            if (!usable || count == 0 || lower >= MaxActions || (costToBeat != Unobtainable && context + lower >= costToBeat))
                            {
                                continue;
                            }
                            ulong key = 0;
                            reducible[..count].Sort();
                            for (int j = 0; j < count; j++)
                            {
                                key = (key << 16) | (uint)(reducible[j] + 1);
                            }
                            if (!candidateByKey.TryGetValue(key, out int candidate))
                            {
                                candidateByKey.Add(key, candidates.Count);
                                candidates.Add((synthId, (int)fixedCost, (int)lower));
                            }
                            else if (fixedCost < candidates[candidate].Fixed)
                            {
                                candidates[candidate] = (synthId, (int)fixedCost, (int)lower);
                            }
                        }

                        foreach ((int synthId, int fixedCost, int lower) in candidates)
                        {
                            results.Add(node);
                            synths.Add(synthId);
                            fixedCosts.Add(fixedCost * Scale);
                            for (int j = index.SynthIngredientStarts[synthId]; j < index.SynthIngredientStarts[synthId + 1]; j++)
                            {
                                int ingredient = index.SynthIngredients[j];
                                if (relaxedCosts[ingredient] < scratchCosts[ingredient])
                                {
                                    Reach(ingredient, context + lower - relaxedCosts[ingredient]);
                                    ingredients.Add(monsterNodes[ingredient]);
                                }
                            }
                            ingredientStarts.Add(ingredients.Count);
                        }
                    }
                    ends[node] = results.Count;
                }

                nodeCount = monsters.Count;
                nodeMonsters = monsters.ToArray();
                nodeRecipeStarts = starts.ToArray();
                nodeRecipeEnds = ends.ToArray();
                recipeResults = results.ToArray();
                recipeSynths = synths.ToArray();
                recipeCosts = fixedCosts.ToArray();
                recipeIngredientStarts = ingredientStarts.ToArray();
                recipeIngredients = ingredients.ToArray();
                nodeOwned = new int[nodeCount];
                nodeAcquirable = new bool[nodeCount];
                nodeScratch = new int[nodeCount];
                for (int node = 0; node < nodeCount; node++)
                {
                    int monster = nodeMonsters[node];
                    nodeOwned[node] = owned[monster];
                    nodeAcquirable[node] = acquireKinds[monster] != NotAcquirable;
                    nodeScratch[node] = !nodeAcquirable[node] && scratchCosts[monster] < MaxActions ? scratchCosts[monster] * Scale : Infinite;
                }

                usedInStarts = new int[nodeCount + 1];
                for (int pass = 0; pass < 2; pass++)
                {
                    // The first pass counts, the second pass fills.
                    int[] next = pass == 0 ? usedInStarts : usedInStarts.AsSpan(0, nodeCount).ToArray();
                    for (int recipe = 0; recipe < recipeResults.Length; recipe++)
                    {
                        int start = recipeIngredientStarts[recipe];
                        for (int i = start; i < recipeIngredientStarts[recipe + 1]; i++)
                        {
                            int ingredient = recipeIngredients[i];
                            if (Array.IndexOf(recipeIngredients, ingredient, start, i - start) < 0)
                            {
                                if (pass == 0)
                                {
                                    usedInStarts[ingredient + 1]++;
                                }
                                else
                                {
                                    usedIn![next[ingredient]++] = recipe;
                                }
                            }
                        }
                    }
                    if (pass == 0)
                    {
                        for (int node = 0; node < nodeCount; node++)
                        {
                            usedInStarts[node + 1] += usedInStarts[node];
                        }
                        usedIn = new int[usedInStarts[nodeCount]];
                    }
                }
                usedIn ??= [];

                prices = new int[nodeCount];
                finalized = new bool[nodeCount];
                sources = new int[nodeCount];
                trialCosts = new int[nodeCount];
                trialOptions = new int[nodeCount];
                remaining = new int[nodeCount];
                goals = new int[nodeCount];
                usedUp = new ulong[(nodeCount + 63) / 64];
                BestCost = costToBeat;
            }

            /// <summary>
            /// Computes the cheapest cost of every node when each node's inventory source costs sources[node] per use, in unlimited supply (Infinite if it has none).
            /// Nodes are finalized cheapest first. A recipe is priced once all of its ingredients are final.
            /// </summary>
            private void Relax(int[] nodeSources, int[] nodeCosts, int[] nodeOptions)
            {
                queue.Clear();
                Array.Clear(finalized);
                for (int node = 0; node < nodeCount; node++)
                {
                    int cost = Infinite;
                    int option = OptionNone;
                    if (nodeSources[node] < cost)
                    {
                        cost = nodeSources[node];
                        option = OptionSource;
                    }
                    if (nodeAcquirable[node] && Scale < cost)
                    {
                        cost = Scale;
                        option = OptionAcquire;
                    }
                    if (nodeScratch[node] < cost)
                    {
                        cost = nodeScratch[node];
                        option = OptionScratch;
                    }
                    nodeCosts[node] = cost;
                    nodeOptions[node] = option;
                    if (cost < Infinite)
                    {
                        queue.Enqueue(node, cost);
                    }
                }

                while (queue.TryDequeue(out int node, out int cost))
                {
                    if (finalized[node] || cost != nodeCosts[node])
                    {
                        continue;
                    }
                    finalized[node] = true;
                    for (int i = usedInStarts[node]; i < usedInStarts[node + 1]; i++)
                    {
                        int recipe = usedIn[i];
                        int result = recipeResults[recipe];
                        if (finalized[result])
                        {
                            continue;
                        }
                        long sum = recipeCosts[recipe];
                        bool ready = true;
                        for (int j = recipeIngredientStarts[recipe]; j < recipeIngredientStarts[recipe + 1]; j++)
                        {
                            int ingredient = recipeIngredients[j];
                            if (!finalized[ingredient])
                            {
                                ready = false;
                                break;
                            }
                            sum += nodeCosts[ingredient];
                        }
                        if (!ready || sum >= Infinite)
                        {
                            continue;
                        }
                        if (sum < nodeCosts[result])
                        {
                            nodeCosts[result] = (int)sum;
                            nodeOptions[result] = recipe;
                            queue.Enqueue(result, (int)sum);
                        }
                        else if (sum == nodeCosts[result] && nodeOptions[result] > recipe)
                        {
                            nodeOptions[result] = recipe;
                        }
                    }
                }
            }

            /// <summary>
            /// Chooses the prices of the owned Monsters, to make the search's lower bound as high as possible. Returns the resulting lower bound in actions.
            ///
            /// Why prices give a bound: give every owned Monster X a price p(X) >= 0 per use. A real plan uses X at most owned(X) times, so
            /// real cost >= (cost of the plan if X cost p(X) per use) - p(X) * owned(X) >= (cheapest such cost with X in unlimited supply) - p(X) * owned(X).
            /// The last expression is cheap to compute (Relax), and is a valid bound for any prices. With all prices at 0 it is the plain relaxed cost.
            ///
            /// How the prices are chosen: the bound's own solution uses each owned Monster some number of times. Where that is more than the player owns, the price goes up.
            /// Where it is less, the price goes down. Repeat with shrinking steps and keep the best prices seen (subgradient ascent on a concave function).
            /// The choice only affects how fast the search is, never its result.
            /// </summary>
            public int TunePrices(int costToBeat)
            {
                Array.Clear(prices);
                int[] bestPrices = new int[nodeCount];
                long[] needs = new long[nodeCount];
                int[] order = new int[nodeCount];
                long best = long.MinValue;
                long target = costToBeat == Unobtainable ? long.MaxValue : (long)costToBeat * Scale;
                double stepScale = 1;
                int sinceImprovement = 0;

                for (int iteration = 0; iteration < MaxTuningIterations; iteration++)
                {
                    long value = 0;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        sources[node] = nodeOwned[node] > 0 ? prices[node] : Infinite;
                        value -= (long)prices[node] * nodeOwned[node];
                    }
                    Relax(sources, trialCosts, trialOptions);
                    if (trialCosts[Root] >= Infinite)
                    {
                        // Not even the relaxed problem has a solution in this graph.
                        return Unobtainable;
                    }
                    value += trialCosts[Root];
                    if (value > best)
                    {
                        best = value;
                        Array.Copy(prices, bestPrices, nodeCount);
                        sinceImprovement = 0;
                    }
                    else if (++sinceImprovement == TuningPatience)
                    {
                        stepScale /= 2;
                        sinceImprovement = 0;
                    }

                    // Count how often the solution uses each node. A node costs more than its ingredients, so descending cost is a valid top down order.
                    Array.Clear(needs);
                    for (int node = 0; node < nodeCount; node++)
                    {
                        order[node] = node;
                    }
                    Array.Sort(order, (a, b) => trialCosts[a] != trialCosts[b] ? trialCosts[b].CompareTo(trialCosts[a]) : a.CompareTo(b));
                    needs[Root] = 1;
                    double norm = 0;
                    foreach (int node in order)
                    {
                        int option = trialOptions[node];
                        if (option >= 0 && needs[node] > 0)
                        {
                            for (int j = recipeIngredientStarts[option]; j < recipeIngredientStarts[option + 1]; j++)
                            {
                                needs[recipeIngredients[j]] += needs[node];
                            }
                        }
                        if (nodeOwned[node] > 0)
                        {
                            // From here on, needs holds the excess: uses minus owned. A negative excess only matters while there is a price left to lower.
                            needs[node] = (option == OptionSource ? needs[node] : 0) - nodeOwned[node];
                            if (needs[node] > 0 || prices[node] > 0)
                            {
                                norm += (double)needs[node] * needs[node];
                            }
                        }
                    }
                    if (norm == 0 || best >= target)
                    {
                        // The solution respects the inventory (so the bound is exact), or the bound already rules out every plan in this graph.
                        break;
                    }

                    // Polyak step: sized by how far the bound still is from the cost to beat.
                    double gap = target == long.MaxValue ? Scale : Math.Max(target - value, Scale);
                    double step = stepScale * gap / norm;
                    bool moved = false;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        if (nodeOwned[node] > 0)
                        {
                            int price = (int)Math.Clamp(Math.Round(prices[node] + step * needs[node]), 0, Infinite - 1);
                            moved |= price != prices[node];
                            prices[node] = price;
                        }
                    }
                    if (!moved)
                    {
                        break;
                    }
                }

                Array.Copy(bestPrices, prices, nodeCount);
                return ToActions(best);
            }

            private static int ToActions(long scaled) => scaled <= 0 ? 0 : (int)((scaled + Scale - 1) / Scale);

            /// <summary>
            /// Looks for a good plan that costs less than costToBeat actions, quickly: a depth first search that always tries the most promising option first, and stops at the first plan it completes.
            /// It gives up after a fixed number of steps. Whatever it finds is only used as the cost to beat, so it does not have to be optimal, or even find anything.
            /// </summary>
            public void Dive(int costToBeat)
            {
                BestCost = costToBeat;
                BestPlan = null;
                choices.Clear();
                costCache.Clear();
                Array.Clear(goals);
                Array.Clear(usedUp);
                spent = 0;
                refund = 0;
                for (int node = 0; node < nodeCount; node++)
                {
                    remaining[node] = nodeOwned[node];
                    refund += (long)prices[node] * nodeOwned[node];
                }
                goals[Root] = 1;
                goalTotal = 1;
                RefreshCosts();
                if (impossibleGoals > 0 || ToActions(spent + goalCost - refund) >= BestCost)
                {
                    return;
                }

                // An explicit stack of frames, so that deep plans cannot overflow the call stack.
                int steps = MaxDiveSteps + (DiveStepsPerNode * nodeCount);
                int depth = 0;
                bool done = Enter(depth);
                while (depth >= 0 && !done && steps-- > 0)
                {
                    Frame frame = frames[depth];
                    if (frame.Next < frame.Options.Count && ToActions(frame.Options[frame.Next].Bound) < BestCost)
                    {
                        // Options are sorted, so the first one that cannot beat the cost to beat ends the frame.
                        frame.Applied = frame.Options[frame.Next++].Option;
                        frame.Kinds = Apply(frame.Goal, frame.Applied);
                        choices.Add(frame.Applied);
                        done = Enter(++depth);
                    }
                    else if (--depth >= 0)
                    {
                        Frame parent = frames[depth];
                        choices.RemoveAt(choices.Count - 1);
                        Undo(parent.Goal, parent.Applied, parent.Kinds);
                        spent = parent.Spent;
                        refund = parent.Refund;
                        goalCost = parent.GoalCost;
                        impossibleGoals = parent.ImpossibleGoals;
                        costs = parent.Costs;
                    }
                }
            }

            /// <summary>
            /// Loads the node costs for the current set of used up Monsters, and re-totals the goals.
            /// A used up Monster has no inventory source any more. The other owned Monsters cost their price (0 if not priced).
            /// </summary>
            private void RefreshCosts()
            {
                if (!costCache.TryGetValue(usedUp, out int[]? cached))
                {
                    for (int node = 0; node < nodeCount; node++)
                    {
                        sources[node] = remaining[node] > 0 ? prices[node] : Infinite;
                    }
                    cached = new int[nodeCount];
                    Relax(sources, cached, trialOptions);
                    if (costCache.Count >= CostCacheLimit)
                    {
                        costCache.Clear();
                    }
                    costCache.Add((ulong[])usedUp.Clone(), cached);
                }
                costs = cached;
                goalCost = 0;
                impossibleGoals = 0;
                for (int node = 0; node < nodeCount; node++)
                {
                    if (goals[node] > 0)
                    {
                        if (costs[node] >= Infinite)
                        {
                            impossibleGoals += goals[node];
                        }
                        else
                        {
                            goalCost += (long)costs[node] * goals[node];
                        }
                    }
                }
            }

            /// <summary>
            /// Makes one goal of the node with the given option. Returns what happened to each ingredient, 2 bits per ingredient, for Undo.
            /// </summary>
            private int Apply(int node, int option)
            {
                goals[node]--;
                goalTotal--;
                if (option == OptionScratch)
                {
                    spent += nodeScratch[node];
                    goalCost -= costs[node];
                    return 0;
                }

                spent += recipeCosts[option];
                goalCost -= costs[node];
                int kinds = 0;
                int shift = 0;
                bool usedUpChanged = false;
                for (int i = recipeIngredientStarts[option]; i < recipeIngredientStarts[option + 1]; i++, shift += 2)
                {
                    int ingredient = recipeIngredients[i];
                    if (remaining[ingredient] > 0)
                    {
                        kinds |= TakeBits << shift;
                        remaining[ingredient]--;
                        refund -= prices[ingredient];
                        if (remaining[ingredient] == 0)
                        {
                            usedUp[ingredient >> 6] |= 1UL << (ingredient & 63);
                            usedUpChanged = true;
                        }
                    }
                    else if (nodeAcquirable[ingredient])
                    {
                        kinds |= AcquireBits << shift;
                        spent += Scale;
                    }
                    else
                    {
                        kinds |= GoalBits << shift;
                        goals[ingredient]++;
                        goalTotal++;
                        if (costs[ingredient] >= Infinite)
                        {
                            impossibleGoals++;
                        }
                        else
                        {
                            goalCost += costs[ingredient];
                        }
                    }
                }
                if (usedUpChanged)
                {
                    RefreshCosts();
                }
                return kinds;
            }

            /// <summary>
            /// Reverts Apply. The caller restores the totals (spent, refund, goal costs) that it saved before Apply.
            /// </summary>
            private void Undo(int node, int option, int kinds)
            {
                goals[node]++;
                goalTotal++;
                if (option == OptionScratch)
                {
                    return;
                }
                int shift = 0;
                for (int i = recipeIngredientStarts[option]; i < recipeIngredientStarts[option + 1]; i++, shift += 2)
                {
                    int ingredient = recipeIngredients[i];
                    int kind = (kinds >> shift) & 3;
                    if (kind == TakeBits)
                    {
                        remaining[ingredient]++;
                        usedUp[ingredient >> 6] &= ~(1UL << (ingredient & 63));
                    }
                    else if (kind == GoalBits)
                    {
                        goals[ingredient]--;
                        goalTotal--;
                    }
                }
            }

            /// <summary>
            /// One step of the dive: takes the first open goal, and lists every way to make it, most promising first.
            /// An option's bound is the least that a finished plan through it can cost: spent + cheapest possible cost of the open goals - refund.
            /// Returns true if there are no goals left, which means the choices made so far form a complete plan.
            /// </summary>
            private bool Enter(int depth)
            {
                while (frames.Count <= depth)
                {
                    frames.Add(new Frame());
                }
                Frame frame = frames[depth];
                List<(long Bound, long Refund, int Option)> options = frame.Options;
                options.Clear();
                frame.Next = 0;

                if (goalTotal == 0)
                {
                    // The bound of a finished plan can be lower than its cost, when priced Monsters are left over. So the cost still has to be checked.
                    int total = (int)(spent / Scale);
                    if (total < BestCost)
                    {
                        BestCost = total;
                        BestPlan = BuildPlan();
                    }
                    return true;
                }

                int goal = 0;
                while (goals[goal] == 0)
                {
                    goal++;
                }
                frame.Goal = goal;
                frame.Spent = spent;
                frame.Refund = refund;
                frame.GoalCost = goalCost;
                frame.ImpossibleGoals = impossibleGoals;
                frame.Costs = costs;

                if (nodeScratch[goal] < Infinite)
                {
                    options.Add((spent + goalCost - refund - costs[goal] + nodeScratch[goal], refund, OptionScratch));
                }
                for (int recipe = nodeRecipeStarts[goal]; recipe < nodeRecipeEnds[goal]; recipe++)
                {
                    int kinds = Apply(goal, recipe);
                    if (impossibleGoals == 0)
                    {
                        options.Add((spent + goalCost - refund, refund, recipe));
                    }
                    Undo(goal, recipe, kinds);
                    spent = frame.Spent;
                    refund = frame.Refund;
                    goalCost = frame.GoalCost;
                    impossibleGoals = frame.ImpossibleGoals;
                    costs = frame.Costs;
                }
                // Lowest bound first. On ties, the option that uses up the most priced inventory (those Monsters are in short supply, so a good plan uses all of them),
                // then the from-scratch option, then the lowest recipe.
                options.Sort();
                return false;
            }

            /// <summary>
            /// Turns the choices that led to the current, finished state into a plan, by replaying them from the start.
            /// </summary>
            private PlanTree BuildPlan()
            {
                PlanTree plan = new(gameData, level);
                int[] left = (int[])nodeOwned.Clone();
                int[] open = new int[nodeCount];
                Queue<int>?[] pending = new Queue<int>?[nodeCount];

                void Open(int node, int planNode)
                {
                    open[node]++;
                    (pending[node] ??= new Queue<int>()).Enqueue(planNode);
                }

                Open(Root, plan.Add(nodeMonsters[Root], PlanTree.NoParent));
                foreach (int option in choices)
                {
                    int goal = 0;
                    while (open[goal] == 0)
                    {
                        goal++;
                    }
                    open[goal]--;
                    int planNode = pending[goal]!.Dequeue();
                    if (option == OptionScratch)
                    {
                        plan.ExpandFromScratch(planNode);
                        continue;
                    }

                    int synthId = recipeSynths[option];
                    plan.Synthesize(planNode, synthId);
                    int next = recipeIngredientStarts[option];
                    for (int i = index.SynthIngredientStarts[synthId]; i < index.SynthIngredientStarts[synthId + 1]; i++)
                    {
                        int monster = index.SynthIngredients[i];
                        int child = plan.Add(monster, planNode);
                        if (relaxedCosts[monster] >= scratchCosts[monster])
                        {
                            plan.ExpandFromScratch(child);
                            continue;
                        }
                        int ingredient = recipeIngredients[next++];
                        if (left[ingredient] > 0)
                        {
                            left[ingredient]--;
                            plan.TakeFromInventory(child);
                        }
                        else if (nodeAcquirable[ingredient])
                        {
                            plan.Acquire(child);
                        }
                        else
                        {
                            Open(ingredient, child);
                        }
                    }
                }
                return plan;
            }

            /// <summary>
            /// Looks for a plan that costs less than costToBeat actions with the label search. Returns true if it found one (BestCost and BestPlan are then set).
            /// With no limit on the labels per Monster, and if the work limit is not reached (see Complete), the plan it finds is the cheapest plan there is, and finding none means there is none.
            ///
            /// Only some owned Monsters are "tracked": the ones that plans want more of than the player owns. The others are treated as unlimited.
            /// If the cheapest plan found that way uses too many of an untracked Monster, that Monster becomes tracked and the search runs again.
            /// Once the cheapest plan respects the whole inventory, it is optimal, because limiting more Monsters could only have made plans more expensive.
            /// </summary>
            public bool Improve(int costToBeat, int labelsPerNode, long maxWork)
            {
                if (tracked == null)
                {
                    tracked = new bool[nodeCount];
                    for (int node = 0; node < nodeCount; node++)
                    {
                        tracked[node] = nodeOwned[node] > 0 && prices[node] > 0;
                    }
                }
                int[] used = new int[nodeCount];
                long work = 0;
                Work = 0;
                Complete = false;
                while (true)
                {
                    LabelSearch labels = new(this, tracked, costToBeat, labelsPerNode, maxWork - work);
                    int rootLabel = labels.Run();
                    work += labels.Work;
                    Work = work;
                    if (rootLabel < 0)
                    {
                        Complete = !labels.Incomplete;
                        return false;
                    }
                    PlanTree plan = new(gameData, level);
                    Array.Clear(used);
                    labels.AddToPlan(rootLabel, plan, plan.Add(nodeMonsters[Root], PlanTree.NoParent), used);
                    bool feasible = true;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        if (used[node] > nodeOwned[node])
                        {
                            tracked[node] = true;
                            feasible = false;
                        }
                    }
                    if (feasible)
                    {
                        Complete = !labels.Incomplete;
                        BestCost = labels.CostOf(rootLabel);
                        BestPlan = plan;
                        return true;
                    }
                    if (work >= maxWork)
                    {
                        return false;
                    }
                }
            }

            /// <summary>
            /// Finds the cheapest plan when the tracked owned Monsters are limited to what the player owns, by dynamic programming over "labels".
            ///
            /// A label says: this Monster can be made for this many actions, using this many of each tracked Monster.
            /// Labels are combined bottom up: a finished label is combined, through every recipe its Monster is an ingredient of,
            /// with the finished labels of the other ingredients, which creates labels for the recipe's result.
            /// The number of labels depends on how many tracked Monsters there are and how many of each the player owns, not on how long the plan is.
            ///
            /// Three things keep the number of labels down:
            /// 1. Order. Labels are finished in order of "the least a whole plan around this label can cost" (the label's own cost plus the cheapest possible rest of the plan, priced as in TunePrices).
            ///    So the search never looks at a label that cannot be part of a plan that is cheaper than the best plan found so far, and it can stop at the first label that is too expensive.
            /// 2. Replacement. A tracked Monster X can also be made without touching the tracked inventory, for "replacement cost" r(X) actions.
            ///    A label that wants more of X than the player owns is still kept: the extra ones are made for r(X) each.
            /// 3. Dominance. Label A makes label B (of the same Monster) pointless if A is at least as cheap as B even after paying r(X) for every X that A uses more of than B.
            ///    Whatever plan B is part of, A fits in its place: the rest of the plan makes the X it is now missing, at no extra cost overall.
            ///
            /// Usage is packed into a UInt128, one bit field per tracked Monster, each with a spare top bit.
            /// The spare bits make adding two usages, and comparing a usage against a limit, single operations on the whole word.
            /// </summary>
            private sealed class LabelSearch
            {
                private readonly record struct Candidate(int Node, int Option, int Cost, UInt128 Usage, long Priced, int Child0, int Child1, int Child2, int Child3);

                private const long Unreachable = long.MaxValue;
                private const int NoReplacement = -1;
                private const int EnqueueWork = 8;

                private readonly ReducedSearch graph;
                private readonly bool[] tracked;
                private readonly int[] nodeFields;
                private readonly int[] fieldShifts;
                private readonly ulong[] fieldMasks;
                private readonly int[] fieldCaps;
                private readonly int[] fieldPrices;
                private readonly int[] fieldReplaceCosts;
                private readonly int fieldCount;
                private readonly int cheapestReplacement = int.MaxValue;
                private readonly UInt128 limits;
                private readonly UInt128 guards;
                private readonly int[] replaceOptions;
                private readonly int[] minCosts;
                private readonly long[] contexts;
                private readonly long refund;
                private readonly bool solvable;
                private readonly bool tooWide;

                private readonly List<int> labelNodes = [];
                private readonly List<int> labelCosts = [];
                private readonly List<int> labelOptions = [];
                private readonly List<UInt128> labelUsages = [];
                private readonly List<long> labelKeys = [];
                private readonly List<int> labelChildStarts = [];
                private readonly List<int> labelChildren = [];
                private readonly List<int>[] finalLabels;
                private readonly PriorityQueue<Candidate, long> candidates = new();
                private readonly Dictionary<(int Node, UInt128 Usage), int> cheapestQueued = [];
                private readonly int[] chosen = new int[MaxIngredients];
                private int[] left = [];
                private readonly int labelsPerNode;
                private readonly long maxWork;
                private int best;
                private int bestLabel = -1;

                public LabelSearch(ReducedSearch graph, bool[] tracked, int costToBeat, int labelsPerNode, long maxWork)
                {
                    this.graph = graph;
                    this.tracked = tracked;
                    this.labelsPerNode = labelsPerNode;
                    this.maxWork = maxWork;
                    best = costToBeat;
                    int nodeCount = graph.nodeCount;
                    nodeFields = new int[nodeCount];
                    contexts = new long[nodeCount];
                    finalLabels = new List<int>[nodeCount];
                    for (int node = 0; node < nodeCount; node++)
                    {
                        finalLabels[node] = [];
                        nodeFields[node] = tracked[node] ? fieldCount++ : -1;
                    }
                    fieldShifts = new int[fieldCount];
                    fieldMasks = new ulong[fieldCount];
                    fieldCaps = new int[fieldCount];
                    fieldPrices = new int[fieldCount];
                    fieldReplaceCosts = new int[fieldCount];

                    // What it costs to make each Monster without the tracked inventory.
                    int[] sources = new int[nodeCount];
                    int[] replaceCosts = new int[nodeCount];
                    replaceOptions = new int[nodeCount];
                    for (int node = 0; node < nodeCount; node++)
                    {
                        sources[node] = graph.nodeOwned[node] > 0 && !tracked[node] ? 0 : Infinite;
                    }
                    graph.Relax(sources, replaceCosts, replaceOptions);

                    int bit = 0;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        int field = nodeFields[node];
                        if (field < 0)
                        {
                            continue;
                        }
                        // A plan of fewer than costToBeat actions has fewer than 3 * costToBeat + 1 leaves, so it can never use more than that.
                        long cap = costToBeat == Unobtainable ? graph.nodeOwned[node] : Math.Min(graph.nodeOwned[node], (3L * costToBeat) + 1);
                        int width = 65 - BitOperations.LeadingZeroCount((ulong)cap);
                        if (bit + width > MaxUsageBits)
                        {
                            // More tracked Monsters than a usage can hold. The search does not run, and says that it left something out.
                            tooWide = true;
                            break;
                        }
                        fieldShifts[field] = bit;
                        fieldMasks[field] = (1UL << width) - 1;
                        fieldCaps[field] = (int)cap;
                        limits |= (UInt128)(ulong)cap << bit;
                        guards |= UInt128.One << (bit + width - 1);
                        bit += width;

                        // A price above the replacement cost would be pointless, and the search relies on it not being higher.
                        fieldReplaceCosts[field] = replaceCosts[node] < Infinite ? replaceCosts[node] / Scale : NoReplacement;
                        fieldPrices[field] = replaceCosts[node] < Infinite ? Math.Min(graph.prices[node], replaceCosts[node]) : graph.prices[node];
                        if (fieldReplaceCosts[field] != NoReplacement)
                        {
                            cheapestReplacement = Math.Min(cheapestReplacement, fieldReplaceCosts[field]);
                        }
                        refund += (long)fieldPrices[field] * cap;
                    }

                    // The cheapest priced cost of every node, and from that the cheapest priced cost of the rest of a plan around every node ("context").
                    for (int node = 0; node < nodeCount; node++)
                    {
                        sources[node] = graph.nodeOwned[node] > 0 ? (tracked[node] ? fieldPrices[nodeFields[node]] : 0) : Infinite;
                        contexts[node] = Unreachable;
                    }
                    minCosts = new int[nodeCount];
                    graph.Relax(sources, minCosts, new int[nodeCount]);
                    solvable = minCosts[Root] < Infinite;
                    PriorityQueue<int, long> queue = new();
                    contexts[Root] = 0;
                    queue.Enqueue(Root, 0);
                    while (queue.TryDequeue(out int node, out long context))
                    {
                        if (context != contexts[node])
                        {
                            continue;
                        }
                        for (int recipe = graph.nodeRecipeStarts[node]; recipe < graph.nodeRecipeEnds[node]; recipe++)
                        {
                            long total = context + graph.recipeCosts[recipe];
                            bool possible = true;
                            for (int i = graph.recipeIngredientStarts[recipe]; i < graph.recipeIngredientStarts[recipe + 1] && possible; i++)
                            {
                                possible = minCosts[graph.recipeIngredients[i]] < Infinite;
                                total += minCosts[graph.recipeIngredients[i]];
                            }
                            for (int i = graph.recipeIngredientStarts[recipe]; i < graph.recipeIngredientStarts[recipe + 1] && possible; i++)
                            {
                                int ingredient = graph.recipeIngredients[i];
                                if (total - minCosts[ingredient] < contexts[ingredient])
                                {
                                    contexts[ingredient] = total - minCosts[ingredient];
                                    queue.Enqueue(ingredient, contexts[ingredient]);
                                }
                            }
                        }
                    }
                }

                /// <summary>
                /// Counts the search's inner loop steps. The work limit is on this count, not on time, so that the same input always gives the same result.
                /// </summary>
                public long Work { get; private set; }

                /// <summary>
                /// True if the search skipped something: it ran into the work limit or into the limit on labels per Monster, or there were too many tracked Monsters. Its result is then not proven to be the best.
                /// </summary>
                public bool Incomplete { get; private set; }

                public int CostOf(int label) => labelCosts[label];

                /// <summary>
                /// The highest bound that a label may have, to still be part of a plan that beats the best plan so far.
                /// </summary>
                private long Threshold => best == Unobtainable ? long.MaxValue : ((long)(best - 1) * Scale) + refund;

                /// <summary>
                /// True if every field of usage is at most the matching field of limit. Subtracting from the limit with its spare bits set borrows from a spare bit exactly where a field is too large.
                /// </summary>
                private bool Within(UInt128 usage, UInt128 limit) => (((limit | guards) - usage) & guards) == guards;

                private int Field(UInt128 usage, int field) => (int)((ulong)(usage >> fieldShifts[field]) & fieldMasks[field]);

                /// <summary>
                /// True if a finished label of the node makes a label with this cost and usage pointless.
                /// </summary>
                private bool IsDominated(int node, int cost, UInt128 usage)
                {
                    List<int> nodeLabels = finalLabels[node];
                    Work += nodeLabels.Count;
                    for (int i = 0; i < nodeLabels.Count; i++)
                    {
                        int other = nodeLabels[i];
                        int budget = cost - labelCosts[other];
                        if (budget < 0)
                        {
                            continue;
                        }
                        UInt128 otherUsage = labelUsages[other];
                        if (Within(otherUsage, usage))
                        {
                            return true;
                        }
                        if (budget < cheapestReplacement)
                        {
                            continue;
                        }
                        bool dominated = true;
                        for (int field = 0; field < fieldCount && dominated; field++)
                        {
                            int extra = Field(otherUsage, field) - Field(usage, field);
                            if (extra > 0)
                            {
                                long charge = fieldReplaceCosts[field] == NoReplacement ? long.MaxValue : (long)extra * fieldReplaceCosts[field];
                                dominated = charge <= budget;
                                budget -= dominated ? (int)charge : 0;
                            }
                        }
                        if (dominated)
                        {
                            return true;
                        }
                    }
                    return false;
                }

                private void Queue(int node, int cost, int option, UInt128 usage, long priced, int child0 = -1, int child1 = -1, int child2 = -1, int child3 = -1)
                {
                    if (contexts[node] == Unreachable)
                    {
                        return;
                    }
                    long bound = contexts[node] + ((long)cost * Scale) + priced;
                    if (bound > Threshold)
                    {
                        return;
                    }
                    if (cheapestQueued.TryGetValue((node, usage), out int queued) && queued <= cost)
                    {
                        return;
                    }
                    cheapestQueued[(node, usage)] = cost;
                    Work += EnqueueWork;
                    candidates.Enqueue(new Candidate(node, option, cost, usage, priced, child0, child1, child2, child3), bound);
                }

                /// <summary>
                /// Returns the cheapest label of the target that costs less than the cost to beat, or -1 if there is none.
                /// </summary>
                public int Run()
                {
                    if (tooWide)
                    {
                        Incomplete = true;
                        return -1;
                    }
                    if (!solvable)
                    {
                        return -1;
                    }
                    for (int node = 0; node < graph.nodeCount; node++)
                    {
                        if (graph.nodeOwned[node] > 0)
                        {
                            int field = nodeFields[node];
                            if (field < 0)
                            {
                                Queue(node, 0, OptionSource, UInt128.Zero, 0);
                            }
                            else
                            {
                                Queue(node, 0, OptionSource, UInt128.One << fieldShifts[field], fieldPrices[field]);
                            }
                        }
                        if (graph.nodeAcquirable[node])
                        {
                            Queue(node, 1, OptionAcquire, UInt128.Zero, 0);
                        }
                        if (graph.nodeScratch[node] < Infinite)
                        {
                            Queue(node, graph.nodeScratch[node] / Scale, OptionScratch, UInt128.Zero, 0);
                        }
                    }

                    while (candidates.TryDequeue(out Candidate candidate, out long bound) && bound <= Threshold)
                    {
                        if (Work >= maxWork)
                        {
                            Incomplete = true;
                            break;
                        }
                        int node = candidate.Node;
                        if (cheapestQueued[(node, candidate.Usage)] != candidate.Cost || IsDominated(node, candidate.Cost, candidate.Usage))
                        {
                            continue;
                        }
                        if (finalLabels[node].Count >= labelsPerNode)
                        {
                            Incomplete = true;
                            continue;
                        }

                        int label = labelNodes.Count;
                        labelNodes.Add(node);
                        labelCosts.Add(candidate.Cost);
                        labelOptions.Add(candidate.Option);
                        labelUsages.Add(candidate.Usage);
                        labelKeys.Add(((long)candidate.Cost * Scale) + candidate.Priced);
                        labelChildStarts.Add(labelChildren.Count);
                        if (candidate.Option >= 0)
                        {
                            int count = graph.recipeIngredientStarts[candidate.Option + 1] - graph.recipeIngredientStarts[candidate.Option];
                            for (int i = 0; i < count; i++)
                            {
                                labelChildren.Add(i switch { 0 => candidate.Child0, 1 => candidate.Child1, 2 => candidate.Child2, _ => candidate.Child3 });
                            }
                        }
                        finalLabels[node].Add(label);
                        if (node == Root)
                        {
                            // A plan. It is not expanded: a plan that makes the target on the way to the target is never the cheapest.
                            if (candidate.Cost < best)
                            {
                                best = candidate.Cost;
                                bestLabel = label;
                            }
                            continue;
                        }

                        for (int i = graph.usedInStarts[node]; i < graph.usedInStarts[node + 1]; i++)
                        {
                            int recipe = graph.usedIn[i];
                            int result = graph.recipeResults[recipe];
                            if (contexts[result] == Unreachable)
                            {
                                continue;
                            }
                            long keyLimit = Threshold == long.MaxValue ? long.MaxValue : Threshold - contexts[result];
                            int start = graph.recipeIngredientStarts[recipe];
                            int end = graph.recipeIngredientStarts[recipe + 1];
                            for (int position = start; position < end; position++)
                            {
                                if (graph.recipeIngredients[position] == node)
                                {
                                    Combine(recipe, start, position, label, graph.recipeCosts[recipe] / Scale, UInt128.Zero, 0, keyLimit);
                                }
                            }
                        }
                    }
                    return bestLabel;
                }

                /// <summary>
                /// Creates the labels of a recipe's result that use the new label at the given ingredient position, by choosing a finished label for every other ingredient.
                /// Where the same Monster is an ingredient more than once, earlier positions only take older labels, so that every combination is created exactly once.
                /// The labels of a Monster are finished in order of their priced cost, so the loop can stop at the first label that makes the combination too expensive.
                /// </summary>
                private void Combine(int recipe, int current, int position, int newLabel, int cost, UInt128 usage, long priced, long keyLimit)
                {
                    int start = graph.recipeIngredientStarts[recipe];
                    int end = graph.recipeIngredientStarts[recipe + 1];
                    if (current == end)
                    {
                        Queue(graph.recipeResults[recipe], cost, recipe, usage, priced, chosen[0], end - start > 1 ? chosen[1] : -1, end - start > 2 ? chosen[2] : -1, end - start > 3 ? chosen[3] : -1);
                        return;
                    }

                    long rest = 0;
                    for (int i = current + 1; i < end; i++)
                    {
                        rest += minCosts[graph.recipeIngredients[i]];
                    }
                    long soFar = ((long)cost * Scale) + priced + rest;

                    int ingredient = graph.recipeIngredients[current];
                    List<int> nodeLabels = finalLabels[ingredient];
                    int first = 0;
                    int count = nodeLabels.Count;
                    if (current == position)
                    {
                        first = count - 1;
                    }
                    else if (current < position && ingredient == labelNodes[newLabel])
                    {
                        count--;
                    }
                    for (int i = first; i < count; i++)
                    {
                        Work++;
                        int label = nodeLabels[i];
                        if (keyLimit - soFar < labelKeys[label])
                        {
                            break;
                        }
                        int newCost = cost + labelCosts[label];
                        long newPriced = priced + labelKeys[label] - ((long)labelCosts[label] * Scale);
                        UInt128 total = usage + labelUsages[label];
                        if (!Within(total, limits) && !Saturate(ref total, ref newCost, ref newPriced))
                        {
                            continue;
                        }
                        chosen[current - start] = label;
                        Combine(recipe, current + 1, position, newLabel, newCost, total, newPriced, keyLimit);
                    }
                }

                /// <summary>
                /// Brings a usage that wants more than the player owns back within the limits, by making the extra Monsters instead of taking them. False if one of them cannot be made.
                /// </summary>
                private bool Saturate(ref UInt128 usage, ref int cost, ref long priced)
                {
                    for (int field = 0; field < fieldCount; field++)
                    {
                        int extra = Field(usage, field) - fieldCaps[field];
                        if (extra > 0)
                        {
                            if (fieldReplaceCosts[field] == NoReplacement || (long)extra * fieldReplaceCosts[field] > MaxActions - cost)
                            {
                                return false;
                            }
                            cost += extra * fieldReplaceCosts[field];
                            priced -= (long)extra * fieldPrices[field];
                            usage -= (UInt128)(ulong)extra << fieldShifts[field];
                        }
                    }
                    return true;
                }

                /// <summary>
                /// Writes the plan that a label stands for into the plan tree, and counts how many of each owned node it takes from the inventory.
                /// </summary>
                public void AddToPlan(int label, PlanTree plan, int planNode, int[] used)
                {
                    left = (int[])graph.nodeOwned.Clone();
                    AddLabelToPlan(label, plan, planNode, used);
                }

                private void AddLabelToPlan(int label, PlanTree plan, int planNode, int[] used)
                {
                    int node = labelNodes[label];
                    int option = labelOptions[label];
                    if (option == OptionSource)
                    {
                        if (tracked[node] && left[node] == 0)
                        {
                            // The label wanted more than the player owns. The extra ones are made.
                            AddReplacementToPlan(node, plan, planNode, used);
                        }
                        else
                        {
                            left[node]--;
                            used[node]++;
                            plan.TakeFromInventory(planNode);
                        }
                    }
                    else if (option == OptionAcquire)
                    {
                        plan.Acquire(planNode);
                    }
                    else if (option == OptionScratch)
                    {
                        plan.ExpandFromScratch(planNode);
                    }
                    else
                    {
                        SolverIndex index = graph.index;
                        int synthId = graph.recipeSynths[option];
                        plan.Synthesize(planNode, synthId);
                        int childStart = labelChildStarts[label];
                        int childCount = graph.recipeIngredientStarts[option + 1] - graph.recipeIngredientStarts[option];
                        int taken = 0;
                        for (int i = index.SynthIngredientStarts[synthId]; i < index.SynthIngredientStarts[synthId + 1]; i++)
                        {
                            int monster = index.SynthIngredients[i];
                            int child = plan.Add(monster, planNode);
                            if (graph.relaxedCosts[monster] >= graph.scratchCosts[monster])
                            {
                                plan.ExpandFromScratch(child);
                                continue;
                            }
                            // The label's children are in the order of the recipe's ingredients, which need not be the order of the Synthesis' ingredients.
                            for (int j = 0; j < childCount; j++)
                            {
                                int childLabel = labelChildren[childStart + j];
                                if ((taken & (1 << j)) == 0 && graph.nodeMonsters[labelNodes[childLabel]] == monster)
                                {
                                    taken |= 1 << j;
                                    AddLabelToPlan(childLabel, plan, child, used);
                                    break;
                                }
                            }
                        }
                    }
                }

                private void AddReplacementToPlan(int node, PlanTree plan, int planNode, int[] used)
                {
                    int option = replaceOptions[node];
                    if (option == OptionSource)
                    {
                        used[node]++;
                        plan.TakeFromInventory(planNode);
                    }
                    else if (option == OptionAcquire)
                    {
                        plan.Acquire(planNode);
                    }
                    else if (option == OptionScratch)
                    {
                        plan.ExpandFromScratch(planNode);
                    }
                    else
                    {
                        SolverIndex index = graph.index;
                        int synthId = graph.recipeSynths[option];
                        plan.Synthesize(planNode, synthId);
                        for (int i = index.SynthIngredientStarts[synthId]; i < index.SynthIngredientStarts[synthId + 1]; i++)
                        {
                            int monster = index.SynthIngredients[i];
                            int child = plan.Add(monster, planNode);
                            if (graph.relaxedCosts[monster] >= graph.scratchCosts[monster])
                            {
                                plan.ExpandFromScratch(child);
                            }
                            else
                            {
                                AddReplacementToPlan(graph.monsterNodes[monster], plan, child, used);
                            }
                        }
                    }
                }
            }

            /// <summary>
            /// One level of the dive: the goal being made, the ways to make it, and the totals to restore when an option is undone.
            /// </summary>
            private sealed class Frame
            {
                public List<(long Bound, long Refund, int Option)> Options { get; } = [];
                public int Goal { get; set; }
                public int Next { get; set; }
                public int Applied { get; set; }
                public int Kinds { get; set; }
                public long Spent { get; set; }
                public long Refund { get; set; }
                public long GoalCost { get; set; }
                public int ImpossibleGoals { get; set; }
                public int[] Costs { get; set; } = [];
            }

            private sealed class BitsComparer : IEqualityComparer<ulong[]>
            {
                public bool Equals(ulong[]? x, ulong[]? y) => x != null && y != null && x.AsSpan().SequenceEqual(y);

                public int GetHashCode(ulong[] obj)
                {
                    HashCode hash = new();
                    foreach (ulong bits in obj)
                    {
                        hash.Add(bits);
                    }
                    return hash.ToHashCode();
                }
            }
        }
    }
}
