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
        public sealed record Solution(List<GameAction> Actions, bool IsShortest)
        {
            /// <summary>
            /// For the tests. True if the search stopped without its proof because the label search was left alone with an input whose costs are beyond it (ReducedSearch.LabelsCapped).
            /// That is the one way in which a search without a limit ends without a proof.
            /// </summary>
            internal bool LabelsCapped { get; init; }
        }

        // Labels of up to this many bits are packed into one value (see ReducedSearch.Bits128). A search whose labels would need more is left to the count search.
        private const int PackedLabelBits = 128;
        // The first label search only keeps this many labels per Monster, and takes at most this many search steps. See ReducedSearch.Improve.
        private const int NarrowLabelsPerNode = 4;
        private const long NarrowSearchLimit = 2_000_000;
        // The label searches for a goal start with this many labels per Monster, and every next one keeps this many times more.
        private const int FirstLabelsPerNode = 4;
        private const int LabelsPerNodeFactor = 4;
        // The exact searches take turns. A turn of the first round is this many search steps, and every next round is this many times longer. See SolveWithLimit.
        private const long FirstSlice = 100_000;

        /// <summary>
        /// The longest turn that the label search gets while there is a count search to take over. A label search keeps every label that it makes until it is done,
        /// so the memory that a turn takes grows with the turn: about 1.3 megabytes for a million steps, which makes this a third of a gigabyte.
        /// A search that takes turns of this length and does not get done is an input that the label search cannot do, and one of a kind that was not seen in a quarter of a million
        /// inputs of the real games: it comes after more than half a minute of searching. From there on the count search, which needs no more memory as it goes on, searches alone.
        /// Without this a search without a limit that does not end takes memory until there is none left, in a browser too.
        /// </summary>
        private const long MaxLabelTurn = 1L << 28;
        private const int SliceFactor = 2;

        /// <summary>
        /// Given the GameData record, an inventory, a target monster and the current progress level,
        /// returns the shortest possible list of actions that the player would have to do to create the target monster, in the exact order that the player would have to do them.
        /// The actions are ordered such that SynthActions are done as early as possible. This is because scouting the same Monster gets harder in the game, the more copies of that Monster the player already has in their inventory.
        /// A Monster that the player owns goes into the first action that wants one of its kind (see PlanTree.ToActions).
        /// If the targetMonster is already in the inventory, returns an empty list.
        /// If the targetMonster cannot be created at the current progressLevel, also returns an empty list. (So does a target that would take more than MaxPlanLength actions.)
        /// An example of this: Metal King Slime cannot be made at the start of the game, as Metal Slimes cannot be scouted at progressLevel 0. However, Metal Slimes can be scouted at later progressLevels.
        ///
        /// The list is always the shortest possible one: this is SolveWithLimit without a search limit.
        /// Most inputs take well under a tenth of a millisecond. The slow ones take tenths of a second, and a very few more than a second: those have a large inventory
        /// in which many different Monsters are each wanted more often than the player owns them, and a plan of hundreds of actions.
        /// A caller that would rather have a good plan after a bounded amount of work than the shortest plan after an unknown amount can call SolveWithLimit.
        /// </summary>
        /// <param name="gameData">A record containing pre-computed data structures designed to make this Solve method fast.</param>
        /// <param name="inventory">Contains the monsters the player currently has. I.e. 2 King Slimes, 1 Slime, 3 Platypunks</param>
        /// <param name="targetMonster">Contains the monster the player wants to add to their inventory. I.e., Zoma</param>
        /// <param name="progressLevel">Contains an int between 0 and 34 inclusive, that represents the current progress level in the game.</param>
        /// <returns></returns>
        public static List<GameAction> Solve(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel)
        {
            return SolveWithLimit(gameData, inventory, targetMonster, progressLevel, long.MaxValue).Actions;
        }

        /// <summary>
        /// Does what Solve does, but stops searching after about searchLimit search steps, and also returns whether the list of actions is proven to be the shortest possible one.
        /// With a searchLimit of long.MaxValue the result is always the shortest possible list. With a lower limit it is the best list that was found, which usually is the shortest one too.
        ///
        /// Finding the shortest list is easy for most inputs. It gets hard when many different owned Monsters are each wanted more often than the player owns them,
        /// because then every way of dividing them over the plan has to be considered. The search limit bounds the time and memory spent on that.
        /// It counts steps of the search rather than time (a step is roughly ten nanoseconds on a desktop computer), so the same arguments always produce the same result. This is a pure function, like Solve.
        ///
        /// How it works:
        /// A plan is a tree. The target is the root, every Monster in the tree is either taken from the inventory (free), acquired (1 action), or synthesized (1 action plus its ingredients).
        /// 1. With an empty inventory every ingredient has to be made separately, so each Monster has one cheapest cost. Those are precomputed per progress level (SolverIndex.ScratchCosts).
        /// 2. The plan to beat, where the target can be made from scratch, is the from-scratch plan with the player's own Monsters taken out of it wherever the plan comes to one (the "preferred" plan of step 5).
        ///    Pretending that every owned Monster is available in unlimited supply gives a lower bound on the real cost. If the plan to beat costs no more than that, it is returned:
        ///    that is always so where the inventory cannot help.
        /// 3. Otherwise only the part of the synthesis graph where the inventory can matter is kept (ReducedSearch).
        ///    The lower bound is tightened by putting a price on the owned Monsters that are in short supply (ReducedSearch.TunePrices), and a greedy search looks for a better plan (ReducedSearch.Dive).
        /// 4. While the best plan costs more than the lower bound, searches close the gap. First a narrow label search (ReducedSearch.Improve), which is fast and usually finds the shortest plan, or one close to it.
        ///    Then two exact searches take turns, until one of them has proven which plan is the shortest:
        ///    - The label search (ReducedSearch.Improve again, keeping more and more labels until it leaves nothing out) looks for a plan of at most "goal" actions, where the goal starts at the lower bound:
        ///      a search that finds nothing proves that every plan costs more than the goal, and the first search that finds a plan has found the shortest one.
        ///      It is fast when few different owned Monsters are in short supply, and hopeless when dozens are.
        ///    - The count search (ReducedSearch.Branch) is a branch and bound on how often each recipe is used, with a linear program for its bounds, and with cuts for where that program
        ///      gets by on half a recipe. It hardly notices how many owned Monsters are in short supply, but it can take long over a small input that the label search finishes at once.
        ///    A turn is an amount of work that doubles every round, so together they take at most a few times as long as the faster one would have taken alone.
        ///    A better plan leaves less to search. If it rules out recipes of the reduced graph, the graph is built again without them and the searches start over on it. If not, they go on where they are.
        /// 5. If the preferred plan is as short as the best plan, then it is the plan that is returned. The actions of the plan are then put in order (PlanTree.ToActions).
        ///
        /// Steps 1 to 4 decide how long the list is, and step 5 which list of that length it is and in what order. Step 5 is there for a caller that solves again
        /// after the player has done the first action of the list, like the web app: the answer is then the rest of the list, in the same order, for every list
        /// that came out of the from-scratch plan. (Where the player's Monsters open up other ways to the target, the searches of steps 3 and 4 return the first shortest plan
        /// that they come across, and after an action that can be another plan of the same length.)
        ///
        /// What it does when an input is beyond it:
        /// The answer is never wrong about itself: a list that is not proven to be the shortest is not said to be. With a search limit, that is whatever list the search had when the limit came.
        /// Without one the search goes on until it has its proof, which for an inventory far larger than a player's can be longer than anyone waits (with five of each of 160 kinds of Monster,
        /// a plan of 3337 actions was still without its proof after two billion steps). It ends without a proof only where both searches are out of their depth at once.
        /// Each of these limits is there because an input that was beyond the Solver once got a wrong answer, or took the process down:
        /// - A plan has at most MaxPlanLength actions. A target that takes more is one that cannot be made.
        /// - The label search counts a cost that can be many times the length of a plan, and where that is more than it can hold, it says that it is not complete (LabelSearch.TooCostly).
        ///   Its turns also stop growing where its memory would (MaxLabelTurn). The count search then proves alone.
        /// - The count search is left out where its table would be too large (ReducedSearch.MaxCountNodes), and it can give up when its arithmetic breaks down.
        ///   The label search then proves alone, with labels as wide as it takes.
        /// - Nothing here follows a plan down by recursion, so a plan can be as deep as it is long (PlanTree.ExpandFromScratch).
        /// So a list without its proof, from a search without a limit, means that both searches were out of their depth at once. In the real games neither ever is:
        /// their longest plan from nothing has 4881 actions and is 19 Monsters deep, and the larger of them has 580 Monsters.
        /// </summary>
        /// <param name="gameData">A record containing pre-computed data structures designed to make this method fast.</param>
        /// <param name="inventory">Contains the monsters the player currently has. I.e. 2 King Slimes, 1 Slime, 3 Platypunks</param>
        /// <param name="targetMonster">Contains the monster the player wants to add to their inventory. I.e., Zoma</param>
        /// <param name="progressLevel">Contains an int between 0 and 34 inclusive, that represents the current progress level in the game.</param>
        /// <param name="searchLimit">The number of search steps after which the search gives up on proving that its best plan is the shortest. Not negative. long.MaxValue for no limit.</param>
        /// <returns></returns>
        public static Solution SolveWithLimit(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel, long searchLimit)
        {
            return SolveWithLimit(gameData, inventory, targetMonster, progressLevel, searchLimit, UnknownLength, ExactSearch.Both);
        }

        /// <summary>
        /// What to pass to SolveWithLimit as the known length by a caller that does not know it.
        /// </summary>
        public const int UnknownLength = -1;

        /// <summary>
        /// The most actions that a plan can have. A target that takes more counts as one that cannot be made, by Solve and by SolveWithLimit: there is no plan for it,
        /// and where this file says that no shorter plan exists, or none at all, plans that are longer than this are not what is meant.
        ///
        /// The searches work with costs in parts of an action that have to fit in an int, and this is how far that goes. It is far from any plan of the real games:
        /// the longest of those that starts from nothing has 4881 actions. What it is there for is a game that someone made up, in which a plan can have millions of actions:
        /// no answer is worth the memory that such a list takes, and an answer that cannot be right about it should not be given at all.
        /// </summary>
        public const int MaxPlanLength = ReducedSearch.MaxActions - 1;

        /// <summary>
        /// SolveWithLimit for a caller that already knows how many actions the shortest list has, but not the list itself.
        /// That is the case after the player has done the first action of a shortest list: what is left of it is a shortest list for the new inventory
        /// (a shorter way to finish would have made the whole list shorter), so the answer for that inventory has one action fewer.
        ///
        /// The result is the same list as without the known length. It only comes sooner: most of the work on a hard input is proving that no shorter list exists,
        /// and here the search stops as soon as it has a list of the known length. IsShortest is then true on the caller's word.
        /// So the length has to be right: with one that is too long, the result is a list of that length that claims to be the shortest. One that is too short changes nothing.
        /// </summary>
        /// <param name="gameData">A record containing pre-computed data structures designed to make this method fast.</param>
        /// <param name="inventory">Contains the monsters the player currently has. I.e. 2 King Slimes, 1 Slime, 3 Platypunks</param>
        /// <param name="targetMonster">Contains the monster the player wants to add to their inventory. I.e., Zoma</param>
        /// <param name="progressLevel">Contains an int between 0 and 34 inclusive, that represents the current progress level in the game.</param>
        /// <param name="searchLimit">The number of search steps after which the search gives up on proving that its best plan is the shortest. Not negative. long.MaxValue for no limit.</param>
        /// <param name="knownLength">The number of actions of the shortest list, or UnknownLength.</param>
        /// <returns></returns>
        public static Solution SolveWithLimit(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel, long searchLimit, int knownLength)
        {
            return SolveWithLimit(gameData, inventory, targetMonster, progressLevel, searchLimit, knownLength, ExactSearch.Both);
        }

        /// <summary>
        /// Which of its two exact searches SolveWithLimit uses. The result is a shortest plan with every choice. The choice only exists for the tests, which check each search on its own.
        /// </summary>
        internal enum ExactSearch
        {
            /// <summary>
            /// Both searches, taking turns. This is what Solve and SolveWithLimit do.
            /// </summary>
            Both,

            /// <summary>
            /// The label search only.
            /// </summary>
            Labels,

            /// <summary>
            /// The label search only, with all of its labels stored as arrays (see ReducedSearch.BitsWide).
            /// </summary>
            WideLabels,

            /// <summary>
            /// The count search only, and without the steps that look for a first plan before it.
            /// </summary>
            Counts,

            /// <summary>
            /// Like Counts, with what the count search otherwise does too rarely for a small input to see it happen (see ReducedSearch.CountSearch):
            /// every cut that it can make at the top of its search, kept whether it helps or not, and a new run at every dead end.
            /// </summary>
            Cuts,

            /// <summary>
            /// Both searches, as an input goes that the label search leaves to the count search (as it does one whose labels are too wide to be packed),
            /// where the count search then gives up after a few steps, the way it does when its arithmetic breaks down. Neither happens to a small input, and the two together next to never.
            /// Whatever the count search had got to by then has to hold, and the label search has to take over and finish alone, with labels as wide as it takes.
            /// </summary>
            BrokenCounts,
        }

        /// <summary>
        /// SolveWithLimit, with a choice of exact search that only the tests need. See ExactSearch.
        /// </summary>
        internal static Solution SolveWithLimit(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel, long searchLimit, ExactSearch exactSearch)
        {
            return SolveWithLimit(gameData, inventory, targetMonster, progressLevel, searchLimit, UnknownLength, exactSearch);
        }

        /// <summary>
        /// What every SolveWithLimit above comes down to.
        /// </summary>
        internal static Solution SolveWithLimit(GameData gameData, Dictionary<Monster, int> inventory, Monster targetMonster, int progressLevel, long searchLimit, int knownLength, ExactSearch exactSearch)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(inventory);
            ArgumentNullException.ThrowIfNull(targetMonster);
            ArgumentOutOfRangeException.ThrowIfNegative(searchLimit);

            SolverIndex index = gameData.SolverIndex;
            int monsterCount = index.MonsterCount;
            int target = targetMonster.ID;
            if (target < 0 || target >= monsterCount || index.AcquireKinds.Length == 0)
            {
                // Not a Monster of this game, or a game without a single location: nothing to plan with.
                return new Solution([], true);
            }
            int level = Math.Clamp(progressLevel, 0, index.AcquireKinds.Length - 1);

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
            if (knownLength < 0 || knownLength > MaxPlanLength)
            {
                // Not a length that a plan can have.
                knownLength = UnknownLength;
            }

            // Of the plans of one length, one is preferred to whatever the search comes up with: the from-scratch plan, with every Monster that the inventory holds taken from there
            // where the plan first comes to it. (With an inventory that cannot help, that is the from-scratch plan itself.)
            // This is what makes the Solver agree with itself as the player follows such a plan. Doing its first action leaves an inventory for which what is left of the plan
            // is again this plan: the Monster that the action added is on hand, and what it used up is gone, along with the part of the from-scratch plan that would have made it.
            // And what is left of a shortest plan is a shortest plan (a shorter way to finish would have made the whole plan shorter), so it is the one that is returned again.
            // Without this the search would be free to return any other plan of that length, and the steps would change under the player's hands.
            PlanTree? preferredPlan = null;
            int preferredCost = Unobtainable;
            if (scratchCosts[target] <= MaxPlanLength)
            {
                preferredPlan = new PlanTree(gameData, level);
                preferredPlan.ExpandFromScratch(preferredPlan.Add(target, PlanTree.NoParent), (int[])owned.Clone());
                preferredCost = preferredPlan.Cost;
                if (preferredCost == knownLength)
                {
                    // No plan is shorter, so this is the one that any search would end with.
                    return new Solution(preferredPlan.ToActions(), true);
                }
            }

            int[] relaxedCosts = index.ComputeRelaxedCosts(scratchCosts, owned);
            if (relaxedCosts[target] > MaxPlanLength)
            {
                // No plan, or none that is short enough to count as one (MaxPlanLength).
                return new Solution([], true);
            }

            // The preferred plan is the plan to beat: a search only has to look for plans that are shorter. It is never longer than the from-scratch plan,
            // and with Monsters of that plan in the inventory it is shorter, which leaves the searches less to look at.
            int bestCost = preferredCost;
            PlanTree? bestPlan = preferredPlan;
            List<GameAction>? bestActions = null;
            int lowerBound = relaxedCosts[target];
            bool labelsCapped = false;

            // Takes a plan that a search found for the best one. What the plan costs is the length of its list of actions, and that can be less than what the search took it for:
            // a search that is not exact can make a Monster out of a Monster of its own kind by a detour, and the list does without the detour, because it is put together from
            // what is on hand (PlanTree.ToActions). Left at the search's number, such a plan would be searched on from as if it were longer than it is,
            // and would not be known for what it is by a caller who knows the length.
            void Take(PlanTree plan, int cost)
            {
                List<GameAction> actions = plan.ToActions();
                bestPlan = plan;
                bestActions = actions;
                bestCost = Math.Min(cost, actions.Count);
            }

            // True as long as there is something to search for: a plan that is shorter than the best one so far may exist.
            // With a known length there is none once the best plan has that length. A search only ever replaces the best plan by a shorter one,
            // so stopping there returns the plan that the search would have returned after going on to prove that it is the shortest.
            bool Open() => lowerBound < bestCost && bestCost != knownLength;

            if (Open())
            {
                // What later searches take over from earlier ones: the owned Monsters that had to be counted (see ReducedSearch.Improve), and the prices (see ReducedSearch.TunePrices).
                bool[] trackedMonsters = new bool[monsterCount];
                int[] monsterPrices = new int[monsterCount];
                int packedBits = exactSearch == ExactSearch.WideLabels ? 0 : PackedLabelBits;
                bool useCounts = exactSearch is ExactSearch.Both or ExactSearch.Counts or ExactSearch.Cuts or ExactSearch.BrokenCounts;
                bool countsOnly = exactSearch is ExactSearch.Counts or ExactSearch.Cuts;
                long limitLeft = searchLimit;
                ReducedSearch search = new(gameData, level, owned, relaxedCosts, target, bestCost, packedBits, trackedMonsters, monsterPrices);

                // A turn of the count search, of at most maxWork search steps. Returns true if it found a better plan.
                // With throughTop, what the search does at its top is not cut short by the end of the turn, only by the search limit (see CountSearch.Run).
                bool CountTurn(long maxWork, bool throughTop)
                {
                    bool better = search.Branch(bestCost, Math.Min(limitLeft, maxWork), lowerBound, throughTop ? limitLeft : Math.Min(limitLeft, maxWork), exactSearch);
                    limitLeft -= Math.Min(limitLeft, search.Work);
                    // The count search's bound holds for the plans that cost less than the plan it set out to beat.
                    int countBound = (int)Math.Min(search.CountBound, bestCost);
                    if (better)
                    {
                        Take(search.BestPlan!, search.BestCost);
                    }
                    lowerBound = search.Complete ? bestCost : Math.Max(lowerBound, Math.Min(countBound, bestCost));
                    return better;
                }

                // Only the tests ask for this: the count search on its own, with no plan to start from. Its first turns are a single step long, which also checks that it goes on correctly from wherever a turn ends.
                for (long turn = 1; countsOnly && Open() && limitLeft > 0 && !search.CountFailed; turn = turn > long.MaxValue / 2 ? long.MaxValue : turn * 2)
                {
                    CountTurn(turn, false);
                }

                if (Open())
                {
                    lowerBound = Math.Max(lowerBound, search.TunePrices(bestCost, false));
                }
                if (Open())
                {
                    // A first plan, found greedily. If it costs exactly the lower bound, it is the shortest.
                    search.Dive(bestCost);
                    if (search.BestPlan != null)
                    {
                        Take(search.BestPlan, search.BestCost);
                    }
                }

                int builtFor = preferredCost;
                bool narrowed = false;
                int step = 1;
                long previousWork = 0;
                // What the two exact searches need to take turns (see below).
                long slice = FirstSlice;
                long turnLeft = slice;
                bool countTurn = false;
                bool labelsFit = true;
                bool labelsTooLong = false;
                int width = FirstLabelsPerNode;
                long goalWork = 0;
                while (Open() && limitLeft > 0)
                {
                    if (builtFor != bestCost)
                    {
                        // There is a better plan to beat than the one that the reduced graph was built for. If the graph for it is smaller, the searches start over on that one,
                        // and its prices give a bound that is at least as good. If it is the same graph, they go on where they are.
                        builtFor = bestCost;
                        if (search.Shrinks(bestCost))
                        {
                            search = new ReducedSearch(gameData, level, owned, relaxedCosts, target, bestCost, packedBits, trackedMonsters, monsterPrices);
                            lowerBound = Math.Max(lowerBound, search.TunePrices(bestCost, false));
                            width = FirstLabelsPerNode;
                            goalWork = 0;
                            continue;
                        }
                    }

                    // The label search leaves a search whose labels do not fit in a packed value to the count search (see PackedLabelBits), as long as there is a count search to leave it to.
                    bool counting = useCounts && !search.CountFailed;
                    int maxBits = !counting ? int.MaxValue : exactSearch == ExactSearch.BrokenCounts ? 0 : PackedLabelBits;
                    if (!narrowed)
                    {
                        // A narrow label search. It is fast, and usually finds a plan that is the shortest one, or close to it.
                        narrowed = true;
                        if (search.Improve(bestCost, NarrowLabelsPerNode, Math.Min(limitLeft, NarrowSearchLimit), lowerBound, maxBits))
                        {
                            Take(search.BestPlan!, search.BestCost);
                        }
                        limitLeft -= Math.Min(limitLeft, search.Work);
                        if (search.Complete)
                        {
                            // The search left nothing out after all.
                            lowerBound = bestCost;
                        }
                        labelsFit = search.LabelBits <= maxBits && !search.LabelsCapped;
                        continue;
                    }
                    if (!search.Tuned && (labelsFit || !counting))
                    {
                        // What is left is work for the exact searches, and how much work the label search has depends on the prices: the further their bound is below the cost that a search looks for,
                        // the more the search has to consider. So this is where it pays to tune them as well as possible. It can also raise the lower bound, which makes searches unnecessary.
                        lowerBound = Math.Max(lowerBound, search.TunePrices(bestCost, true));
                        continue;
                    }

                    // Two exact searches take turns: the label search and the count search. Each is fast where the other is slow, and it is hard to tell beforehand which one it will be.
                    // A turn is an amount of work, which doubles every round. So the total work is never much more than a few times that of the faster search.
                    if (counting && (countTurn || !labelsFit || labelsTooLong))
                    {
                        if (!CountTurn(slice, true))
                        {
                            // The turn is over. (A turn in which the count search finds a better plan is not: the search goes on from that plan, on this graph or on the smaller one that is built for it.)
                            countTurn = false;
                            slice = slice > long.MaxValue / SliceFactor ? long.MaxValue : slice * SliceFactor;
                            turnLeft = slice;
                        }
                        continue;
                    }

                    if (search.LabelsCapped)
                    {
                        // The label search cannot do this input, and there is no count search to leave it to. The best plan stays unproven.
                        // (Labels that were only too wide for a search that had a count search beside it are another matter: without one, the label search takes them as wide as they are.)
                        labelsCapped = true;
                        break;
                    }

                    // An exact label search for a plan of at most "goal" actions. The goal starts at the lower bound: a search for cheap plans only is a small search.
                    // A search that finds nothing raises the lower bound, and the first search that finds something has found the shortest plan.
                    if (bestCost == Unobtainable && lowerBound >= ReducedSearch.FarActions)
                    {
                        // The prices say that a plan, if there is one at all, is far longer than any plan that is likely to exist. Going up goal by goal would take long, so search without a goal.
                        step = ReducedSearch.MaxActions;
                    }
                    long goal = Math.Min((long)lowerBound + step - 1, (long)bestCost - 1);
                    int costToBeat = goal >= ReducedSearch.MaxActions ? bestCost : (int)goal + 1;
                    // The search for a goal starts narrow and gets wider, until it finds a plan or has left nothing out. A narrow search that fails is cheap next to the wide one that follows it,
                    // and a plan that exists is usually found long before the search is wide enough to be exact.
                    long budget = counting ? Math.Min(Math.Min(limitLeft, turnLeft), MaxLabelTurn) : limitLeft;
                    bool found = search.Improve(costToBeat, width, budget, lowerBound, maxBits);
                    bool complete = search.Complete;
                    bool stopped = search.Work >= budget;
                    labelsFit = search.LabelBits <= maxBits && !search.LabelsCapped;
                    // A label search that was given the longest turn there is and did not get done is not given another one (MaxLabelTurn).
                    labelsTooLong |= counting && stopped && budget >= MaxLabelTurn;
                    goalWork += search.Work;
                    limitLeft -= Math.Min(limitLeft, search.Work);
                    turnLeft -= Math.Min(turnLeft, search.Work);
                    if (found)
                    {
                        Take(search.BestPlan!, search.BestCost);
                    }
                    if (complete && found)
                    {
                        lowerBound = bestCost;
                    }
                    else if (complete)
                    {
                        // If the search did not have to leave out anything for costing too much, then there is no plan at any cost.
                        lowerBound = search.Pruned ? costToBeat : bestCost;
                        // Starting over is cheap as long as every goal is much more work than the one before. Where it is not, the goal goes up faster.
                        step = goalWork < 2 * previousWork ? Math.Min(step * 2, ReducedSearch.MaxActions) : Math.Max(1, step / 2);
                        previousWork = goalWork;
                    }
                    if (found || complete)
                    {
                        width = FirstLabelsPerNode;
                        goalWork = 0;
                    }
                    else if (!stopped && labelsFit)
                    {
                        // The search left something out, and not for lack of work: the next one keeps more labels.
                        width = width > int.MaxValue / LabelsPerNodeFactor ? int.MaxValue : width * LabelsPerNodeFactor;
                    }
                    if (counting && (turnLeft <= 0 || stopped))
                    {
                        // The turn is over. A search that it cut short runs again in the label search's next turn, which is longer.
                        countTurn = true;
                    }
                }
            }

            if (preferredPlan != null && preferredCost <= bestCost)
            {
                bestCost = preferredCost;
                bestPlan = preferredPlan;
                bestActions = null;
            }
            bool isShortest = lowerBound >= bestCost || bestCost == knownLength;
            return new Solution(bestActions ?? (bestPlan == null ? [] : bestPlan.ToActions()), isShortest) { LabelsCapped = labelsCapped };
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

            int[] usedIn = index.UsedIn;
            int[] groupEnds = index.UsedInGroupEnds;
            ushort[] groupResults = index.UsedInGroupResults;
            int[] ingredientStarts = index.SynthIngredientStarts;
            ushort[] ingredients = index.SynthIngredients;
            while (queue.TryDequeue(out int monster, out int cost))
            {
                if (cost != costs[monster])
                {
                    continue;
                }
                // The Syntheses that use the Monster, one result at a time. A result that is no dearer than this Monster plus the Synthesis itself cannot get cheaper by any of them,
                // and that is most results: all their Syntheses are skipped at once.
                int next = index.UsedInStarts[monster];
                for (int group = index.UsedInGroupStarts[monster]; group < index.UsedInGroupStarts[monster + 1]; group++)
                {
                    int end = groupEnds[group];
                    int result = groupResults[group];
                    for (int i = next; i < end && costs[result] > cost + 1; i++)
                    {
                        int synthId = usedIn[i];
                        long sum = 1;
                        for (int j = ingredientStarts[synthId]; j < ingredientStarts[synthId + 1]; j++)
                        {
                            sum += costs[ingredients[j]];
                        }
                        if (sum < costs[result])
                        {
                            costs[result] = (int)sum;
                            queue.Enqueue(result, (int)sum);
                        }
                    }
                    next = end;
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
            // The nodes that ExpandFromScratch has still to fill in. Empty between calls.
            private readonly Stack<int> open = new();

            public int Add(int monster, int parent)
            {
                monsters.Add(monster);
                parents.Add(parent);
                synths.Add(NoSynthesis);
                kinds.Add(Pending);
                return monsters.Count - 1;
            }

            /// <summary>
            /// The number of actions in the plan.
            /// </summary>
            public int Cost
            {
                get
                {
                    int cost = 0;
                    foreach (byte kind in kinds)
                    {
                        cost += kind is Acquired or Synthesized ? 1 : 0;
                    }
                    return cost;
                }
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
            public void ExpandFromScratch(int node) => ExpandFromScratch(node, null);

            /// <summary>
            /// Fills in the cheapest way to get the node's Monster without using the inventory, except that a Monster of which "left" still has one is taken from there.
            /// The tree is read from the top down and a Monster's ingredients in their order, so what is left goes to the places that the plan comes to first.
            ///
            /// Not by recursion, here or anywhere else that follows a plan down: a plan can be nearly as deep as it is long (a chain, in which every Monster is made from the one before it),
            /// and a stack only takes some thousands of calls. The process ends when it runs out, which nothing can catch.
            /// </summary>
            /// <param name="node"></param>
            /// <param name="left">How many of each Monster the inventory still has, by Monster ID, or null for none. What the plan takes is subtracted.</param>
            public void ExpandFromScratch(int node, int[]? left)
            {
                open.Push(node);
                while (open.Count > 0)
                {
                    node = open.Pop();
                    int monster = monsters[node];
                    if (left != null && left[monster] > 0)
                    {
                        left[monster]--;
                        TakeFromInventory(node);
                        continue;
                    }
                    int synthId = index.ScratchSynths[level][monster];
                    if (synthId == NoSynthesis)
                    {
                        Acquire(node);
                        continue;
                    }
                    Synthesize(node, synthId);
                    int firstChild = monsters.Count;
                    for (int i = index.SynthIngredientStarts[synthId]; i < index.SynthIngredientStarts[synthId + 1]; i++)
                    {
                        Add(index.SynthIngredients[i], node);
                    }
                    // Pushed last to first, so that the first ingredient and everything below it is read before the second.
                    for (int child = monsters.Count - 1; child >= firstChild; child--)
                    {
                        open.Push(child);
                    }
                }
            }

            /// <summary>
            /// Orders the plan's actions.
            ///
            /// One copy of a Monster is as good as another, so what matters about the plan here is only what it does and how often, not which copy the tree gives to which Synthesis.
            /// The order is worked out from three sets of numbers: the Monsters on hand (at first those that the plan takes from the inventory), the acquisitions that are left,
            /// and the Syntheses that are left.
            ///
            /// The Synthesis that can be done after the fewest acquisitions always goes next, right after those acquisitions, and it takes what is on hand before anything is acquired for it.
            /// So every Synthesis happens as early as the plan allows, nothing is acquired before the Synthesis that it is for, and a Monster that the player owns goes into
            /// the first Synthesis that wants one: it is never kept for a later one while a copy of it is acquired for an earlier one.
            /// Of the Syntheses that need equally few acquisitions, the one goes next that comes first when the rest of the plan is read from the target down (see FirstInPlan),
            /// which finishes one branch of the plan before the next one is started.
            ///
            /// Every choice follows from those numbers as they are at that moment, and from nothing else. So the order agrees with itself:
            /// once the first action is done, the rest of the list is the list for the rest of the plan.
            /// </summary>
            public List<GameAction> ToActions()
            {
                List<GameAction> actions = [];
                int target = monsters[0];
                if (kinds[0] != Synthesized)
                {
                    if (kinds[0] == Acquired)
                    {
                        actions.Add(NewAcquireAction(target));
                    }
                    return actions;
                }

                int monsterCount = index.MonsterCount;
                int[] onHand = new int[monsterCount];
                int[] toAcquire = new int[monsterCount];
                Dictionary<int, int> synthCounts = [];
                for (int node = 0; node < monsters.Count; node++)
                {
                    switch (kinds[node])
                    {
                        case FromInventory:
                            onHand[monsters[node]]++;
                            break;
                        case Acquired:
                            toAcquire[monsters[node]]++;
                            break;
                        case Synthesized:
                            synthCounts[synths[node]] = synthCounts.GetValueOrDefault(synths[node]) + 1;
                            break;
                        default:
                            break;
                    }
                }

                // The plan's Syntheses, each one once, sorted by the Monster that they make, and how often each is left to do.
                int[] planSynths = new int[synthCounts.Count];
                synthCounts.Keys.CopyTo(planSynths, 0);
                Array.Sort(planSynths, (a, b) => index.SynthResults[a] != index.SynthResults[b] ? index.SynthResults[a].CompareTo(index.SynthResults[b]) : a.CompareTo(b));
                int[] left = new int[planSynths.Length];
                // The Syntheses that make a Monster are makerStarts[monster] to makerStarts[monster + 1] of planSynths.
                int[] makerStarts = new int[monsterCount + 1];
                for (int i = 0; i < planSynths.Length; i++)
                {
                    left[i] = synthCounts[planSynths[i]];
                    makerStarts[index.SynthResults[planSynths[i]] + 1]++;
                }
                for (int monster = 0; monster < monsterCount; monster++)
                {
                    makerStarts[monster + 1] += makerStarts[monster];
                }

                int[] missing = new int[planSynths.Length];
                bool[] tied = new bool[planSynths.Length];
                PlanReader reader = new(index, target, planSynths, makerStarts);
                while (onHand[target] == 0)
                {
                    int fewest = int.MaxValue;
                    for (int i = 0; i < planSynths.Length; i++)
                    {
                        missing[i] = left[i] > 0 ? Missing(planSynths[i], onHand, toAcquire) : NotPossible;
                        if (missing[i] != NotPossible && missing[i] < fewest)
                        {
                            fewest = missing[i];
                        }
                    }
                    int next = -1;
                    int ties = 0;
                    for (int i = 0; i < planSynths.Length; i++)
                    {
                        tied[i] = missing[i] == fewest;
                        if (tied[i])
                        {
                            ties++;
                            next = next < 0 ? i : next;
                        }
                    }
                    if (ties == 0)
                    {
                        // A tree that the searches build always has a Synthesis that can be done, until its target is made (see FirstInPlan). This is for a tree that is not one of those.
                        break;
                    }
                    if (ties > 1)
                    {
                        int first = reader.FirstInPlan(onHand, toAcquire, left, tied);
                        next = first < 0 ? next : first;
                    }

                    int synthId = planSynths[next];
                    for (int i = index.SynthIngredientStarts[synthId]; i < index.SynthIngredientStarts[synthId + 1]; i++)
                    {
                        int monster = index.SynthIngredients[i];
                        if (onHand[monster] > 0)
                        {
                            onHand[monster]--;
                        }
                        else
                        {
                            toAcquire[monster]--;
                            actions.Add(NewAcquireAction(monster));
                        }
                    }
                    actions.Add(new SynthAction(gameData.SynthIdToSynth[synthId]));
                    left[next]--;
                    onHand[index.SynthResults[synthId]]++;
                }
                return actions;
            }

            private const int NotPossible = -1;

            /// <summary>
            /// The number of acquisitions that a Synthesis needs before it can be done: one for every ingredient that is not on hand.
            /// NotPossible if the plan has no acquisition left for such an ingredient, which means that it has to be synthesized first.
            /// </summary>
            private int Missing(int synthId, int[] onHand, int[] toAcquire)
            {
                int missing = 0;
                int end = index.SynthIngredientStarts[synthId + 1];
                // The ingredients are in ascending order, so the copies of one Monster follow each other.
                for (int i = index.SynthIngredientStarts[synthId]; i < end;)
                {
                    int monster = index.SynthIngredients[i];
                    int needed = 1;
                    while (i + needed < end && index.SynthIngredients[i + needed] == monster)
                    {
                        needed++;
                    }
                    int toGet = needed - onHand[monster];
                    if (toGet > 0)
                    {
                        if (toAcquire[monster] < toGet)
                        {
                            return NotPossible;
                        }
                        missing += toGet;
                    }
                    i += needed;
                }
                return missing;
            }

            /// <summary>
            /// Reads what is left of a plan as a tree again, from the target down: a Monster is taken from what is on hand if there is one, else acquired if the plan has an acquisition
            /// of it left, and else made by a Synthesis of the plan that makes it (the one with the lowest ID that is left), whose ingredients are read the same way, in their order.
            /// What is on hand goes to the places that come first in this reading, so the reading skips what is already done and comes to the unfinished parts of the plan
            /// in the order in which a player who works on one thing at a time would get to them.
            ///
            /// The numbers always add up: every Monster that a Synthesis of the plan wants is on hand, acquired, or made by another Synthesis of the plan, exactly as often as it is wanted.
            /// That holds for the tree that the plan came from, and doing any Synthesis of the plan keeps it true. So the reading never comes to a Monster that it cannot get,
            /// and as long as the target is not on hand, the deepest Synthesis in it is one whose ingredients are all on hand or acquired: there is always a Synthesis that can be done next.
            /// </summary>
            private sealed class PlanReader(SolverIndex index, int target, int[] planSynths, int[] makerStarts)
            {
                private readonly int[] onHand = new int[index.MonsterCount];
                private readonly int[] toAcquire = new int[index.MonsterCount];
                private readonly int[] left = new int[planSynths.Length];
                private readonly Stack<int> open = new();

                /// <summary>
                /// The first Synthesis in the reading that is one of the wanted ones, as a position in planSynths, or -1 if the reading has none of them.
                /// </summary>
                /// <param name="onHandNow">How many of each Monster are on hand.</param>
                /// <param name="toAcquireNow">How many acquisitions of each Monster the plan has left.</param>
                /// <param name="leftNow">How often each of the plan's Syntheses is left to do.</param>
                /// <param name="wanted">The Syntheses to look for.</param>
                public int FirstInPlan(int[] onHandNow, int[] toAcquireNow, int[] leftNow, bool[] wanted)
                {
                    onHandNow.CopyTo(onHand, 0);
                    toAcquireNow.CopyTo(toAcquire, 0);
                    leftNow.CopyTo(left, 0);
                    open.Clear();
                    open.Push(target);
                    while (open.Count > 0)
                    {
                        int monster = open.Pop();
                        if (onHand[monster] > 0)
                        {
                            onHand[monster]--;
                            continue;
                        }
                        if (toAcquire[monster] > 0)
                        {
                            toAcquire[monster]--;
                            continue;
                        }
                        int maker = makerStarts[monster];
                        while (maker < makerStarts[monster + 1] && left[maker] == 0)
                        {
                            maker++;
                        }
                        if (maker == makerStarts[monster + 1])
                        {
                            continue;
                        }
                        if (wanted[maker])
                        {
                            return maker;
                        }
                        left[maker]--;
                        int synthId = planSynths[maker];
                        // Pushed last to first, so that the first ingredient is read first.
                        for (int i = index.SynthIngredientStarts[synthId + 1] - 1; i >= index.SynthIngredientStarts[synthId]; i--)
                        {
                            open.Push(index.SynthIngredients[i]);
                        }
                    }
                    return -1;
                }
            }

            private AcquireAction NewAcquireAction(int monster) =>
                new(gameData.MonsterIdToMonster[monster], ToAcquireType(index.AcquireKinds[level][monster]));
        }

        /// <summary>
        /// The search for plans that use the inventory. It works on a reduced copy of the synthesis graph that only holds what the inventory can influence:
        /// - A node is a Monster that is cheaper to get with the inventory than without it ("reducible"). Every other Monster always costs its from-scratch cost, and is folded into the recipes as a fixed cost.
        /// - A recipe is a Synthesis reduced to its reducible ingredients. Syntheses of the same Monster with the same reducible ingredients only differ in fixed cost, so only the cheapest is kept.
        ///   This collapses the hundreds of interchangeable family * family Syntheses into a handful of recipes.
        /// - Recipes that cannot be part of a plan cheaper than the cost to beat are left out.
        ///
        /// It has four parts:
        /// - TunePrices computes a lower bound on the cost of any plan.
        /// - Dive finds a first plan greedily. It keeps a multiset of goals (Monsters that still have to be made) and the remaining inventory, and repeatedly takes a goal and picks the most promising way to make it.
        ///   Two rules need no choice, because following them never makes a plan worse: an ingredient that is still in the inventory is taken from it, and an ingredient that can be acquired is acquired.
        /// - Improve finds better plans, and the best plan, with a label search (LabelSearch).
        /// - Branch does the same with a count search (CountSearch), which is the faster of the two when many different owned Monsters are in short supply.
        ///
        /// Costs in this class are scaled by Scale, so that prices can be fractions of an action.
        /// </summary>
        private sealed class ReducedSearch
        {
            private const int Scale = 1 << 12;
            // Costs at or above this (about 262000 actions) are treated as impossible. This keeps all sums far from overflowing.
            private const int Infinite = int.MaxValue / 2;
            public const int MaxActions = Infinite / Scale;
            private const int OptionScratch = -1;
            private const int OptionSource = -2;
            private const int OptionAcquire = -3;
            private const int OptionNone = -4;
            private const int MaxIngredients = 4;
            // The most Monsters that a reduced graph can have for the count search to work on it. That search keeps a table of the square of that number (CountProgram's inverse),
            // which is 3 megabytes for the 580 Monsters of the larger of the real games, 32 megabytes here, and 7 gigabytes for a made up game of 30000.
            // A graph that is larger is left to the label search, as if the count search had given up (CountFailed).
            private const int MaxCountNodes = 2048;
            private const int TakeBits = 0;
            private const int AcquireBits = 1;
            private const int GoalBits = 2;
            private const int CostCacheLimit = 4096;
            private const int MaxDiveSteps = 2000;
            private const int DiveStepsPerNode = 8;
            private const int MaxDiveRelaxations = 256;
            // No plan of at most MaxActions actions has more leaves than this, so owning more of a Monster than this makes no difference.
            private const int MaxUses = (3 * MaxActions) + 1;
            private const int NotComputed = int.MinValue;
            private const int DropImpossible = -1;
            private const int DropToScratch = -2;
            private const int MaxTuningIterations = 400;
            private const long NoSolution = long.MinValue;
            // How many steps in a row may fail to raise the bound before the tuning gives up on a level: in the quick tuning, in the thorough tuning, and in the thorough tuning once its steps are shorter.
            private const int QuickPatience = 8;
            private const int ThoroughPatience = 24;
            private const int LadderPatience = 8;
            // How often the thorough tuning halves its steps before it gives up on a level.
            private const int LadderSteps = 3;
            private const int RecoveryStreak = 3;
            private const double Deflection = 1.5;
            // A bound this close below a level counts as at the level, and one this close counts if the steps no longer get it closer.
            private const int LevelTolerance = Scale / 512;
            private const int CloseTolerance = Scale / 64;
            /// <summary>
            /// Where there is no plan to beat, the prices are not tuned further than a bound of this many actions.
            /// </summary>
            public const int FarActions = 4096;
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

            // Lookups for the label search, made when they are first needed. See DropTarget.
            private readonly int packedBits;
            private readonly bool[] trackedMonsters;
            private readonly int[] monsterPrices;
            private Dictionary<(int Result, ulong Key), int>? recipeIndex;
            private int[]? dropTargets;

            // Prices. An owned Monster costs its price per use in the lower bound, and the bound is refunded price * remaining. See TunePrices.
            private readonly int[] prices;

            // The lower bound that the prices give, scaled, or NoSolution before the first tuning.
            private long priceBound = NoSolution;
            private readonly long[] excess;

            // Scratch space for Relax, and the nodes in the order in which the last Relax finalized them.
            private readonly PriorityQueue<int, int> queue = new();
            private readonly bool[] finalized;
            private readonly int[] finalOrder;
            private int finalCount;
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
            private bool tookLast;
            private int diveRelaxations;

            // True if the cost to beat kept a Synthesis out of the graph.
            private readonly bool costPruned;

            // The most that any plan through a recipe of the graph is certain to cost at least, over all recipes: see Shrinks.
            private readonly long tightest;

            /// <summary>
            /// True if a graph that is built for this cost to beat would be smaller than this one, which was built for a higher one.
            /// A recipe is left out of a graph if no plan through it can cost less than the cost to beat. Every recipe here is one that a plan of less than "tightest" + 1 actions could go through,
            /// so for a cost to beat above that nothing more is left out: the graph would be built the same way, step for step.
            /// </summary>
            public bool Shrinks(int costToBeat) => costToBeat <= tightest;


            public long Work { get; private set; }

            /// <summary>
            /// True once a label search has left out a plan for costing more than a label can hold (LabelSearch.TooCostly). From then on the label search cannot prove anything for this input.
            /// </summary>
            public bool LabelsCapped { get; private set; }

            /// <summary>
            /// The number of bits that the labels of the last label search needed. See SlotLayout.
            /// </summary>
            public int LabelBits { get; private set; }
            private bool[]? tracked;
            public bool Complete { get; private set; }
            public bool Pruned { get; private set; }
            /// <summary>
            /// True once more tuning cannot be expected to raise the bound of the prices. See TunePrices.
            /// </summary>
            public bool Tuned { get; private set; }
            public int BestCost { get; private set; }
            public PlanTree? BestPlan { get; private set; }

            /// <summary>
            /// Builds the reduced graph for plans that cost less than costToBeat actions.
            /// Nodes are discovered from the target downwards, in order of "context": the least that the rest of a plan around that node can cost.
            /// </summary>
            public ReducedSearch(GameData gameData, int level, int[] owned, int[] relaxedCosts, int target, int costToBeat, int packedBits, bool[] trackedMonsters, int[] monsterPrices)
            {
                this.packedBits = packedBits;
                this.trackedMonsters = trackedMonsters;
                this.monsterPrices = monsterPrices;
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
                List<(int Synth, int Fixed, int Lower)> candidates = [];
                List<(int Synth, int WaitsFor)> survivors = [];
                bool anyPruned = false;
                // Per Monster: the number of the node that is being expanded, if one of its cheapest partners from scratch is cheaper still with the inventory.
                int[] cheaperTies = new int[index.MonsterCount];
                ushort[] partnerLimits = index.GetPartnerLimits(level);
                int[] producedBy = index.ProducedBy;
                int[] ingredientStartsOfSynths = index.SynthIngredientStarts;
                ushort[] ingredientsOfSynths = index.SynthIngredients;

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
                        survivors.Clear();
                        int stamp = node + 1;
                        int firstSynth = index.ProducedByStarts[monster];
                        int endSynth = index.ProducedByStarts[monster + 1];

                        // Adds a Synthesis of this Monster to the candidates. Of the Syntheses with the same reducible ingredients the one with the lowest fixed cost stays, and of those the first.
                        void Consider(int synthId)
                        {
                            int firstIngredient = ingredientStartsOfSynths[synthId];
                            int endIngredient = ingredientStartsOfSynths[synthId + 1];
                            Span<int> reducible = stackalloc int[MaxIngredients];
                            long lower = 1;
                            long fixedCost = 1;
                            int count = 0;
                            for (int j = firstIngredient; j < endIngredient; j++)
                            {
                                int ingredient = ingredientsOfSynths[j];
                                int relaxed = relaxedCosts[ingredient];
                                if (relaxed == Unobtainable || ingredient == target)
                                {
                                    // A Synthesis that takes the target is never part of a shortest plan: by then the player has the target, and the plan could have ended there.
                                    // Left in, it would give the searches plans that make the target on the way to the target, whose list of actions ends where the first one is made:
                                    // a plan that is shorter than the search thinks.
                                    return;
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
                            if (count == 0 || lower >= MaxActions)
                            {
                                return;
                            }
                            if (costToBeat != Unobtainable && context + lower >= costToBeat)
                            {
                                anyPruned = true;
                                return;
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

                        // The 2 ingredient Syntheses, which are most of them: a Monster that any two members of two families make has hundreds. Nearly all of them can be left out.
                        //
                        // Take one out of X and Y. X is not owned, so it has to be made, which costs at least its relaxed cost. If Y can also be combined with a Monster
                        // that costs no more than that from scratch, the Synthesis with that Monster is always at least as good: this one can never be the better choice.
                        // The partner of Y to compare with is its best one: the cheapest from scratch, of those the one that is cheapest with the inventory, and of those the one with the lowest ID.
                        // How X compares to the cheapest partners from scratch is known beforehand (SolverIndexUtils.ComputePartnerLimits). Only one case depends on the inventory:
                        // X is one of those partners, and the inventory does not make it cheaper. Then it is the best partner, and the Synthesis stays, only if it has the lowest ID of them
                        // and the inventory makes none of the others cheaper. Whether it does shows as the other Syntheses with Y come by, so those Syntheses wait until the end.
                        int at = firstSynth;
                        for (; at < endSynth; at++)
                        {
                            int synthId = producedBy[at];
                            int position = ingredientStartsOfSynths[synthId];
                            if (ingredientStartsOfSynths[synthId + 1] - position != 2)
                            {
                                // The grandparent Syntheses of a Monster come after its 2 ingredient ones.
                                break;
                            }
                            int x = ingredientsOfSynths[position];
                            int y = ingredientsOfSynths[position + 1];
                            int relaxedX = relaxedCosts[x];
                            int relaxedY = relaxedCosts[y];
                            if (relaxedX == Unobtainable || relaxedY == Unobtainable || x == target || y == target)
                            {
                                continue;
                            }
                            bool reducibleX = relaxedX < scratchCosts[x];
                            bool reducibleY = relaxedY < scratchCosts[y];
                            int limitX = partnerLimits[position];
                            int limitY = partnerLimits[position + 1];
                            if (reducibleX && (limitX & PartnerTied) != 0)
                            {
                                cheaperTies[y] = stamp;
                            }
                            if (reducibleY && (limitY & PartnerTied) != 0)
                            {
                                cheaperTies[x] = stamp;
                            }
                            if ((!reducibleX && !reducibleY) || 1L + relaxedX + relaxedY >= MaxActions)
                            {
                                continue;
                            }
                            int waitsFor = -1;
                            if (owned[x] == 0)
                            {
                                if ((limitX & PartnerTied) == 0)
                                {
                                    int cost = limitX >> PartnerCostShift;
                                    if (cost < PartnerCostCap && cost <= relaxedX)
                                    {
                                        continue;
                                    }
                                }
                                else if (!reducibleX)
                                {
                                    if ((limitX & PartnerFirstTied) == 0)
                                    {
                                        continue;
                                    }
                                    waitsFor = y;
                                }
                            }
                            if (owned[y] == 0)
                            {
                                if ((limitY & PartnerTied) == 0)
                                {
                                    int cost = limitY >> PartnerCostShift;
                                    if (cost < PartnerCostCap && cost <= relaxedY)
                                    {
                                        continue;
                                    }
                                }
                                else if (!reducibleY)
                                {
                                    if ((limitY & PartnerFirstTied) == 0)
                                    {
                                        continue;
                                    }
                                    waitsFor = x;
                                }
                            }
                            survivors.Add((synthId, waitsFor));
                        }
                        foreach ((int synthId, int waitsFor) in survivors)
                        {
                            if (waitsFor < 0 || cheaperTies[waitsFor] != stamp)
                            {
                                Consider(synthId);
                            }
                        }
                        for (; at < endSynth; at++)
                        {
                            Consider(producedBy[at]);
                        }

                        foreach ((int synthId, int fixedCost, int lower) in candidates)
                        {
                            tightest = Math.Max(tightest, (long)context + lower);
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

                costPruned = anyPruned;
                nodeCount = monsters.Count;
                CountFailed = nodeCount > MaxCountNodes;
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
                    nodeOwned[node] = Math.Min(owned[monster], MaxUses);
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
                excess = new long[nodeCount];
                finalized = new bool[nodeCount];
                finalOrder = new int[nodeCount];
                sources = new int[nodeCount];
                trialCosts = new int[nodeCount];
                trialOptions = new int[nodeCount];
                remaining = new int[nodeCount];
                goals = new int[nodeCount];
                usedUp = new ulong[(nodeCount + 63) / 64];
                BestCost = costToBeat;
            }

            // True if the last Relax came to a recipe that costs more than a cost can hold (Infinite), and took it for one that cannot be used.
            private bool relaxOverflowed;
            // True if the last label search was not run because the prices are too high for it (LabelSearch.PricesTooHigh).
            private bool pricesTooHigh;

            /// <summary>
            /// Computes the cheapest cost of every node when each node's inventory source costs sources[node] per use, in unlimited supply (Infinite if it has none).
            /// Nodes are finalized cheapest first. A recipe is priced once all of its ingredients are final.
            /// </summary>
            private void Relax(int[] nodeSources, int[] nodeCosts, int[] nodeOptions)
            {
                queue.Clear();
                Array.Clear(finalized);
                finalCount = 0;
                relaxOverflowed = false;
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
                    finalOrder[finalCount++] = node;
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
                            relaxOverflowed |= ready;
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

            public int TunePrices(int costToBeat, bool thorough)
            {
                if (priceBound == NoSolution)
                {
                    // The prices of an earlier search for the same target are a good place to start from.
                    for (int node = 0; node < nodeCount; node++)
                    {
                        prices[node] = nodeOwned[node] > 0 ? monsterPrices[nodeMonsters[node]] : 0;
                    }
                }
                long target = costToBeat == Unobtainable ? (long)FarActions * Scale : (long)costToBeat * Scale;
                long best = ClimbPrices(target, thorough, out bool settled, out int iterations);
                Tuned = settled;
                if (best == NoSolution)
                {
                    // Not even the relaxed problem has a solution in this graph.
                    return Unobtainable;
                }
                priceBound = best;
                for (int node = 0; node < nodeCount; node++)
                {
                    if (nodeOwned[node] > 0)
                    {
                        monsterPrices[nodeMonsters[node]] = prices[node];
                    }
                }
                return ToActions(best);
            }

            /// <summary>
            /// The lower bound that the current prices give, scaled, or NoSolution if no solution is cheap enough to be represented.
            /// Also fills in, for every owned node, its excess: how often the bound's own solution takes it from the inventory, minus how many the player owns.
            /// The norm is the sum of the squares of the excesses that matter: a negative excess only matters while there is a price left to lower.
            /// A norm of 0 means that the bound's own solution is a real plan, and that the bound is its cost: no prices can do better.
            /// </summary>
            private long EvaluatePrices(out double norm)
            {
                norm = double.PositiveInfinity;
                long value = 0;
                for (int node = 0; node < nodeCount; node++)
                {
                    sources[node] = nodeOwned[node] > 0 ? prices[node] : Infinite;
                    value -= (long)prices[node] * nodeOwned[node];
                }
                Relax(sources, trialCosts, trialOptions);
                if (trialCosts[Root] >= Infinite)
                {
                    return NoSolution;
                }
                value += trialCosts[Root];

                // Count how often the solution uses each node. A node costs more than its ingredients, so it was finalized after them: the reverse of that order is top down.
                norm = 0;
                Array.Clear(excess);
                excess[Root] = 1;
                for (int i = finalCount - 1; i >= 0; i--)
                {
                    int node = finalOrder[i];
                    int option = trialOptions[node];
                    long uses = excess[node];
                    if (option >= 0 && uses > 0)
                    {
                        for (int j = recipeIngredientStarts[option]; j < recipeIngredientStarts[option + 1]; j++)
                        {
                            excess[recipeIngredients[j]] += uses;
                        }
                    }
                    if (nodeOwned[node] > 0)
                    {
                        excess[node] = (option == OptionSource ? uses : 0) - nodeOwned[node];
                        if (excess[node] > 0 || prices[node] > 0)
                        {
                            norm += (double)excess[node] * excess[node];
                        }
                    }
                    else
                    {
                        excess[node] = 0;
                    }
                }
                return value;
            }

            /// <summary>
            /// Raises the bound of the prices, starting from the current prices, and leaves the best prices that it found. Returns their bound, scaled, or NoSolution if the graph has no solution at all.
            /// It stops when the bound rules out every plan that costs less than the target, or when it stops making progress. Settled is true if more of the same cannot be expected to help.
            ///
            /// The bound is a concave function of the prices, and the excesses are a direction in which it goes up (a subgradient). A step in that direction is sized to reach a level:
            /// a value that the bound is hoped to have somewhere (a Polyak step). Each direction also keeps a part of the one before it, which stops the steps from going back and forth (Camerini, Fratta and Maffioli).
            /// The levels are whole numbers of actions, because those are what matters: the cost of a plan is a whole number, and the bound usually has one as its highest value.
            /// The level is the next whole number above the best bound so far, and further away while the levels are reached quickly.
            /// A level that the bound cannot reach shows as steps that stop raising the bound. The quick tuning stops there. The thorough tuning waits longer, and then tries shorter steps,
            /// which get close to the highest value of the bound when that is not a whole number.
            /// </summary>
            private long ClimbPrices(long target, bool thorough, out bool settled, out int iterations)
            {
                int firstPatience = thorough ? ThoroughPatience : QuickPatience;
                int ladderPatience = LadderPatience;
                int ladderSteps = thorough ? LadderSteps : 0;
                settled = true;
                iterations = 1;
                long value = EvaluatePrices(out double norm);
                if (value == NoSolution)
                {
                    // Prices can be so high that no solution is cheap enough to be represented. Without prices that only happens if there is no solution.
                    Array.Clear(prices);
                    iterations++;
                    value = EvaluatePrices(out norm);
                    if (value == NoSolution)
                    {
                        return NoSolution;
                    }
                }

                int[] bestPrices = (int[])prices.Clone();
                long[] bestExcess = (long[])excess.Clone();
                double[] direction = new double[nodeCount];
                double bestNorm = norm;
                long best = value;
                long delta = Scale;
                long start = best;
                long level = Math.Min((((best + LevelTolerance) / Scale) * Scale) + delta, target);
                double relaxation = 1;
                double directionNorm = 0;
                int halvings = 0;
                int since = 0;
                int streak = 0;
                int atLevel = 0;
                bool doubling = true;

                void Restore()
                {
                    Array.Copy(bestPrices, prices, nodeCount);
                    Array.Copy(bestExcess, excess, nodeCount);
                    Array.Clear(direction);
                    directionNorm = 0;
                    norm = bestNorm;
                    value = best;
                }

                // A bound above target - Scale rounds up to the target: it rules out every plan that costs less.
                while (iterations < MaxTuningIterations && norm > 0 && best <= target - Scale)
                {
                    // The direction: the excesses, plus a part of the previous direction if the two point away from each other.
                    double dot = 0;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        if (nodeOwned[node] > 0 && (excess[node] > 0 || prices[node] > 0))
                        {
                            dot += excess[node] * direction[node];
                        }
                    }
                    double keep = directionNorm > 0 && dot < 0 ? -Deflection * dot / directionNorm : 0;
                    directionNorm = 0;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        if (nodeOwned[node] > 0)
                        {
                            bool active = excess[node] > 0 || prices[node] > 0;
                            direction[node] = (active ? excess[node] : 0) + (keep * direction[node]);
                            if (!active && direction[node] < 0)
                            {
                                // A price of 0 cannot go down.
                                direction[node] = 0;
                            }
                            directionNorm += direction[node] * direction[node];
                        }
                    }

                    bool moved = false;
                    if (directionNorm > 0)
                    {
                        double step = relaxation * (level - value) / directionNorm;
                        for (int node = 0; node < nodeCount; node++)
                        {
                            if (nodeOwned[node] > 0)
                            {
                                int price = (int)Math.Clamp(Math.Round(prices[node] + (step * direction[node])), 0, Infinite - 1);
                                moved |= price != prices[node];
                                prices[node] = price;
                            }
                        }
                    }

                    bool improved = false;
                    bool failed = false;
                    if (moved)
                    {
                        iterations++;
                        atLevel++;
                        value = EvaluatePrices(out norm);
                        failed = value == NoSolution;
                        if (value > best)
                        {
                            best = value;
                            bestNorm = norm;
                            Array.Copy(prices, bestPrices, nodeCount);
                            Array.Copy(excess, bestExcess, nodeCount);
                            improved = true;
                            since = 0;
                            if (++streak >= RecoveryStreak && halvings > 0)
                            {
                                // Shorter steps were needed for a moment only.
                                relaxation *= 2;
                                halvings--;
                                streak = 0;
                            }
                        }
                        else
                        {
                            streak = 0;
                        }
                    }

                    // A level counts as reached when the best bound is at it, or close to it with steps that no longer help,
                    // and a far level already at half the way: nobody needs the exact prices of an in-between level.
                    bool stalled = !improved && (failed || !moved || ++since >= (halvings > 0 ? ladderPatience : firstPatience));
                    bool close = level - best <= CloseTolerance;
                    bool reached = best >= level - LevelTolerance || (stalled && close) || (delta > Scale && best >= start + ((level - start) / 2));
                    if (reached)
                    {
                        if (doubling && atLevel <= 3 && delta < target)
                        {
                            delta *= 2;
                        }
                        level = Math.Min((((best + (close ? CloseTolerance : LevelTolerance)) / Scale) * Scale) + delta, target);
                        start = best;
                        relaxation = 1;
                        halvings = 0;
                        since = 0;
                        streak = 0;
                        atLevel = 0;
                        if (stalled)
                        {
                            Restore();
                        }
                        continue;
                    }
                    if (stalled)
                    {
                        since = 0;
                        doubling = false;
                        if (delta > Scale)
                        {
                            // The level was too far away. Try a nearer one.
                            delta = Math.Max(Scale, delta / 2);
                            level = Math.Min((((best + LevelTolerance) / Scale) * Scale) + delta, target);
                            start = best;
                            relaxation = 1;
                            halvings = 0;
                            atLevel = 0;
                        }
                        else if (halvings < ladderSteps)
                        {
                            relaxation /= 2;
                            halvings++;
                        }
                        else
                        {
                            break;
                        }
                        Restore();
                    }
                }

                Array.Copy(bestPrices, prices, nodeCount);
                // Where the quick tuning gave up, the thorough tuning may still get further.
                settled = thorough || bestNorm == 0 || best > target - Scale;
                return best;
            }

            private static int ToActions(long scaled) => scaled <= 0 ? 0 : (int)((scaled + Scale - 1) / Scale);

            /// <summary>
            /// Looks for a good plan that costs less than costToBeat actions, quickly: a depth first search that always tries the most promising option first, and stops at the first plan it completes.
            /// It gives up after a fixed number of steps, or of updates of the costs (which are what takes the time in a large graph).
            /// Whatever it finds is only used as the cost to beat, so it does not have to be optimal, or even find anything.
            /// </summary>
            public void Dive(int costToBeat)
            {
                // Where there is no plan to beat, a plan still has to be short enough to be one (MaxPlanLength).
                BestCost = Math.Min(costToBeat, MaxActions);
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
                diveRelaxations = 0;
                bool done = Enter(depth);
                while (depth >= 0 && !done && steps-- > 0 && diveRelaxations <= MaxDiveRelaxations)
                {
                    Frame frame = frames[depth];
                    if (NextOption(frame, out long bound, out int option) && ToActions(bound) < BestCost)
                    {
                        // Options come in order, so the first one that cannot beat the cost to beat ends the frame.
                        frame.Next++;
                        frame.Applied = option;
                        frame.Kinds = Apply(frame.Goal, frame.Applied, true);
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
                    diveRelaxations++;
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
            /// If that takes the last of an owned Monster, tookLast is set, and the costs of all Monsters are brought up to date if refresh is set.
            /// </summary>
            private int Apply(int node, int option, bool refresh)
            {
                tookLast = false;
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
                tookLast = usedUpChanged;
                if (usedUpChanged && refresh)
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
                List<(long Bound, long Refund, int Option, bool Exact)> options = frame.Options;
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
                    options.Add((spent + goalCost - refund - costs[goal] + nodeScratch[goal], refund, OptionScratch, true));
                }
                for (int recipe = nodeRecipeStarts[goal]; recipe < nodeRecipeEnds[goal]; recipe++)
                {
                    // A recipe that takes the last of an owned Monster makes the other goals more expensive, or impossible. Finding out by how much is a lot of work,
                    // so for now its bound leaves that out, which makes it too low at worst. NextOption works it out for the options that it gets to.
                    int kinds = Apply(goal, recipe, false);
                    if (impossibleGoals == 0)
                    {
                        options.Add((spent + goalCost - refund, refund, recipe, !tookLast));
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

            private CountSearch? countSearch;

            /// <summary>
            /// True once the count search has given up for good: its arithmetic could not solve one of its programs. That is no reason to doubt what it found before.
            /// True from the start if the graph is too large for a count search (MaxCountNodes).
            /// </summary>
            public bool CountFailed { get; private set; }

            /// <summary>
            /// After Branch: a number of actions that every plan that costs less than the cost to beat of the first call is certain to cost at least.
            /// </summary>
            public long CountBound { get; private set; }

            /// <summary>
            /// The next option of a frame of the dive that has not been tried yet, or false if there is none.
            /// The options are sorted by their bounds, but some of those bounds are still too low (see Enter). If the first option is one of those, its real bound is worked out and it is put back in its place.
            /// The first option whose bound is the real one is then the one with the lowest real bound of all, because the real bounds of the others are not below their places.
            /// </summary>
            private bool NextOption(Frame frame, out long bound, out int option)
            {
                List<(long Bound, long Refund, int Option, bool Exact)> options = frame.Options;
                while (frame.Next < options.Count)
                {
                    (long Bound, long Refund, int Option, bool Exact) first = options[frame.Next];
                    if (first.Exact)
                    {
                        bound = first.Bound;
                        option = first.Option;
                        return true;
                    }
                    int kinds = Apply(frame.Goal, first.Option, true);
                    bool possible = impossibleGoals == 0;
                    (long Bound, long Refund, int Option, bool Exact) exact = (spent + goalCost - refund, first.Refund, first.Option, true);
                    Undo(frame.Goal, first.Option, kinds);
                    spent = frame.Spent;
                    refund = frame.Refund;
                    goalCost = frame.GoalCost;
                    impossibleGoals = frame.ImpossibleGoals;
                    costs = frame.Costs;
                    options.RemoveAt(frame.Next);
                    if (possible)
                    {
                        int at = frame.Next;
                        while (at < options.Count && options[at].CompareTo(exact) < 0)
                        {
                            at++;
                        }
                        options.Insert(at, exact);
                    }
                }
                bound = 0;
                option = OptionNone;
                return false;
            }

            /// <summary>
            /// Looks for a plan that costs less than costToBeat actions with the count search: branch and bound on how often each recipe is used. Returns true if it found one (BestCost and BestPlan are then set).
            /// It does at most about maxWork steps, or topWork steps while it is at the top of its search (see CountSearch.Run), and the next call goes on where this one stopped.
            /// The cost to beat of a later call is never higher than that of the call before. It can be lower than what this search itself has found, when another search has found a better plan in the meantime.
            /// If Complete is true afterwards, the plan it found is the cheapest plan there is, and finding none means there is none.
            /// The mode is for the tests (see ExactSearch), and only counts on the first call.
            /// </summary>
            public bool Branch(int costToBeat, long maxWork, int goodEnough, long topWork, ExactSearch mode)
            {
                BestCost = costToBeat;
                BestPlan = null;
                Pruned = true;
                countSearch ??= new CountSearch(this, costToBeat, everyCut: mode == ExactSearch.Cuts, shortRuns: mode == ExactSearch.Cuts, breaksDown: mode == ExactSearch.BrokenCounts);
                countSearch.Beat(costToBeat);
                long before = countSearch.Work;
                PlanTree? plan = countSearch.Run(goodEnough, maxWork >= long.MaxValue - before ? long.MaxValue : before + maxWork, topWork >= long.MaxValue - before ? long.MaxValue : before + topWork);
                Work = countSearch.Work - before;
                Complete = countSearch.Done;
                CountFailed = countSearch.Failed;
                CountBound = countSearch.Bound;
                if (plan != null && plan.Cost < costToBeat)
                {
                    BestCost = plan.Cost;
                    BestPlan = plan;
                }
                return BestPlan != null;
            }

            /// <summary>
            /// The count search: a branch and bound for the cheapest plan that costs at most a goal.
            ///
            /// It works on the numbers of a plan instead of on its shape: how often each recipe is used, and how many of each Monster are taken from the inventory, acquired, or made from scratch.
            /// Such numbers belong to a plan exactly if, for every Monster, at least as many are supplied as the recipes use (and one more of the target): see CountProgram.BuildPlan for why that is enough.
            /// That makes the cheapest plan the solution of a linear program whose values have to be whole numbers.
            ///
            /// Each step solves the program without that last demand, within the bounds on the values that the branches so far have set. If there is no solution, or if it costs more than the goal,
            /// nothing within those bounds is of use. If all values are whole numbers, it is a plan. Otherwise one value that is not whole, say 1.5, is branched on:
            /// the solutions where it is 2 or more are searched, and those where it is 1 or less.
            ///
            /// The goal goes down whenever a plan is found, here or by the other search (Beat). The search then goes back to its top (StartOver): what the lower goal rules out there
            /// is far more than what the search has done below it.
            ///
            /// Runs. Which value to branch on, and which side to search first, is a guess, and the first guesses decide everything: where the program's cost is the goal already,
            /// a plan is usually a few dozen right guesses away, and after a wrong one at the start there is none to be found below it, which the search only learns by trying all of it.
            /// That can be more than it ever gets through. So the search is done in runs. A run that has come to its share of dead ends is given up, and the next one starts at the top again
            /// and decides differently wherever there was nothing to choose between two values (CountProgram.Fractional). The shares follow Luby's sequence (RunLength), in which runs of every length
            /// keep coming back: most runs are short, so that a bad start costs little, and now and then one is longer than any before it, so that a search that has to try everything,
            /// because there is no plan to be found, gets to the end of it.
            ///
            /// Cuts. The program can cost less than any plan does, because it can use half a recipe where a plan cannot: a recipe that takes two of a Monster of which the player has one left over
            /// is used half a time, at half its cost. A search for a plan is not held up by that, but a proof that there is no cheaper one is, because branching takes those halves away one at a time
            /// and there can be more of them than it ever gets through. A cut takes away many at once (CountProgram.AddCuts). Cuts are not free either: each is a row that makes every step slower,
            /// and in most searches the program's cost is what the best plan costs, so that there is nothing for them to do. So they are only made at the top of the search, and only when a proof is
            /// what is missing: after a plan has been found, or when the bound is within CutGap of the goal. A round of cuts that does not raise the cost of the program's solution is taken back,
            /// and ends the cutting until the goal goes down again, or until a run begins that is longer than every run before it.
            ///
            /// For the tests: with everyCut, every round is made and kept, so that the cuts themselves are what is checked, with shortRuns a run ends at its first dead end,
            /// and with breaksDown the search fails after a few steps.
            /// </summary>
            private sealed class CountSearch
            {
                private readonly CountProgram program;
                private readonly List<(int Column, long Low, long High, long Split, bool UpFirst, bool Second)> stack = [];
                private readonly long[] counts;
                // The cuts: at most this many rounds each time that the search is at its top and may cut, and this many cuts per round. See the summary for CutGap.
                private const int MaxCutRounds = 6;
                private const int CutsPerRound = 8;
                private const int CutGap = 1;
                // The dead ends that the first run of the search may come to before it is given up. See the summary.
                private const int FirstDeadEnds = 4;
                private readonly bool everyCut;
                private readonly bool breaksDown;
                private readonly int firstDeadEnds;
                private int stepsBeforeBreakdown;
                private long goal;
                private bool rootSolved;
                private int cutRounds;
                private double cutObjective;
                private bool cutsPending;
                private bool cutsWanted;
                private bool cutsAllowed = true;
                // The runs that were given up since the goal last went down, and the dead ends that this run has come to.
                private long runs;
                private long deadEnds;

                public CountSearch(ReducedSearch graph, int costToBeat, bool everyCut, bool shortRuns, bool breaksDown)
                {
                    this.everyCut = everyCut;
                    this.breaksDown = breaksDown;
                    firstDeadEnds = shortRuns ? 1 : FirstDeadEnds;
                    // Where no plan is known, any plan will do, and no plan has more than MaxActions actions.
                    goal = costToBeat >= MaxActions ? MaxActions - 1 : costToBeat - 1;
                    program = new CountProgram(graph, goal);
                    counts = new long[program.Structural];
                }

                public long Work => program.Work;

                /// <summary>
                /// Tells the search that only plans that cost less than this count from now on, because another search has found a plan of that cost.
                /// </summary>
                public void Beat(int costToBeat)
                {
                    if (costToBeat - 1 < goal && !Done)
                    {
                        goal = costToBeat - 1;
                        StartOver();
                    }
                }

                /// <summary>
                /// Goes back to the top of the search, which is what to do when the goal has gone down. The program keeps its solution, so solving it again at the top takes few steps,
                /// and the bounds that the top's solution then puts on the values (CountProgram.Tighten) are those of the lower goal: far less is left to search than before.
                /// What was searched so far is searched again, but with those bounds that is little next to what it saves. It is also where cuts can be made, and the first of a new row of runs.
                /// </summary>
                private void StartOver()
                {
                    ToTop();
                    runs = 0;
                    cutRounds = 0;
                    cutsWanted = true;
                    cutsAllowed = true;
                }

                /// <summary>
                /// Gives up the run that the search is in, and begins the next one at the top (see the summary of the class). Nothing that the run found out is kept,
                /// except what the top's solution says about the bounds each time: the solution that the program arrives at there is not the one of the run before.
                /// </summary>
                private void Restart()
                {
                    ToTop();
                    runs++;
                    // Before a run that may go on for longer than any run so far, cuts get another chance: the solution at the top is not the one that they were tried on before.
                    // (The run that begins is number runs + 1, and the runs that are longer than all before them are numbers 3, 7, 15 and so on.)
                    cutsAllowed = ((runs + 1) & (runs + 2)) == 0;
                    if (cutsAllowed)
                    {
                        cutRounds = 0;
                        cutsWanted = true;
                    }
                }

                private void ToTop()
                {
                    for (int i = stack.Count - 1; i >= 0; i--)
                    {
                        program.SetBounds(stack[i].Column, stack[i].Low, stack[i].High);
                    }
                    stack.Clear();
                    rootSolved = false;
                    deadEnds = 0;
                }

                /// <summary>
                /// How many times FirstDeadEnds a run may come to a dead end, by the number of the run, counted from 1: 1, 1, 2, 1, 1, 2, 4, 1, 1, 2, 1, 1, 2, 4, 8, and so on (Luby's sequence).
                /// Every length comes back again and again, and twice as often as the next longer one. For a search that finishes at once from some starting points and never from others,
                /// which is what this one is, no other fixed order of lengths is better by more than a constant factor.
                /// </summary>
                private static long RunLength(long run)
                {
                    while (true)
                    {
                        int bits = 64 - BitOperations.LeadingZeroCount((ulong)run);
                        if (run == (1L << bits) - 1)
                        {
                            return 1L << (bits - 1);
                        }
                        run -= (1L << (bits - 1)) - 1;
                    }
                }

                /// <summary>
                /// True once the search has considered everything: the last plan that Run returned is the cheapest there is, and if it never returned one, there is none that costs at most the goal.
                /// </summary>
                public bool Done { get; private set; }

                public bool Failed { get; private set; }

                /// <summary>
                /// Every plan that costs at most the goal that the search started with is certain to cost at least this.
                /// </summary>
                public long Bound { get; private set; }

                /// <summary>
                /// Goes on with the search until it finds a plan that is cheaper than every plan so far, which it returns, or until it is done, has failed, or has done maxWork steps in total: then it returns null.
                /// While the search is at its top, the limit is topWork steps in total instead, which is at least maxWork.
                /// A plan that costs at most goodEnough is known to be the cheapest there is.
                /// </summary>
                public PlanTree? Run(int goodEnough, long maxWork, long topWork)
                {
                    // Every call does at least one step, so that a caller that keeps calling always gets there.
                    bool first = true;
                    while (!Done && !Failed)
                    {
                        // At the top of the search the turn is as long as the caller allows at all: solving the program there, and cutting, is one piece of work that often settles everything,
                        // and a search that takes turns with this one would only repeat itself in the meantime.
                        long budget = stack.Count == 0 ? topWork : maxWork;
                        if (!first && program.Work >= budget)
                        {
                            break;
                        }
                        first = false;
                        int outcome = program.Optimize(budget);
                        if (outcome == CountProgram.Paused)
                        {
                            break;
                        }
                        // For the tests: a search that fails for no reason, after a number of steps that differs from one input to the next.
                        if (breaksDown && ++stepsBeforeBreakdown > program.Structural % 4)
                        {
                            outcome = CountProgram.GaveUp;
                        }
                        bool none = outcome == CountProgram.NoSolution && program.Infeasible();
                        if (outcome != CountProgram.Solved && !none)
                        {
                            Failed = true;
                            break;
                        }
                        if (!rootSolved)
                        {
                            // At the top, the bound holds for every plan that costs at most the goal.
                            rootSolved = true;
                            Bound = Math.Max(Bound, none ? goal + 1 : program.Bound());
                            if (!none && Bound <= goal && program.Tighten(goal))
                            {
                                // The bound has ruled out some values. The program is solved again without them.
                                continue;
                            }
                        }
                        if (!none && stack.Count == 0 && (everyCut || cutsAllowed) && cutRounds < MaxCutRounds && Bound <= goal && (everyCut || cutsWanted || goal - Bound <= CutGap))
                        {
                            // The top of the search, with its program solved, and a proof is what is missing (see the summary of the class). Before the search branches,
                            // cuts take away what they can of the solutions that are not in whole numbers.
                            // A round of cuts that does not raise the cost of the solution has only moved it to another one of the same cost. More of the same is not to be expected,
                            // and rows that do nothing make every step slower: they are taken out again, and the search branches.
                            double objective = program.Objective();
                            if (!everyCut && cutRounds > 0 && cutsPending && objective <= cutObjective + 1e-6)
                            {
                                cutRounds = MaxCutRounds;
                                cutsPending = false;
                                if (!program.RemoveCuts())
                                {
                                    Failed = true;
                                    break;
                                }
                                continue;
                            }
                            cutsPending = false;
                            cutObjective = objective;
                            cutRounds++;
                            int added = program.AddCuts(CutsPerRound);
                            if (added < 0)
                            {
                                Failed = true;
                                break;
                            }
                            if (added > 0)
                            {
                                // The program is solved again, and what its solution says about the bound and the values counts as it did the first time.
                                cutsPending = true;
                                rootSolved = false;
                                continue;
                            }
                        }
                        cutsPending = false;
                        goodEnough = (int)Math.Min(Math.Max(goodEnough, Bound), MaxActions);

                        int column = -1;
                        long split = 0;
                        bool upFirst = true;
                        PlanTree? found = null;
                        if (!none)
                        {
                            if (program.Objective() > goal + 1e-6 && program.Bound() > goal)
                            {
                                // Every solution within these bounds costs more than the goal: nothing to branch on, and no plan.
                            }
                            else
                            {
                                column = program.Fractional(runs, out split, out upFirst);
                                if (column < 0)
                                {
                                    upFirst = true;
                                    long cost = program.Check(counts);
                                    if (cost >= 0 && cost <= goal)
                                    {
                                        PlanTree? plan = program.BuildPlan(counts);
                                        if (plan != null && plan.Cost <= goal)
                                        {
                                            found = plan;
                                        }
                                    }
                                    if (found == null)
                                    {
                                        // A whole solution that is not a plan that helps, and that the bound could not rule out either. That takes rounding errors. Branching on any value still gets there.
                                        column = program.Unfixed(counts, out split);
                                    }
                                }
                            }
                        }

                        if (found != null)
                        {
                            // From here on only cheaper plans count.
                            goal = found.Cost - 1;
                            Done = found.Cost <= goodEnough;
                            if (!Done)
                            {
                                StartOver();
                            }
                            return found;
                        }
                        if (column >= 0)
                        {
                            stack.Add((column, program.Low(column), program.High(column), split, upFirst, false));
                            if (upFirst)
                            {
                                program.SetBounds(column, split + 1, program.High(column));
                            }
                            else
                            {
                                program.SetBounds(column, program.Low(column), split);
                            }
                            continue;
                        }
                        // A dead end: nothing within these bounds is of use.
                        while (stack.Count > 0 && stack[^1].Second)
                        {
                            program.SetBounds(stack[^1].Column, stack[^1].Low, stack[^1].High);
                            stack.RemoveAt(stack.Count - 1);
                        }
                        if (stack.Count == 0)
                        {
                            Done = true;
                            break;
                        }
                        if (++deadEnds >= firstDeadEnds * RunLength(runs + 1))
                        {
                            // This run has had its share of dead ends. The next one decides differently where this one had nothing to go by.
                            Restart();
                            continue;
                        }
                        (int Column, long Low, long High, long Split, bool UpFirst, bool Second) top = stack[^1];
                        stack[^1] = (top.Column, top.Low, top.High, top.Split, top.UpFirst, true);
                        if (top.UpFirst)
                        {
                            program.SetBounds(top.Column, top.Low, top.Split);
                        }
                        else
                        {
                            program.SetBounds(top.Column, top.Split + 1, top.High);
                        }
                    }
                    return null;
                }
            }

            /// <summary>
            /// The linear program of Branch, and a dual simplex method for it.
            /// One row per node: what is supplied of it (taken from the inventory, acquired, made from scratch, or made with a recipe) is at least what the recipes use of it, plus 1 for the target.
            /// One column per recipe and per way to supply a node, with how often it is used as its value.
            /// The search can add rows of another kind, which every solution in whole numbers meets anyway: cuts (AddCuts).
            ///
            /// The method works in floating point, and nothing that the search concludes rests on it: a bound (Bound), "no solution" (Infeasible) and a cut (MakeCut) are each worked out
            /// in whole numbers from what the method arrived at, and a plan is built from whole numbers and checked (Check, BuildPlan). A rounding error can cost time, and nothing else.
            /// </summary>
            private sealed class CountProgram
            {
                private const double PivotTolerance = 1e-9;
                private const double FeasibilityTolerance = 1e-7;
                private const double WholeTolerance = 1e-6;
                public const int Solved = 0;
                public const int NoSolution = 1;
                public const int GaveUp = 2;
                public const int Paused = 3;
                private const int CertificateShift = 48;
                private const int FactorInterval = 100;
                private const int FactorSteps = 32;
                // The cuts (see AddCuts): how many there can be at a time, the largest denominator that the multipliers of a cut may have, the largest coefficient that a cut may have,
                // and how far from a whole number the value of a row has to be for a cut to be made from it.
                private const int MaxCuts = 48;
                private const int MaxDenominator = 120;
                private const long MaxCutCoefficient = 1_000_000;
                private const double CutFraction = 0.01;
                // Values that are this close count as equal where the search has to choose between them (see Fractional).
                private const double TieTolerance = 1e-7;

                private readonly ReducedSearch graph;
                private int columns;
                private readonly int[] entryStarts;
                private readonly int[] entryRows;
                private readonly int[] entryCoefficients;
                private readonly double[] entryValues;
                private readonly long[] costs;
                private readonly long[] low;
                private readonly long[] high;
                private readonly int[] priorities;
                private readonly int[] inventoryColumns;
                private readonly int[] acquireColumns;
                private readonly int[] scratchColumns;

                // The inverse of the basis matrix, row by row. See Optimize. These grow when cuts are added (AddCuts).
                private double[] inverse;
                private double[] reduced;
                private double[] lower;
                private double[] upper;
                private double[] values;
                private double[] basic;
                private int[] basis;
                private int[] rowOf;
                private bool[] atUpper;
                private double[] pivotRow;
                private double[] enteringColumn;
                private double[] rightSide;
                private int[] filledRows;
                private Int128[] duals;
                private double[]? factorMatrix;

                // The cuts: rows that were added to the rows of the nodes. Cut k is row nodeRows + k, and says that the sum of its coefficients times the values of the columns is at least its right side.
                private readonly int nodeRows;
                private readonly List<int[]> cuts = [];
                private readonly List<long> cutRightSides = [];
                private readonly double[] cutFactors = new double[MaxCuts];
                private readonly int[] cutsInUse = new int[MaxCuts];
                // What RemoveCuts needs to undo the last AddCuts: how many cuts there were, and the basis.
                private int cutsBefore;
                private int[]? basisBefore;
                private bool[]? atUpperBefore;
                private int sinceFactor;
                private int stuckRow;
                private bool stuckBelow;
                private Int128 exactBound;
                private bool boundKnown;

                public int Rows { get; private set; }
                public int Structural { get; }
                public long Pivots { get; private set; }
                public long Work { get; private set; }

                /// <summary>
                /// The work of one step of Optimize, in the unit that the label search counts its work in. Both come to roughly ten nanoseconds per unit.
                /// </summary>
                private long StepWork => 1 + ((((long)Rows * Rows) + entryRows.Length + ((long)cuts.Count * Structural)) / 64);

                public CountProgram(ReducedSearch graph, long goal)
                {
                    this.graph = graph;
                    int nodeCount = graph.nodeCount;
                    int recipeCount = graph.recipeResults.Length;
                    Rows = nodeCount;
                    nodeRows = nodeCount;
                    List<int> starts = [];
                    List<int> rows = [];
                    List<int> coefficients = [];
                    List<long> costList = [];
                    List<long> highList = [];
                    List<int> priorityList = [];

                    for (int recipe = 0; recipe < recipeCount; recipe++)
                    {
                        starts.Add(rows.Count);
                        rows.Add(graph.recipeResults[recipe]);
                        coefficients.Add(1);
                        int first = rows.Count;
                        for (int i = graph.recipeIngredientStarts[recipe]; i < graph.recipeIngredientStarts[recipe + 1]; i++)
                        {
                            int ingredient = graph.recipeIngredients[i];
                            int at = rows.IndexOf(ingredient, first);
                            if (at < 0)
                            {
                                rows.Add(ingredient);
                                coefficients.Add(-1);
                            }
                            else
                            {
                                coefficients[at]--;
                            }
                        }
                        long cost = graph.recipeCosts[recipe] / Scale;
                        costList.Add(cost);
                        highList.Add(goal / cost);
                        priorityList.Add(graph.recipeResults[recipe]);
                    }

                    inventoryColumns = new int[nodeCount];
                    acquireColumns = new int[nodeCount];
                    scratchColumns = new int[nodeCount];
                    void Supply(int node, long cost, long limit, int priority)
                    {
                        starts.Add(rows.Count);
                        rows.Add(node);
                        coefficients.Add(1);
                        costList.Add(cost);
                        highList.Add(limit);
                        priorityList.Add(priority);
                    }
                    for (int node = 0; node < nodeCount; node++)
                    {
                        inventoryColumns[node] = -1;
                        acquireColumns[node] = -1;
                        scratchColumns[node] = -1;
                        if (graph.nodeOwned[node] > 0)
                        {
                            inventoryColumns[node] = costList.Count;
                            Supply(node, 0, graph.nodeOwned[node], nodeCount + node);
                        }
                        if (graph.nodeAcquirable[node])
                        {
                            acquireColumns[node] = costList.Count;
                            Supply(node, 1, goal, nodeCount + node);
                        }
                        else if (graph.nodeScratch[node] < Infinite)
                        {
                            scratchColumns[node] = costList.Count;
                            long cost = graph.nodeScratch[node] / Scale;
                            Supply(node, cost, goal / cost, nodeCount + node);
                        }
                    }
                    starts.Add(rows.Count);

                    Structural = costList.Count;
                    columns = Structural + Rows;
                    entryStarts = starts.ToArray();
                    entryRows = rows.ToArray();
                    entryCoefficients = coefficients.ToArray();
                    entryValues = Array.ConvertAll(entryCoefficients, coefficient => (double)coefficient);
                    costs = costList.ToArray();
                    high = highList.ToArray();
                    low = new long[Structural];
                    priorities = priorityList.ToArray();

                    inverse = new double[Rows * Rows];
                    reduced = new double[columns];
                    lower = new double[columns];
                    upper = new double[columns];
                    values = new double[columns];
                    basic = new double[Rows];
                    basis = new int[Rows];
                    rowOf = new int[columns];
                    atUpper = new bool[columns];
                    pivotRow = new double[columns];
                    enteringColumn = new double[Rows];
                    rightSide = new double[Rows];
                    filledRows = new int[Rows];
                    duals = new Int128[Rows];
                    for (int column = 0; column < Structural; column++)
                    {
                        upper[column] = high[column];
                    }
                    for (int row = 0; row < Rows; row++)
                    {
                        upper[Structural + row] = double.PositiveInfinity;
                    }
                    StartFromSlacks();
                    StartFromRelaxedPlan();
                }

                /// <summary>
                /// The plainest basis: every row's slack, which is how much more of the node is supplied than is used. Its column is minus a unit vector, and so is its inverse.
                /// It is dual feasible because no column costs less than nothing.
                /// </summary>
                private void StartFromSlacks()
                {
                    Array.Clear(inverse);
                    Array.Clear(reduced);
                    for (int column = 0; column < Structural; column++)
                    {
                        reduced[column] = costs[column];
                        rowOf[column] = -1;
                    }
                    for (int row = 0; row < Rows; row++)
                    {
                        int slack = Structural + row;
                        inverse[(row * Rows) + row] = -1;
                        basis[row] = slack;
                        rowOf[slack] = row;
                    }
                    sinceFactor = 0;
                }

                /// <summary>
                /// A better basis to start from than the slacks: for every node, the way to get it that is the cheapest when everything in the inventory is free and without limit (ReducedSearch.Relax).
                /// Together those ways are the solution of the program without the inventory's limits, and getting to that solution from the slacks takes the method a step or two per node.
                ///
                /// It is a basis, because a node costs more than each of its ingredients: with the nodes in the order of their costs, every column only reaches up from its own row to earlier ones.
                /// It is dual feasible, because the prices of the rows that go with it are those costs, and no other way to get a node is cheaper at those prices: that is what the costs are.
                /// What is wrong with it is what the dual simplex method is there to put right: it takes more from the inventory than there is.
                /// </summary>
                private void StartFromRelaxedPlan()
                {
                    int[] sources = new int[Rows];
                    int[] nodeCosts = new int[Rows];
                    int[] options = new int[Rows];
                    for (int node = 0; node < Rows; node++)
                    {
                        sources[node] = graph.nodeOwned[node] > 0 ? 0 : Infinite;
                    }
                    graph.Relax(sources, nodeCosts, options);
                    for (int node = 0; node < Rows; node++)
                    {
                        int column = options[node] switch
                        {
                            >= 0 => options[node],
                            OptionSource => inventoryColumns[node],
                            OptionAcquire => acquireColumns[node],
                            OptionScratch => scratchColumns[node],
                            _ => -1,
                        };
                        // A node that cannot be had at all keeps its slack.
                        if (column >= 0)
                        {
                            rowOf[Structural + node] = -1;
                            basis[node] = column;
                            rowOf[column] = node;
                        }
                    }
                    bool feasible = Factor();
                    for (int column = 0; feasible && column < columns; column++)
                    {
                        feasible = rowOf[column] >= 0 || reduced[column] >= -FeasibilityTolerance;
                    }
                    if (!feasible)
                    {
                        // Not expected. Nothing is lost but the head start.
                        StartFromSlacks();
                    }
                }

                public long Low(int column) => low[column];

                public long High(int column) => high[column];

                /// <summary>
                /// target[i] -= factor * source[i] for a run of values, several at a time where the processor can. Every value is computed exactly as it would be one by one,
                /// so the result does not depend on the processor.
                /// </summary>
                private static void SubtractScaled(double[] target, int targetStart, double[] source, int sourceStart, int length, double factor)
                {
                    Span<double> to = target.AsSpan(targetStart, length);
                    ReadOnlySpan<double> from = source.AsSpan(sourceStart, length);
                    int i = 0;
                    if (Vector.IsHardwareAccelerated)
                    {
                        Vector<double> factors = new(factor);
                        for (; i <= length - Vector<double>.Count; i += Vector<double>.Count)
                        {
                            (new Vector<double>(to[i..]) - (factors * new Vector<double>(from[i..]))).CopyTo(to[i..]);
                        }
                    }
                    for (; i < length; i++)
                    {
                        to[i] -= factor * from[i];
                    }
                }

                public double Value(int column) => rowOf[column] >= 0 ? basic[rowOf[column]] : values[column];

                public void SetBounds(int column, long newLow, long newHigh)
                {
                    bool hadNoRoom = low[column] == high[column];
                    low[column] = newLow;
                    high[column] = newHigh;
                    lower[column] = newLow;
                    upper[column] = newHigh;
                    if (rowOf[column] < 0)
                    {
                        if (hadNoRoom && newLow < newHigh)
                        {
                            // The steps leave out the columns that have no room to move (see Optimize), so this one's reduced cost is from before it lost its room.
                            // Here it is again: the cost of the column less what the rows charge for it. The price of a row is the reduced cost of its slack.
                            double charge = 0;
                            for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                            {
                                charge += reduced[Structural + entryRows[entry]] * entryCoefficients[entry];
                            }
                            for (int cut = 0; cut < cuts.Count; cut++)
                            {
                                charge += reduced[Structural + nodeRows + cut] * cuts[cut][column];
                            }
                            reduced[column] = costs[column] - charge;
                        }
                        // A column outside the basis sits at the bound that its reduced cost asks for, which is what keeps the basis dual feasible.
                        // It may have changed sign while the column had no room to move, and so was left out of the steps.
                        if (reduced[column] != 0)
                        {
                            atUpper[column] = reduced[column] < 0;
                        }
                        values[column] = atUpper[column] ? newHigh : newLow;
                    }
                }

                public double Objective()
                {
                    double total = 0;
                    for (int column = 0; column < Structural; column++)
                    {
                        total += costs[column] * Value(column);
                    }
                    return total;
                }

                /// <summary>
                /// Recomputes the values of the basic columns from the values of the others.
                /// </summary>
                private void Refresh()
                {
                    Work += StepWork;
                    Array.Clear(rightSide);
                    rightSide[Root] = 1;
                    for (int cut = 0; cut < cuts.Count; cut++)
                    {
                        rightSide[nodeRows + cut] = cutRightSides[cut];
                    }
                    for (int column = 0; column < Structural; column++)
                    {
                        double value = values[column];
                        if (rowOf[column] < 0 && value != 0)
                        {
                            for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                            {
                                rightSide[entryRows[entry]] -= entryCoefficients[entry] * value;
                            }
                            for (int cut = 0; cut < cuts.Count; cut++)
                            {
                                rightSide[nodeRows + cut] -= cuts[cut][column] * value;
                            }
                        }
                    }
                    // Most of the right side is zero, and a zero adds nothing.
                    int filled = 0;
                    for (int i = 0; i < Rows; i++)
                    {
                        if (rightSide[i] != 0)
                        {
                            filledRows[filled++] = i;
                        }
                    }
                    for (int row = 0; row < Rows; row++)
                    {
                        double sum = 0;
                        int start = row * Rows;
                        for (int k = 0; k < filled; k++)
                        {
                            int i = filledRows[k];
                            sum += inverse[start + i] * rightSide[i];
                        }
                        basic[row] = sum;
                    }
                }

                /// <summary>
                /// Recomputes the inverse of the basis matrix and the reduced costs from scratch, which removes the rounding errors that the updates have built up. Returns false if the matrix cannot be inverted.
                /// </summary>
                private bool Factor()
                {
                    int size = Rows;
                    if (factorMatrix == null || factorMatrix.Length != size * size)
                    {
                        factorMatrix = new double[size * size];
                    }
                    double[] matrix = factorMatrix;
                    Array.Clear(matrix);
                    // In theory this is far more work than a step. In practice most of the matrix is zero, and it takes about as long as this many steps.
                    Work += FactorSteps * StepWork;
                    for (int position = 0; position < size; position++)
                    {
                        int column = basis[position];
                        if (column >= Structural)
                        {
                            matrix[((column - Structural) * size) + position] = -1;
                        }
                        else
                        {
                            for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                            {
                                matrix[(entryRows[entry] * size) + position] = entryCoefficients[entry];
                            }
                            for (int cut = 0; cut < cuts.Count; cut++)
                            {
                                matrix[((nodeRows + cut) * size) + position] = cuts[cut][column];
                            }
                        }
                    }
                    // Gauss-Jordan elimination with row exchanges, on the matrix and an identity matrix side by side.
                    Array.Clear(inverse);
                    for (int i = 0; i < size; i++)
                    {
                        inverse[(i * size) + i] = 1;
                    }
                    for (int step = 0; step < size; step++)
                    {
                        int best = step;
                        for (int row = step + 1; row < size; row++)
                        {
                            if (Math.Abs(matrix[(row * size) + step]) > Math.Abs(matrix[(best * size) + step]))
                            {
                                best = row;
                            }
                        }
                        double pivot = matrix[(best * size) + step];
                        if (Math.Abs(pivot) < PivotTolerance)
                        {
                            return false;
                        }
                        if (best != step)
                        {
                            for (int i = 0; i < size; i++)
                            {
                                (matrix[(best * size) + i], matrix[(step * size) + i]) = (matrix[(step * size) + i], matrix[(best * size) + i]);
                                (inverse[(best * size) + i], inverse[(step * size) + i]) = (inverse[(step * size) + i], inverse[(best * size) + i]);
                            }
                        }
                        // The columns before this one are done: each is zero in every row but its own, so in this row too.
                        for (int i = step; i < size; i++)
                        {
                            matrix[(step * size) + i] /= pivot;
                        }
                        for (int i = 0; i < size; i++)
                        {
                            inverse[(step * size) + i] /= pivot;
                        }
                        for (int row = 0; row < size; row++)
                        {
                            double factor = matrix[(row * size) + step];
                            if (row == step || factor == 0)
                            {
                                continue;
                            }
                            SubtractScaled(matrix, (row * size) + step, matrix, (step * size) + step, size - step, factor);
                            SubtractScaled(inverse, row * size, inverse, step * size, size, factor);
                        }
                    }

                    // The prices of the rows that the basis implies, and from them the reduced cost of every column: its cost minus what the rows charge for it.
                    double[] prices = new double[size];
                    for (int position = 0; position < size; position++)
                    {
                        int column = basis[position];
                        double cost = column < Structural ? costs[column] : 0;
                        if (cost != 0)
                        {
                            for (int i = 0; i < size; i++)
                            {
                                prices[i] += cost * inverse[(position * size) + i];
                            }
                        }
                    }
                    for (int column = 0; column < columns; column++)
                    {
                        if (rowOf[column] >= 0)
                        {
                            reduced[column] = 0;
                        }
                        else if (column >= Structural)
                        {
                            reduced[column] = prices[column - Structural];
                        }
                        else
                        {
                            double charge = 0;
                            for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                            {
                                charge += prices[entryRows[entry]] * entryCoefficients[entry];
                            }
                            for (int cut = 0; cut < cuts.Count; cut++)
                            {
                                if (prices[nodeRows + cut] != 0)
                                {
                                    charge += prices[nodeRows + cut] * cuts[cut][column];
                                }
                            }
                            reduced[column] = costs[column] - charge;
                        }
                    }
                    sinceFactor = 0;
                    return true;
                }

                /// <summary>
                /// Solves the program for the current bounds, starting from the solution for the bounds before. Returns Solved, NoSolution (which Infeasible then has to confirm), GaveUp,
                /// or Paused if it reached maxWork steps first: the next call then goes on from there.
                ///
                /// This is the dual simplex method. A solution is described by a basis: one column per row, whose values follow from the values of all other columns, which each sit at one of their bounds.
                /// The method keeps a basis that is "dual feasible": no change to a single non-basic value can lower the cost. That stays true when bounds change, which is what branching does.
                /// What may be wrong is that a basic value is outside its bounds. Each step puts the worst one on its bound, and makes the column basic instead that keeps the basis dual feasible.
                /// When no value is out of bounds, the solution is the cheapest one. Only the inverse of the basis matrix is kept, and updated at every step.
                /// </summary>
                public int Optimize(long maxWork)
                {
                    Refresh();
                    long limit = Pivots + (50L * (Rows + columns));
                    bool moved = false;
                    while (true)
                    {
                        int row = -1;
                        bool below = false;
                        double worst = FeasibilityTolerance;
                        double bestScore = 0;
                        for (int i = 0; i < Rows; i++)
                        {
                            if (!double.IsFinite(basic[i]))
                            {
                                // The arithmetic has broken down. No solution that it reports from here on would be one.
                                return GaveUp;
                            }
                            int variable = basis[i];
                            double under = lower[variable] - basic[i];
                            double over = basic[i] - upper[variable];
                            double violation = Math.Max(under, over);
                            if (violation <= FeasibilityTolerance)
                            {
                                continue;
                            }
                            // The steepest edge: how far the value is out of bounds, measured in the length of the step that would put it right.
                            double norm = 0;
                            int rowStart = i * Rows;
                            for (int k = 0; k < Rows; k++)
                            {
                                double entry = inverse[rowStart + k];
                                norm += entry * entry;
                            }
                            double score = violation * violation / Math.Max(norm, 1e-12);
                            if (score > bestScore)
                            {
                                bestScore = score;
                                worst = violation;
                                row = i;
                                below = under > over;
                            }
                        }
                        if (row < 0)
                        {
                            return Solved;
                        }
                        if (Pivots >= limit)
                        {
                            return GaveUp;
                        }
                        if (moved && Work >= maxWork)
                        {
                            return Paused;
                        }
                        moved = true;

                        // The row of the basic column, in terms of the non-basic columns: by how much its value goes down when theirs go up.
                        int start = row * Rows;
                        int cutCount = 0;
                        for (int cut = 0; cut < cuts.Count; cut++)
                        {
                            if (inverse[start + nodeRows + cut] != 0)
                            {
                                cutFactors[cutCount] = inverse[start + nodeRows + cut];
                                cutsInUse[cutCount++] = cut;
                            }
                        }
                        int entering = -1;
                        double bestRatio = double.PositiveInfinity;
                        double bestSize = 0;
                        for (int column = 0; column < columns; column++)
                        {
                            // A column in the basis has no part in this, and neither has one without room to move: it cannot enter the basis, and its reduced cost is worked out again
                            // if it ever gets room (SetBounds). In a search that is down to proving its plan, that is most columns.
                            if (rowOf[column] >= 0 || lower[column] == upper[column])
                            {
                                pivotRow[column] = 0;
                                continue;
                            }
                            double entry = 0;
                            if (column >= Structural)
                            {
                                entry = -inverse[start + column - Structural];
                            }
                            else
                            {
                                for (int e = entryStarts[column]; e < entryStarts[column + 1]; e++)
                                {
                                    entry += inverse[start + entryRows[e]] * entryValues[e];
                                }
                                for (int c = 0; c < cutCount; c++)
                                {
                                    entry += cutFactors[c] * cuts[cutsInUse[c]][column];
                                }
                            }
                            pivotRow[column] = entry;
                            if (entry == 0)
                            {
                                continue;
                            }
                            if (below == atUpper[column] ? entry <= PivotTolerance : entry >= -PivotTolerance)
                            {
                                continue;
                            }
                            double size = Math.Abs(entry);
                            // A division per column is what this loop would spend most of its time on. Nearly every column loses by a wide margin, which a multiplication shows as well:
                            // the margin on the margin is far wider than any rounding, so no column is turned away here that the comparison below would have let in.
                            if (Math.Abs(reduced[column]) > (bestRatio + 1e-13) * size * (1 + 1e-9))
                            {
                                continue;
                            }
                            double ratio = Math.Abs(reduced[column]) / size;
                            if (ratio < bestRatio - 1e-13 || (ratio <= bestRatio + 1e-13 && size > bestSize))
                            {
                                bestRatio = Math.Min(ratio, bestRatio);
                                bestSize = size;
                                entering = column;
                            }
                        }
                        if (entering < 0)
                        {
                            // The value cannot be brought within its bounds by any change to the other columns: there is no solution within the current bounds.
                            stuckRow = row;
                            stuckBelow = below;
                            return NoSolution;
                        }

                        // The entering column in terms of the basis.
                        if (entering >= Structural)
                        {
                            int unit = entering - Structural;
                            for (int i = 0; i < Rows; i++)
                            {
                                enteringColumn[i] = -inverse[(i * Rows) + unit];
                            }
                        }
                        else
                        {
                            cutCount = 0;
                            for (int cut = 0; cut < cuts.Count; cut++)
                            {
                                if (cuts[cut][entering] != 0)
                                {
                                    cutFactors[cutCount] = cuts[cut][entering];
                                    cutsInUse[cutCount++] = cut;
                                }
                            }
                            for (int i = 0; i < Rows; i++)
                            {
                                double sum = 0;
                                for (int e = entryStarts[entering]; e < entryStarts[entering + 1]; e++)
                                {
                                    sum += inverse[(i * Rows) + entryRows[e]] * entryCoefficients[e];
                                }
                                for (int c = 0; c < cutCount; c++)
                                {
                                    sum += inverse[(i * Rows) + nodeRows + cutsInUse[c]] * cutFactors[c];
                                }
                                enteringColumn[i] = sum;
                            }
                        }
                        double pivot = enteringColumn[row];
                        if (Math.Abs(pivot) < PivotTolerance || Math.Abs(pivot - pivotRow[entering]) > 1e-6 * Math.Max(1, Math.Abs(pivot)))
                        {
                            // The two ways to compute the pivot disagree: the inverse has become inaccurate.
                            if (sinceFactor == 0 || !Factor())
                            {
                                return GaveUp;
                            }
                            Refresh();
                            continue;
                        }

                        int leaving = basis[row];
                        double bound = below ? lower[leaving] : upper[leaving];
                        double change = (basic[row] - bound) / pivot;
                        for (int i = 0; i < Rows; i++)
                        {
                            if (i != row && enteringColumn[i] != 0)
                            {
                                basic[i] -= enteringColumn[i] * change;
                            }
                        }
                        basic[row] = values[entering] + change;

                        double step = reduced[entering] / pivot;
                        if (step != 0)
                        {
                            // The pivot row is zero for the basic columns, so theirs stay zero.
                            SubtractScaled(reduced, 0, pivotRow, 0, columns, step);
                        }
                        reduced[leaving] = -step;
                        reduced[entering] = 0;

                        for (int i = 0; i < Rows; i++)
                        {
                            inverse[start + i] /= pivot;
                        }
                        for (int other = 0; other < Rows; other++)
                        {
                            double factor = enteringColumn[other];
                            if (other == row || factor == 0)
                            {
                                continue;
                            }
                            SubtractScaled(inverse, other * Rows, inverse, start, Rows, factor);
                        }

                        values[leaving] = bound;
                        atUpper[leaving] = !below;
                        rowOf[leaving] = -1;
                        basis[row] = entering;
                        rowOf[entering] = row;
                        values[entering] = 0;
                        atUpper[entering] = false;
                        Pivots++;
                        Work += StepWork;
                        if (++sinceFactor >= FactorInterval)
                        {
                            if (!Factor())
                            {
                                return GaveUp;
                            }
                            Refresh();
                        }
                    }
                }

                /// <summary>
                /// After Optimize found no solution: true if it is certain that there is none within the current bounds. Like Bound, this is computed with whole numbers only.
                /// For any prices y >= 0 of the rows, a solution needs the most that the columns can earn at those prices to be at least the price of the target's row.
                /// The row at which Optimize got stuck supplies prices for which that is not so.
                /// </summary>
                public bool Infeasible()
                {
                    Work += 1 + (entryRows.Length / 16);
                    int start = stuckRow * Rows;
                    for (int row = 0; row < Rows; row++)
                    {
                        double price = stuckBelow ? -inverse[start + row] : inverse[start + row];
                        if (!(price < 1e9))
                        {
                            return false;
                        }
                        duals[row] = price > 0 ? (Int128)Math.Round(price * (1L << CertificateShift)) : 0;
                    }
                    Int128 most = 0;
                    for (int column = 0; column < Structural; column++)
                    {
                        Int128 earned = 0;
                        for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                        {
                            earned += entryCoefficients[entry] * duals[entryRows[entry]];
                        }
                        for (int cut = 0; cut < cuts.Count; cut++)
                        {
                            earned += cuts[cut][column] * duals[nodeRows + cut];
                        }
                        most += earned * (earned >= 0 ? high[column] : low[column]);
                    }
                    // What the rows ask for at those prices: one of the target, and of every cut its right side.
                    Int128 asked = duals[Root];
                    for (int cut = 0; cut < cuts.Count; cut++)
                    {
                        asked += duals[nodeRows + cut] * cutRightSides[cut];
                    }
                    return most < asked;
                }

                /// <summary>
                /// A number that every whole solution within the current bounds is certain to cost at least. Computed with whole numbers only, so that rounding errors in the solution cannot make it wrong:
                /// for any prices y >= 0 of the rows, cost >= y[target] + the sum over the columns of (cost - what the rows charge for the column) * value, and each term is at least its value at one of the column's bounds.
                /// The solution only supplies the prices. Bad prices make for a bound that is too low, never for one that is too high.
                /// </summary>
                public long Bound()
                {
                    Work += 1 + (entryRows.Length / 16);
                    boundKnown = false;
                    for (int row = 0; row < Rows; row++)
                    {
                        double dual = reduced[Structural + row];
                        if (!(dual < 1e9))
                        {
                            return 0;
                        }
                        duals[row] = dual > 0 ? (Int128)Math.Round(dual * (1L << CertificateShift)) : 0;
                    }
                    Int128 bound = duals[Root];
                    for (int cut = 0; cut < cuts.Count; cut++)
                    {
                        bound += duals[nodeRows + cut] * cutRightSides[cut];
                    }
                    for (int column = 0; column < Structural; column++)
                    {
                        Int128 slack = (Int128)costs[column] << CertificateShift;
                        for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                        {
                            slack -= entryCoefficients[entry] * duals[entryRows[entry]];
                        }
                        for (int cut = 0; cut < cuts.Count; cut++)
                        {
                            slack -= cuts[cut][column] * duals[nodeRows + cut];
                        }
                        bound += slack * (slack >= 0 ? low[column] : high[column]);
                    }
                    exactBound = bound;
                    boundKnown = true;
                    if (bound <= 0)
                    {
                        return 0;
                    }
                    Int128 one = (Int128)1 << CertificateShift;
                    Int128 whole = (bound + one - 1) >> CertificateShift;
                    return whole > long.MaxValue / 2 ? long.MaxValue / 2 : (long)whole;
                }

                /// <summary>
                /// Right after Bound: narrows the bounds of the columns to the values that a solution of at most goal can have, and returns true if that changed any.
                /// A column whose cost is more than what the rows charge for it adds the difference to the bound for every unit above its lower bound, so it only has room for as many units as the bound is below the goal.
                /// The same holds for a column that costs less than what the rows charge for it, for every unit below its upper bound.
                /// </summary>
                public bool Tighten(long goal)
                {
                    Work += 1 + (entryRows.Length / 16);
                    Int128 room = ((Int128)goal << CertificateShift) - exactBound;
                    if (!boundKnown || room < 0)
                    {
                        return false;
                    }
                    bool changed = false;
                    for (int column = 0; column < Structural; column++)
                    {
                        Int128 slack = (Int128)costs[column] << CertificateShift;
                        for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                        {
                            slack -= entryCoefficients[entry] * duals[entryRows[entry]];
                        }
                        for (int cut = 0; cut < cuts.Count; cut++)
                        {
                            slack -= cuts[cut][column] * duals[nodeRows + cut];
                        }
                        if (slack == 0 || low[column] == high[column])
                        {
                            continue;
                        }
                        Int128 units = room / (slack > 0 ? slack : -slack);
                        if (units >= high[column] - low[column])
                        {
                            continue;
                        }
                        changed = true;
                        if (slack > 0)
                        {
                            SetBounds(column, low[column], low[column] + (long)units);
                        }
                        else
                        {
                            SetBounds(column, high[column] - (long)units, high[column]);
                        }
                    }
                    return changed;
                }

                /// <summary>
                /// Adds cuts to the program: rows that every solution in whole numbers meets, and that the solution of the program, which is not in whole numbers, does not.
                /// Returns how many it added, or -1 if the program could not take them. The caller solves the program again.
                ///
                /// The program can use half a recipe where a plan cannot: a recipe that takes two of a Monster of which the player has one left over is used half a time, at half its cost.
                /// Branching finds that out one recipe at a time, and where the solution is full of such halves and thirds it does not get to the end of them. A cut rules out many at once.
                ///
                /// Where a cut comes from (Gomory's mixed integer cut, here for whole numbers only). Take any row sum: the rows of the program, each times a multiplier p / D that is not negative,
                /// added up. It holds as an equation, with the slack of every row as one more value. Now move every value to the bound that it is counted from (its lower bound, or its upper bound
                /// for a column that sits there), so that all of them count up from zero. Every one of them is a whole number, and so is everything in the rows.
                /// Then only the fractional parts of the coefficients matter, and the fractional part f0 of the right side: with f the fractional part of a coefficient,
                ///     the sum of (f * (1 - f0) if f is at most f0, and f0 * (1 - f) otherwise) * value is at least f0 * (1 - f0).
                /// This holds for every solution in whole numbers, whatever the multipliers are. They only decide how much the cut is worth. The good ones are the fractional parts
                /// of a row of the inverse of the basis, for a row whose own value is not whole: then every value on the left is zero in the solution, and the cut is not met.
                /// So the multipliers are read from the inverse, which is in floating point, and rounded to fractions with a small denominator. The cut itself is worked out in whole numbers.
                /// A rounding error in the inverse can only cost a cut its use, never its truth.
                ///
                /// The bounds that the values are counted from are the ones that hold when the cut is made, and the columns that those bounds pin to one value are left out as constants.
                /// So cuts are only made at the top of the search, where the bounds hold for every plan that is still looked for.
                /// </summary>
                public int AddCuts(int maxNew)
                {
                    Work += 1 + (((long)Rows * (Rows + entryRows.Length)) / 64);
                    List<(double Distance, int Row)> candidates = [];
                    for (int row = 0; row < Rows; row++)
                    {
                        double distance = Math.Abs(basic[row] - Math.Round(basic[row]));
                        if (distance > CutFraction)
                        {
                            candidates.Add((distance, row));
                        }
                    }
                    // The rows whose values are the furthest from whole numbers make the deepest cuts.
                    candidates.Sort((a, b) => a.Distance != b.Distance ? b.Distance.CompareTo(a.Distance) : a.Row.CompareTo(b.Row));

                    List<int[]> newCuts = [];
                    List<long> newRightSides = [];
                    long[] multipliers = new long[Rows];
                    long[] sums = new long[Structural];
                    foreach ((double _, int row) in candidates)
                    {
                        if (newCuts.Count >= maxNew || cuts.Count + newCuts.Count >= MaxCuts)
                        {
                            break;
                        }
                        if (!MakeCut(row, multipliers, sums, out int[] coefficients, out long rightSide))
                        {
                            continue;
                        }
                        bool isNew = true;
                        for (int other = 0; other < newCuts.Count && isNew; other++)
                        {
                            isNew = newRightSides[other] != rightSide || !newCuts[other].AsSpan().SequenceEqual(coefficients);
                        }
                        if (isNew)
                        {
                            newCuts.Add(coefficients);
                            newRightSides.Add(rightSide);
                        }
                    }
                    if (newCuts.Count == 0)
                    {
                        return 0;
                    }

                    // What the basis is now, in case the cuts turn out to be of no use (RemoveCuts).
                    cutsBefore = cuts.Count;
                    basisBefore = (int[])basis.Clone();
                    atUpperBefore = (bool[])atUpper.Clone();

                    // The new rows, each with its slack in the basis: how much more the row's sum is than its right side. That is less than nothing now, which the next steps put right.
                    int oldRows = Rows;
                    cuts.AddRange(newCuts);
                    cutRightSides.AddRange(newRightSides);
                    Rows += newCuts.Count;
                    columns = Structural + Rows;
                    inverse = new double[Rows * Rows];
                    Array.Resize(ref reduced, columns);
                    Array.Resize(ref lower, columns);
                    Array.Resize(ref upper, columns);
                    Array.Resize(ref values, columns);
                    Array.Resize(ref rowOf, columns);
                    Array.Resize(ref atUpper, columns);
                    Array.Resize(ref pivotRow, columns);
                    Array.Resize(ref basic, Rows);
                    Array.Resize(ref basis, Rows);
                    Array.Resize(ref enteringColumn, Rows);
                    Array.Resize(ref rightSide, Rows);
                    Array.Resize(ref filledRows, Rows);
                    Array.Resize(ref duals, Rows);
                    for (int row = oldRows; row < Rows; row++)
                    {
                        int slack = Structural + row;
                        upper[slack] = double.PositiveInfinity;
                        basis[row] = slack;
                        rowOf[slack] = row;
                    }
                    return Factor() ? newCuts.Count : -1;
                }

                /// <summary>
                /// Takes the cuts of the last AddCuts out again, and puts the program back in the basis that it had before them. Returns false if the program could not be put back.
                /// The bounds may have been narrowed since (Tighten): the basis is as good a place to go on from with those, and the next Optimize does.
                /// </summary>
                public bool RemoveCuts()
                {
                    if (basisBefore == null || atUpperBefore == null)
                    {
                        return true;
                    }
                    cuts.RemoveRange(cutsBefore, cuts.Count - cutsBefore);
                    cutRightSides.RemoveRange(cutsBefore, cutRightSides.Count - cutsBefore);
                    Rows = nodeRows + cutsBefore;
                    columns = Structural + Rows;
                    inverse = new double[Rows * Rows];
                    Array.Resize(ref reduced, columns);
                    Array.Resize(ref lower, columns);
                    Array.Resize(ref upper, columns);
                    Array.Resize(ref values, columns);
                    Array.Resize(ref rowOf, columns);
                    Array.Resize(ref atUpper, columns);
                    Array.Resize(ref pivotRow, columns);
                    Array.Resize(ref basic, Rows);
                    Array.Resize(ref enteringColumn, Rows);
                    Array.Resize(ref rightSide, Rows);
                    Array.Resize(ref filledRows, Rows);
                    Array.Resize(ref duals, Rows);
                    basis = basisBefore;
                    Array.Fill(rowOf, -1);
                    for (int row = 0; row < Rows; row++)
                    {
                        rowOf[basis[row]] = row;
                    }
                    for (int column = 0; column < columns; column++)
                    {
                        atUpper[column] = atUpperBefore[column];
                        if (rowOf[column] < 0)
                        {
                            values[column] = column >= Structural ? 0 : atUpper[column] ? high[column] : low[column];
                        }
                    }
                    basisBefore = null;
                    atUpperBefore = null;
                    return Factor();
                }

                /// <summary>
                /// Makes the cut of one row of the basis (see AddCuts), or returns false if the row gives none: its multipliers are no fractions with a small denominator,
                /// the cut is not one that the solution fails, or its numbers are too big to be of use.
                /// </summary>
                private bool MakeCut(int row, long[] multipliers, long[] sums, out int[] coefficients, out long rightSide)
                {
                    coefficients = [];
                    rightSide = 0;
                    int start = row * Rows;
                    long denominator = 0;
                    for (int candidate = 2; candidate <= MaxDenominator && denominator == 0; candidate++)
                    {
                        bool fits = true;
                        for (int i = 0; i < Rows && fits; i++)
                        {
                            double scaled = inverse[start + i] * candidate;
                            fits = Math.Abs(scaled - Math.Round(scaled)) <= 1e-6;
                        }
                        if (fits)
                        {
                            denominator = candidate;
                        }
                    }
                    if (denominator == 0)
                    {
                        return false;
                    }

                    // The part of a number that is left over after whole multiples of the denominator: its fractional part, times the denominator.
                    long Fraction(long value) => ((value % denominator) + denominator) % denominator;

                    // The multipliers of the rows, times the denominator: the fractional parts of the row of the inverse.
                    // (The numbers stay small enough for longs: a multiplier is below the denominator, a weight below its square, a coefficient of a cut at most MaxCutCoefficient,
                    // and a value at most MaxActions. Only the right side adds up over all columns, and is kept wider.)
                    bool any = false;
                    for (int i = 0; i < Rows; i++)
                    {
                        multipliers[i] = Fraction((long)Math.Round(inverse[start + i] * denominator));
                        any |= multipliers[i] != 0;
                    }
                    if (!any)
                    {
                        return false;
                    }

                    // The sum of the rows: per column its coefficient, and the right side. Then every column is counted from the bound that it is at.
                    Int128 right = multipliers[Root];
                    for (int cut = 0; cut < cuts.Count; cut++)
                    {
                        right += (Int128)multipliers[nodeRows + cut] * cutRightSides[cut];
                    }
                    for (int column = 0; column < Structural; column++)
                    {
                        long sum = 0;
                        for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                        {
                            sum += multipliers[entryRows[entry]] * entryCoefficients[entry];
                        }
                        for (int cut = 0; cut < cuts.Count; cut++)
                        {
                            if (multipliers[nodeRows + cut] != 0)
                            {
                                sum += multipliers[nodeRows + cut] * cuts[cut][column];
                            }
                        }
                        sums[column] = sum;
                        if (sum != 0)
                        {
                            bool fromAbove = low[column] < high[column] && rowOf[column] < 0 && atUpper[column];
                            right -= (Int128)sum * (fromAbove ? high[column] : low[column]);
                        }
                    }
                    long fraction = (long)(((right % denominator) + denominator) % denominator);
                    if (fraction == 0)
                    {
                        return false;
                    }

                    // What a value counts for in the cut, by the fractional part of its coefficient.
                    long Weight(long part) => part == 0 ? 0 : part <= fraction ? part * (denominator - fraction) : fraction * (denominator - part);

                    // The slack of a row has minus the row's multiplier as its coefficient. A slack is the row's sum less its right side, so its weight goes to the columns of the row.
                    Int128 cutRight = (Int128)fraction * (denominator - fraction);
                    for (int i = 0; i < Rows; i++)
                    {
                        multipliers[i] = Weight(Fraction(-multipliers[i]));
                    }
                    cutRight += multipliers[Root];
                    for (int cut = 0; cut < cuts.Count; cut++)
                    {
                        cutRight += (Int128)multipliers[nodeRows + cut] * cutRightSides[cut];
                    }
                    long divisor = 0;
                    for (int column = 0; column < Structural; column++)
                    {
                        long viaSlacks = 0;
                        for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                        {
                            viaSlacks += multipliers[entryRows[entry]] * entryCoefficients[entry];
                        }
                        for (int cut = 0; cut < cuts.Count; cut++)
                        {
                            if (multipliers[nodeRows + cut] != 0)
                            {
                                viaSlacks += multipliers[nodeRows + cut] * cuts[cut][column];
                            }
                        }
                        long coefficient = 0;
                        if (low[column] == high[column])
                        {
                            // Pinned to one value: a constant.
                            cutRight -= (Int128)viaSlacks * low[column];
                        }
                        else if (rowOf[column] < 0 && atUpper[column])
                        {
                            long weight = Weight(Fraction(-sums[column]));
                            coefficient = viaSlacks - weight;
                            cutRight -= (Int128)weight * high[column];
                        }
                        else
                        {
                            long weight = Weight(Fraction(sums[column]));
                            coefficient = viaSlacks + weight;
                            cutRight += (Int128)weight * low[column];
                        }
                        sums[column] = coefficient;
                        // The greatest common divisor of all coefficients, by Euclid.
                        for (long rest = Math.Abs(coefficient); rest != 0;)
                        {
                            (divisor, rest) = (rest, divisor % rest);
                        }
                    }
                    if (divisor == 0)
                    {
                        return false;
                    }

                    // Everything on the left is a multiple of the divisor, so the right side can be rounded up to one.
                    Int128 wholeRight = cutRight / divisor;
                    if (wholeRight * divisor < cutRight)
                    {
                        wholeRight++;
                    }
                    if (wholeRight > long.MaxValue / 4 || wholeRight < long.MinValue / 4)
                    {
                        return false;
                    }
                    double activity = 0;
                    for (int column = 0; column < Structural; column++)
                    {
                        long coefficient = sums[column] / divisor;
                        if (coefficient > MaxCutCoefficient || coefficient < -MaxCutCoefficient)
                        {
                            return false;
                        }
                        sums[column] = coefficient;
                        if (coefficient != 0)
                        {
                            activity += coefficient * Value(column);
                        }
                    }
                    rightSide = (long)wholeRight;
                    // Only a cut that the solution fails, by more than a rounding error, changes anything.
                    if (activity >= rightSide - 1e-4)
                    {
                        return false;
                    }
                    coefficients = Array.ConvertAll(sums, coefficient => (int)coefficient);
                    return true;
                }

                /// <summary>
                /// The column to branch on, or -1 if all values are whole numbers. Split is the whole number below its value, and up says which side to search first.
                ///
                /// It is the column nearest to the target, and of those the one whose value is closest to a whole number, which is the side that is searched first.
                /// That leaves ties, and many of them, because the values are mostly halves: between columns that are equally close, and between the two sides of a half.
                /// They are decided by the run of the search (CountSearch): in the first run for the first column and for rounding up, and in every later run in an order of its own.
                /// Rounding errors do not decide them, so that the search does not depend on how the solution was arrived at.
                /// </summary>
                public int Fractional(long run, out long split, out bool up)
                {
                    int best = -1;
                    double bestDistance = 0;
                    ulong bestOrder = 0;
                    for (int column = 0; column < Structural; column++)
                    {
                        double value = Value(column);
                        double distance = Math.Abs(value - Math.Round(value));
                        if (distance <= WholeTolerance)
                        {
                            continue;
                        }
                        if (best >= 0 && (priorities[column] > priorities[best] || (priorities[column] == priorities[best] && distance > bestDistance + TieTolerance)))
                        {
                            continue;
                        }
                        ulong order = run == 0 ? (ulong)column : Scramble((ulong)column, (ulong)run);
                        if (best < 0 || priorities[column] < priorities[best] || distance < bestDistance - TieTolerance || order < bestOrder)
                        {
                            best = column;
                            bestDistance = distance;
                            bestOrder = order;
                        }
                    }
                    split = 0;
                    up = true;
                    if (best >= 0)
                    {
                        double value = Value(best);
                        double fraction = value - Math.Floor(value);
                        split = Math.Clamp((long)Math.Floor(value), low[best], Math.Max(low[best], high[best] - 1));
                        bool half = Math.Abs(fraction - 0.5) <= TieTolerance;
                        up = half ? run == 0 || (Scramble((ulong)best, ~(ulong)run) & 1) == 0 : fraction > 0.5;
                    }
                    return best;
                }

                /// <summary>
                /// A number that depends on both arguments in no way that matters to anything: the same for the same two, and as good as random otherwise.
                /// </summary>
                private static ulong Scramble(ulong value, ulong salt)
                {
                    unchecked
                    {
                        value += (salt + 1) * 0x9E3779B97F4A7C15;
                        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9;
                        value = (value ^ (value >> 27)) * 0x94D049BB133111EB;
                        return value ^ (value >> 31);
                    }
                }

                /// <summary>
                /// Rounds the solution to whole numbers, and returns its cost if that is a real solution, or -1 if it is not.
                /// </summary>
                public long Check(long[] counts)
                {
                    // Only the rows of the nodes: a solution in whole numbers that meets those meets every cut.
                    long[] sums = new long[nodeRows];
                    long cost = 0;
                    for (int column = 0; column < Structural; column++)
                    {
                        long count = Math.Clamp((long)Math.Round(Math.Clamp(Value(column), -1.0, 1e12)), low[column], high[column]);
                        counts[column] = count;
                        cost += costs[column] * count;
                        for (int entry = entryStarts[column]; entry < entryStarts[column + 1]; entry++)
                        {
                            sums[entryRows[entry]] += entryCoefficients[entry] * count;
                        }
                    }
                    for (int row = 0; row < nodeRows; row++)
                    {
                        if (sums[row] < (row == Root ? 1 : 0))
                        {
                            return -1;
                        }
                    }
                    return cost;
                }

                /// <summary>
                /// A column that the bounds have not pinned to one value yet, to branch on when the solution is whole but could not be accepted or ruled out, or -1 if there is none.
                /// </summary>
                public int Unfixed(long[] counts, out long split)
                {
                    int best = -1;
                    for (int column = 0; column < Structural; column++)
                    {
                        if (low[column] < high[column] && (best < 0 || priorities[column] < priorities[best]))
                        {
                            best = column;
                        }
                    }
                    split = best < 0 ? 0 : counts[best] < high[best] ? counts[best] : counts[best] - 1;
                    return best;
                }

                /// <summary>
                /// Turns whole numbers of uses into a plan: from the target down, every Monster that is needed takes one of the uses that supply it.
                /// The rows guarantee that there is always one left to take.
                /// </summary>
                public PlanTree? BuildPlan(long[] counts)
                {
                    PlanTree plan = new(graph.gameData, graph.level);
                    SolverIndex index = graph.index;
                    long[] left = (long[])counts.Clone();
                    Stack<(int Node, int PlanNode)> open = new();
                    open.Push((Root, plan.Add(graph.nodeMonsters[Root], PlanTree.NoParent)));
                    while (open.Count > 0)
                    {
                        (int node, int planNode) = open.Pop();
                        if (inventoryColumns[node] >= 0 && left[inventoryColumns[node]] > 0)
                        {
                            left[inventoryColumns[node]]--;
                            plan.TakeFromInventory(planNode);
                            continue;
                        }
                        int recipe = -1;
                        for (int candidate = graph.nodeRecipeStarts[node]; candidate < graph.nodeRecipeEnds[node]; candidate++)
                        {
                            if (left[candidate] > 0)
                            {
                                recipe = candidate;
                                break;
                            }
                        }
                        if (recipe < 0)
                        {
                            if (acquireColumns[node] >= 0 && left[acquireColumns[node]] > 0)
                            {
                                left[acquireColumns[node]]--;
                                plan.Acquire(planNode);
                                continue;
                            }
                            if (scratchColumns[node] >= 0 && left[scratchColumns[node]] > 0)
                            {
                                left[scratchColumns[node]]--;
                                plan.ExpandFromScratch(planNode);
                                continue;
                            }
                            return null;
                        }
                        left[recipe]--;
                        int synthId = graph.recipeSynths[recipe];
                        plan.Synthesize(planNode, synthId);
                        int next = graph.recipeIngredientStarts[recipe];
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
                                open.Push((graph.recipeIngredients[next++], child));
                            }
                        }
                    }
                    return plan;
                }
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
            ///
            /// A search whose labels would need more than maxBits bits is not done: the more Monsters are tracked, the slower the label search gets. LabelBits tells the caller how many bits it was.
            /// </summary>
            public bool Improve(int costToBeat, int labelsPerNode, long maxWork, int goodEnough, int maxBits)
            {
                bool carry = tracked == null;
                tracked ??= new bool[nodeCount];
                for (int node = 0; node < nodeCount; node++)
                {
                    // A Monster with a price is one that plans want more of than the player owns. The prices may have changed since the last search.
                    tracked[node] |= nodeOwned[node] > 0 && (prices[node] > 0 || (carry && trackedMonsters[nodeMonsters[node]]));
                }
                int[] used = new int[nodeCount];
                Work = 0;
                Complete = false;
                Pruned = true;
                while (true)
                {
                    SlotLayout layout = new(this, tracked, costToBeat);
                    LabelBits = layout.Bits;
                    if (layout.Bits > maxBits)
                    {
                        // Too many tracked Monsters. This is a search for the count search.
                        return false;
                    }
                    PlanTree? plan = layout.Bits <= packedBits
                        ? SearchLabels<Bits128>(layout, costToBeat, labelsPerNode, maxWork - Work, goodEnough, used, out bool incomplete, out bool pruned)
                        : SearchLabels<BitsWide>(layout, costToBeat, labelsPerNode, maxWork - Work, goodEnough, used, out incomplete, out pruned);
                    if (plan == null && pricesTooHigh)
                    {
                        // The prices are too high for a label search (LabelSearch.PricesTooHigh). They only make a search faster, so the search is done without them,
                        // where no cost is more than it can hold unless a plan with it would be longer than a plan can be. The Monsters that are tracked stay tracked.
                        Array.Clear(prices);
                        continue;
                    }
                    if (plan == null)
                    {
                        Complete = !incomplete;
                        Pruned = pruned || layout.Clamped || costPruned;
                        return false;
                    }
                    bool feasible = true;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        if (used[node] > nodeOwned[node])
                        {
                            tracked[node] = true;
                            trackedMonsters[nodeMonsters[node]] = true;
                            feasible = false;
                        }
                    }
                    if (feasible)
                    {
                        Complete = !incomplete;
                        BestCost = plan.Cost;
                        BestPlan = plan;
                        return true;
                    }
                    if (Work >= maxWork)
                    {
                        return false;
                    }
                }
            }

            /// <summary>
            /// Runs one label search, with labels whose bits are of the given kind. Returns the plan of the cheapest label of the target, or null if there is none that beats costToBeat.
            /// </summary>
            private PlanTree? SearchLabels<TBits>(SlotLayout layout, int costToBeat, int labelsPerNode, long maxWork, int goodEnough, int[] used, out bool incomplete, out bool pruned)
                where TBits : struct, IBits<TBits>
            {
                LabelSearch<TBits> labels = new(this, layout, costToBeat, labelsPerNode, maxWork, goodEnough);
                pricesTooHigh = labels.PricesTooHigh;
                int rootLabel = pricesTooHigh ? -1 : labels.Run();
                Work += labels.Work;
                incomplete = labels.Incomplete || pricesTooHigh;
                pruned = labels.Pruned || pricesTooHigh;
                LabelsCapped |= labels.Capped;
                if (rootLabel < 0)
                {
                    return null;
                }
                PlanTree plan = new(gameData, level);
                Array.Clear(used);
                labels.AddToPlan(rootLabel, plan, plan.Add(nodeMonsters[Root], PlanTree.NoParent), used);
                return plan;
            }

            private static ulong RecipeKey(Span<int> ingredients)
            {
                ingredients.Sort();
                ulong key = 0;
                foreach (int ingredient in ingredients)
                {
                    key = (key << 16) | (uint)(ingredient + 1);
                }
                return key;
            }

            /// <summary>
            /// What a recipe turns into when the ingredient at the given position is left out: the recipe of the same Monster with the other ingredients (its fixed cost covers the missing one),
            /// DropToScratch if there are no other ingredients (the Monster's from-scratch plan takes the recipe's place), or DropImpossible.
            /// </summary>
            private int DropTarget(int recipe, int position)
            {
                if (dropTargets == null)
                {
                    dropTargets = new int[recipeIngredients.Length];
                    Array.Fill(dropTargets, NotComputed);
                    recipeIndex = [];
                    Span<int> sorted = stackalloc int[MaxIngredients];
                    for (int other = 0; other < recipeResults.Length; other++)
                    {
                        int count = recipeIngredientStarts[other + 1] - recipeIngredientStarts[other];
                        recipeIngredients.AsSpan(recipeIngredientStarts[other], count).CopyTo(sorted);
                        recipeIndex[(recipeResults[other], RecipeKey(sorted[..count]))] = other;
                    }
                }
                if (dropTargets[position] == NotComputed)
                {
                    Span<int> rest = stackalloc int[MaxIngredients];
                    int kept = 0;
                    for (int i = recipeIngredientStarts[recipe]; i < recipeIngredientStarts[recipe + 1]; i++)
                    {
                        if (i != position)
                        {
                            rest[kept++] = recipeIngredients[i];
                        }
                    }
                    int result = recipeResults[recipe];
                    dropTargets[position] = kept == 0
                        ? (nodeScratch[result] < Infinite ? DropToScratch : DropImpossible)
                        : (recipeIndex!.TryGetValue((result, RecipeKey(rest[..kept])), out int target) ? target : DropImpossible);
                }
                return dropTargets[position];
            }

            /// <summary>
            /// The value of the slot at the given position of a recipe (see LabelSearch): the most that it can cost to leave the slot empty, in actions. 0 if that costs nothing.
            /// A slot is left empty by using the recipe without that ingredient, or by making the ingredient some other way (makeCost), whichever is cheaper.
            /// The other slots of the recipe may be empty too, which changes the recipe that this ingredient is left out of. The value is the most expensive of those cases,
            /// so that any number of slots can be left empty for at most the sum of their values.
            /// </summary>
            private int SlotValue(int recipe, int position, bool[] trackedNodes, int makeCost)
            {
                int target = DropTarget(recipe, position);
                if (target == DropImpossible)
                {
                    return makeCost;
                }
                int result = recipeResults[recipe];
                long without = target == DropToScratch ? nodeScratch[result] : recipeCosts[target];
                int value = (int)Math.Max(0, (without - recipeCosts[recipe]) / Scale);
                int node = recipeIngredients[position];
                for (int other = recipeIngredientStarts[recipe]; other < recipeIngredientStarts[recipe + 1] && value < makeCost; other++)
                {
                    if (other == position || !trackedNodes[recipeIngredients[other]])
                    {
                        continue;
                    }
                    int smaller = DropTarget(recipe, other);
                    if (smaller >= 0)
                    {
                        int start = recipeIngredientStarts[smaller];
                        int same = Array.IndexOf(recipeIngredients, node, start, recipeIngredientStarts[smaller + 1] - start);
                        value = Math.Max(value, SlotValue(smaller, same, trackedNodes, makeCost));
                    }
                }
                return Math.Min(value, makeCost);
            }

            /// <summary>
            /// What the label search needs to know about the tracked Monsters: what every slot is worth, and where the counts of the slots are in a label's bits. See LabelSearch.
            /// </summary>
            private sealed class SlotLayout
            {
                /// <summary>
                /// The value of a slot that cannot be left empty: the plan has no other way to get that ingredient.
                /// </summary>
                public const int Mandatory = int.MaxValue;

                public SlotLayout(ReducedSearch graph, bool[] tracked, int costToBeat)
                {
                    int nodeCount = graph.nodeCount;
                    Tracked = tracked;

                    // What it costs to make each Monster without the tracked inventory.
                    int[] sources = new int[nodeCount];
                    ReplaceCosts = new int[nodeCount];
                    ReplaceOptions = new int[nodeCount];
                    for (int node = 0; node < nodeCount; node++)
                    {
                        sources[node] = graph.nodeOwned[node] > 0 && !tracked[node] ? 0 : Infinite;
                    }
                    graph.Relax(sources, ReplaceCosts, ReplaceOptions);

                    // The value of every slot, and per tracked Monster the different values that its slots have, highest first.
                    int positions = graph.recipeIngredients.Length;
                    PositionValues = new int[positions];
                    List<int>?[] levels = new List<int>?[nodeCount];
                    bool[] mandatory = new bool[nodeCount];
                    for (int recipe = 0; recipe < graph.recipeResults.Length; recipe++)
                    {
                        for (int position = graph.recipeIngredientStarts[recipe]; position < graph.recipeIngredientStarts[recipe + 1]; position++)
                        {
                            int node = graph.recipeIngredients[position];
                            if (!tracked[node])
                            {
                                continue;
                            }
                            int value = graph.SlotValue(recipe, position, tracked, ReplaceCosts[node] < Infinite ? ReplaceCosts[node] / Scale : Mandatory);
                            PositionValues[position] = value;
                            if (value == Mandatory)
                            {
                                mandatory[node] = true;
                            }
                            else if (value > 0 && !(levels[node] ??= []).Contains(value))
                            {
                                levels[node]!.Add(value);
                            }
                        }
                    }

                    // One field per value, and one for the slots that cannot be left empty. A field is as wide as the Monster's limit needs, plus a spare bit. Fields do not cross 64 bit words.
                    NodeFields = new int[nodeCount + 1];
                    NodeCaps = new int[nodeCount];
                    NodePrices = new int[nodeCount];
                    int[] tops = new int[nodeCount];
                    List<int> shifts = [];
                    List<ulong> masks = [];
                    List<int> caps = [];
                    List<int> values = [];
                    List<int> weights = [];
                    List<long> coefficients = [];
                    int bit = 0;
                    for (int node = 0; node < nodeCount; node++)
                    {
                        NodeFields[node] = shifts.Count;
                        if (!tracked[node])
                        {
                            continue;
                        }
                        // A plan of fewer than costToBeat actions has fewer than 3 * costToBeat + 1 leaves, so it can never use more than that.
                        int cap = costToBeat == Unobtainable ? graph.nodeOwned[node] : (int)Math.Min(graph.nodeOwned[node], (3L * costToBeat) + 1);
                        Clamped |= cap < graph.nodeOwned[node];
                        int width = 33 - BitOperations.LeadingZeroCount((uint)cap);
                        List<int> nodeLevels = levels[node] ?? [];
                        nodeLevels.Sort();
                        nodeLevels.Reverse();
                        tops[node] = nodeLevels.Count > 0 ? nodeLevels[0] : 0;
                        // A price above what the Monster's best slot is worth is pointless: no plan would pay it. It can only be needed where a slot cannot be left empty.
                        int price = mandatory[node] ? graph.prices[node] : (int)Math.Min(graph.prices[node], (long)tops[node] * Scale);
                        NodeCaps[node] = cap;
                        NodePrices[node] = price;
                        Refund += (long)price * cap;
                        for (int level = mandatory[node] ? -1 : 0; level < nodeLevels.Count; level++)
                        {
                            if ((bit & 63) + width > 64)
                            {
                                bit = (bit | 63) + 1;
                            }
                            shifts.Add(bit);
                            masks.Add((1UL << width) - 1);
                            caps.Add(cap);
                            bit += width;
                            MaxWidth = Math.Max(MaxWidth, width);
                            if (level < 0)
                            {
                                // A slot that cannot be left empty costs the price. Its cost and its other fields account for the part of that up to the top value.
                                values.Add(Mandatory);
                                weights.Add(0);
                                coefficients.Add(Math.Max(0, price - ((long)tops[node] * Scale)));
                            }
                            else
                            {
                                int next = level + 1 < nodeLevels.Count ? nodeLevels[level + 1] : 0;
                                values.Add(nodeLevels[level]);
                                weights.Add(nodeLevels[level] - next);
                                coefficients.Add(-Math.Max(0, ((long)nodeLevels[level] * Scale) - Math.Max((long)next * Scale, price)));
                            }
                        }
                    }
                    NodeFields[nodeCount] = shifts.Count;
                    Bits = bit;
                    FieldShifts = shifts.ToArray();
                    FieldMasks = masks.ToArray();
                    FieldCaps = caps.ToArray();
                    FieldValues = values.ToArray();
                    FieldWeights = weights.ToArray();
                    FieldCoefficients = coefficients.ToArray();

                    // What a slot adds to a label's cost and to its key (see LabelSearch), and per Monster the lowest key of its slots.
                    PositionCosts = new int[positions];
                    PositionKeys = new long[positions];
                    SourceKeys = new long[nodeCount];
                    Array.Fill(SourceKeys, long.MaxValue);
                    for (int position = 0; position < positions; position++)
                    {
                        int value = PositionValues[position];
                        if (value > 0)
                        {
                            int node = graph.recipeIngredients[position];
                            PositionCosts[position] = value == Mandatory ? tops[node] : value;
                            PositionKeys[position] = value == Mandatory ? NodePrices[node] : Math.Min((long)value * Scale, NodePrices[node]);
                            SourceKeys[node] = Math.Min(SourceKeys[node], PositionKeys[position]);
                        }
                    }
                }

                public bool[] Tracked { get; }

                public int[] ReplaceCosts { get; }

                public int[] ReplaceOptions { get; }

                /// <summary>
                /// Per ingredient position of every recipe: the value of the slot there. 0 where there is none: the ingredient is not tracked, or leaving it out costs nothing.
                /// </summary>
                public int[] PositionValues { get; }

                public int[] PositionCosts { get; }

                public long[] PositionKeys { get; }

                public long[] SourceKeys { get; }

                /// <summary>
                /// The fields of node n are NodeFields[n] up to NodeFields[n + 1]: first the one for slots that cannot be left empty, if it has any, then one per slot value, highest value first.
                /// </summary>
                public int[] NodeFields { get; }

                public int[] NodeCaps { get; }

                public int[] NodePrices { get; }

                public int[] FieldShifts { get; }

                public ulong[] FieldMasks { get; }

                public int[] FieldCaps { get; }

                /// <summary>
                /// The slot value that the field counts: it holds the number of slots that are worth at least this much. Mandatory for the field of the slots that cannot be left empty.
                /// </summary>
                public int[] FieldValues { get; }

                /// <summary>
                /// The difference between the field's value and the next lower one. The sum of weight * count over a Monster's fields is the total value of its slots.
                /// </summary>
                public int[] FieldWeights { get; }

                /// <summary>
                /// What one more slot in the field adds to a label's key, scaled. For a field that counts slots by value, that is minus the part of the field's weight that lies above the Monster's price.
                /// </summary>
                public long[] FieldCoefficients { get; }

                /// <summary>
                /// The number of bits of the widest field.
                /// </summary>
                public int MaxWidth { get; }

                public long Refund { get; }

                public int Bits { get; }

                /// <summary>
                /// True if the cost to beat made the limit of a Monster lower than what the player owns.
                /// </summary>
                public bool Clamped { get; }
            }

            /// <summary>
            /// The bits of a label: a row of small counters ("fields"), each with a spare top bit, so that whole rows can be added and compared at once.
            /// </summary>
            private interface IBits<TSelf> : IEquatable<TSelf>
                where TSelf : struct, IBits<TSelf>
            {
                static abstract TSelf Zero(int bits);

                static abstract TSelf Add(TSelf left, TSelf right);

                static abstract TSelf AddField(TSelf bits, int shift, ulong amount);

                static abstract TSelf SubtractField(TSelf bits, int shift, ulong amount);

                static abstract ulong Field(TSelf bits, int shift, ulong mask);

                /// <summary>
                /// True if every field of bits is at most the matching field of limits. Guards has the spare bit of every field set.
                /// Subtracting from the limits with their spare bits set borrows from a spare bit exactly where a field is too large.
                /// </summary>
                static abstract bool Within(TSelf bits, TSelf limits, TSelf guards);

                /// <summary>
                /// Finds the fields of bits that are greater than the matching field of limits. Writes the positions of their spare bits to positions, and returns how many there are.
                /// </summary>
                static abstract int Excess(TSelf bits, TSelf limits, TSelf guards, int[] positions);

                /// <summary>
                /// Lowers every field of bits that is above the matching field of limits to that limit. False, and nothing changes, if one of those fields is a hard one (its spare bit is set in hard).
                /// Steps is the width of the widest field, less 1.
                /// </summary>
                static abstract bool Saturate(ref TSelf bits, TSelf limits, TSelf guards, TSelf hard, int steps);
            }

            /// <summary>
            /// Up to 128 bits. This is what almost every search uses.
            /// </summary>
            private readonly struct Bits128(UInt128 value) : IBits<Bits128>
            {
                public const int Capacity = 128;

                private readonly UInt128 value = value;

                public static Bits128 Zero(int bits) => default;

                public static Bits128 Add(Bits128 left, Bits128 right) => new(left.value + right.value);

                public static Bits128 AddField(Bits128 bits, int shift, ulong amount) => new(bits.value + ((UInt128)amount << shift));

                public static Bits128 SubtractField(Bits128 bits, int shift, ulong amount) => new(bits.value - ((UInt128)amount << shift));

                public static ulong Field(Bits128 bits, int shift, ulong mask) => unchecked((ulong)(bits.value >> shift)) & mask;

                public static bool Within(Bits128 bits, Bits128 limits, Bits128 guards) => (((limits.value | guards.value) - bits.value) & guards.value) == guards.value;

                public static int Excess(Bits128 bits, Bits128 limits, Bits128 guards, int[] positions)
                {
                    UInt128 over = ~((limits.value | guards.value) - bits.value) & guards.value;
                    if (over == UInt128.Zero)
                    {
                        return 0;
                    }
                    ulong low = unchecked((ulong)over);
                    ulong high = (ulong)(over >> 64);
                    int count = 0;
                    while (low != 0)
                    {
                        positions[count++] = BitOperations.TrailingZeroCount(low);
                        low &= low - 1;
                    }
                    while (high != 0)
                    {
                        positions[count++] = 64 + BitOperations.TrailingZeroCount(high);
                        high &= high - 1;
                    }
                    return count;
                }

                public static bool Saturate(ref Bits128 bits, Bits128 limits, Bits128 guards, Bits128 hard, int steps)
                {
                    // The spare bits of the fields that are within their limit.
                    UInt128 within = ((limits.value | guards.value) - bits.value) & guards.value;
                    if (within == guards.value)
                    {
                        return true;
                    }
                    if (((within ^ guards.value) & hard.value) != UInt128.Zero)
                    {
                        return false;
                    }
                    // Spread every one of those spare bits down over its own field. The spare bit of the field below stops it.
                    UInt128 keep = within;
                    for (int i = 0; i < steps; i++)
                    {
                        keep |= (keep >> 1) & ~guards.value;
                    }
                    bits = new Bits128((bits.value & keep) | (limits.value & ~keep));
                    return true;
                }

                public bool Equals(Bits128 other) => value == other.value;

                public override bool Equals(object? obj) => obj is Bits128 other && Equals(other);

                public override int GetHashCode() => value.GetHashCode();
            }

            /// <summary>
            /// Any number of bits, for searches with more tracked Monsters than fit in 128 bits. Slower, because every value is an array.
            /// </summary>
            private readonly struct BitsWide(ulong[] words) : IBits<BitsWide>
            {
                private readonly ulong[] words = words;

                public static BitsWide Zero(int bits) => new(new ulong[(bits + 63) / 64]);

                public static BitsWide Add(BitsWide left, BitsWide right)
                {
                    ulong[] sum = new ulong[left.words.Length];
                    for (int i = 0; i < sum.Length; i++)
                    {
                        sum[i] = left.words[i] + right.words[i];
                    }
                    return new BitsWide(sum);
                }

                public static BitsWide AddField(BitsWide bits, int shift, ulong amount)
                {
                    ulong[] copy = (ulong[])bits.words.Clone();
                    copy[shift >> 6] += amount << (shift & 63);
                    return new BitsWide(copy);
                }

                public static BitsWide SubtractField(BitsWide bits, int shift, ulong amount)
                {
                    ulong[] copy = (ulong[])bits.words.Clone();
                    copy[shift >> 6] -= amount << (shift & 63);
                    return new BitsWide(copy);
                }

                public static ulong Field(BitsWide bits, int shift, ulong mask) => (bits.words[shift >> 6] >> (shift & 63)) & mask;

                public static bool Within(BitsWide bits, BitsWide limits, BitsWide guards)
                {
                    for (int i = 0; i < bits.words.Length; i++)
                    {
                        if ((((limits.words[i] | guards.words[i]) - bits.words[i]) & guards.words[i]) != guards.words[i])
                        {
                            return false;
                        }
                    }
                    return true;
                }

                public static int Excess(BitsWide bits, BitsWide limits, BitsWide guards, int[] positions)
                {
                    int count = 0;
                    for (int i = 0; i < bits.words.Length; i++)
                    {
                        ulong over = ~((limits.words[i] | guards.words[i]) - bits.words[i]) & guards.words[i];
                        while (over != 0)
                        {
                            positions[count++] = (64 * i) + BitOperations.TrailingZeroCount(over);
                            over &= over - 1;
                        }
                    }
                    return count;
                }

                public static bool Saturate(ref BitsWide bits, BitsWide limits, BitsWide guards, BitsWide hard, int steps)
                {
                    if (Within(bits, limits, guards))
                    {
                        return true;
                    }
                    ulong[] result = new ulong[bits.words.Length];
                    for (int i = 0; i < result.Length; i++)
                    {
                        ulong within = ((limits.words[i] | guards.words[i]) - bits.words[i]) & guards.words[i];
                        if (((within ^ guards.words[i]) & hard.words[i]) != 0)
                        {
                            return false;
                        }
                        ulong keep = within;
                        for (int step = 0; step < steps; step++)
                        {
                            keep |= (keep >> 1) & ~guards.words[i];
                        }
                        result[i] = (bits.words[i] & keep) | (limits.words[i] & ~keep);
                    }
                    bits = new BitsWide(result);
                    return true;
                }

                public bool Equals(BitsWide other) => words.AsSpan().SequenceEqual(other.words);

                public override bool Equals(object? obj) => obj is BitsWide other && Equals(other);

                public override int GetHashCode()
                {
                    HashCode hash = new();
                    foreach (ulong word in words)
                    {
                        hash.Add(word);
                    }
                    return hash.ToHashCode();
                }
            }

            /// <summary>
            /// Finds the cheapest plan when the tracked owned Monsters are limited to what the player owns, by dynamic programming over "labels".
            ///
            /// Slots. Wherever a plan takes a tracked Monster X from the inventory, it could also do without it: use the recipe that has another ingredient in X's place,
            /// or make X some other way. Such a place is a "slot" for X, and what doing without X costs there is the slot's value.
            /// So a plan does not have to decide where the owned Monsters go while it is being put together. It is priced as if all of its slots were empty,
            /// and in the end the player's X go into the most valuable slots for X, as many as the player owns. Each one takes the slot's value off the cost.
            ///
            /// A label says: this Monster can be made for this many actions with all slots empty, and the plan for it has these slots.
            /// Labels are combined bottom up: a finished label is combined, through every recipe its Monster is an ingredient of,
            /// with the finished labels of the other ingredients, which creates labels for the recipe's result.
            /// Of a Monster's slots only the most valuable ones can ever be filled, as many as the player owns. So that is all a label keeps of them,
            /// and the number of labels does not depend on how long the plan is.
            ///
            /// Two things keep the number of labels down:
            /// 1. Order. Labels are finished in order of "the least that a whole plan around this label can cost" (the label's cost, less what its slots are worth beyond the prices of TunePrices,
            ///    plus the cheapest possible rest of the plan, priced the same way).
            ///    So the search never looks at a label that cannot be part of a plan that is cheaper than the best plan found so far, and it can stop at the first label that is too expensive.
            /// 2. Dominance. Label A makes label B (of the same Monster) pointless if A is at least as cheap as B, even after paying for every slot that B has and A lacks.
            ///    Whatever plan B is part of, A fits in its place and the result is at least as cheap.
            ///
            /// A label's slots are stored as counts: for every tracked Monster and every value v that its slots can have, the number of slots worth at least v, at most the number the player owns.
            /// The counts are packed into bit fields, each with a spare top bit. That makes adding the slots of two labels, and testing whether one label has all the slots of another, single operations.
            /// </summary>
            private sealed class LabelSearch<TBits>
                where TBits : struct, IBits<TBits>
            {
                private readonly record struct Candidate(int Node, int Option, int Cost, int Slots, int Filled, TBits Profile, long Key, int Child0, int Child1, int Child2, int Child3);

                /// <summary>
                /// One or two ingredients of a recipe with their labels chosen: what they cost together, and their slots. See CombineHalves.
                /// </summary>
                private readonly record struct Half(int Cost, int Filled, long Key, TBits Profile, int First, int Second);

                /// <summary>
                /// The order in which candidates become labels: lowest bound first. That is what makes the search correct.
                /// Among equal bounds, which are very common: the Monster closest to the target first, so that complete plans turn up as early as possible,
                /// then the cheapest label, then the one with the most slots, so that a label is finished before the labels that it makes pointless.
                /// </summary>
                private readonly struct Priority(long bound, long context, int cost, int slots) : IComparable<Priority>
                {
                    public long Bound { get; } = bound;

                    private long Context { get; } = context;

                    private int Cost { get; } = cost;

                    private int Slots { get; } = slots;

                    public int CompareTo(Priority other) =>
                        Bound != other.Bound ? Bound.CompareTo(other.Bound)
                        : Context != other.Context ? Context.CompareTo(other.Context)
                        : Cost != other.Cost ? Cost.CompareTo(other.Cost)
                        : other.Slots.CompareTo(Slots);
                }

                private const long Unreachable = long.MaxValue;
                private const int MaxLabelCost = 1 << 28;
                private const int EnqueueWork = 8;
                private const int FromLabel = 0;
                private const int FromInventory = 1;
                private const int Made = 2;
                private const int LeftOut = 3;

                private readonly ReducedSearch graph;
                private readonly SlotLayout layout;
                private readonly bool[] tracked;
                private readonly int fieldCount;
                private readonly bool anyMandatory;
                private readonly int smallestWeight = int.MaxValue;
                private readonly TBits zero;
                private readonly TBits limits;
                private readonly TBits guards;
                private readonly TBits hard;
                private readonly TBits full;
                private readonly int[] spareBitFields;
                private readonly int[] excess;
                private readonly int[] fullCosts;
                private readonly TBits[] positionProfiles;
                private readonly long[] positionMinKeys;
                private readonly int[] minCosts;
                private readonly long[] contexts;
                private readonly bool solvable;

                private readonly List<int> labelNodes = [];
                private readonly List<int> labelCosts = [];
                private readonly List<int> labelOptions = [];
                private readonly List<TBits> labelProfiles = [];
                private readonly List<long> labelKeys = [];
                private readonly List<int> labelFilled = [];
                private readonly List<int> labelChildStarts = [];
                private readonly List<int> labelChildren = [];
                private readonly List<int>[] finalLabels;
                private readonly List<int>[] dominators;
                private readonly int[] wideRecipes;
                private readonly int[] halfPositions;
                private readonly List<Half>?[] halves;
                private readonly PriorityQueue<Candidate, Priority> candidates = new();
                private readonly Dictionary<(int Node, TBits Profile), int> cheapestQueued = [];
                private readonly int[] chosen = new int[MaxIngredients];
                private readonly List<(int Node, int Value)> planSlots = [];
                private bool[] filled = [];
                private int nextSlot;
                // What AddToPlan has still to read: labels with the plan node that each one is for, and Monsters that are made without the tracked inventory. Empty between calls.
                private Stack<(int Label, int PlanNode)>? openLabels;
                private Stack<(int Node, int PlanNode)>? openReplacements;
                private readonly int labelsPerNode;
                private readonly long maxWork;
                private readonly int goodEnough;
                private int best;
                private int bestLabel = -1;

                public LabelSearch(ReducedSearch graph, SlotLayout layout, int costToBeat, int labelsPerNode, long maxWork, int goodEnough)
                {
                    this.graph = graph;
                    this.layout = layout;
                    this.labelsPerNode = labelsPerNode;
                    this.maxWork = maxWork;
                    this.goodEnough = goodEnough;
                    tracked = layout.Tracked;
                    // Where there is no plan to beat, a plan still has to be short enough to be one (MaxPlanLength).
                    best = Math.Min(costToBeat, MaxActions);
                    int nodeCount = graph.nodeCount;
                    finalLabels = new List<int>[nodeCount];
                    dominators = new List<int>[nodeCount];
                    fullCosts = new int[nodeCount];
                    for (int node = 0; node < nodeCount; node++)
                    {
                        finalLabels[node] = [];
                        dominators[node] = [];
                        fullCosts[node] = int.MaxValue;
                    }

                    fieldCount = layout.FieldShifts.Length;
                    zero = TBits.Zero(layout.Bits);
                    limits = zero;
                    guards = zero;
                    hard = zero;
                    full = zero;
                    spareBitFields = new int[layout.Bits];
                    excess = new int[fieldCount];
                    for (int field = 0; field < fieldCount; field++)
                    {
                        spareBitFields[layout.FieldShifts[field] + BitOperations.Log2(layout.FieldMasks[field])] = field;
                        limits = TBits.AddField(limits, layout.FieldShifts[field], (ulong)layout.FieldCaps[field]);
                        guards = TBits.AddField(guards, layout.FieldShifts[field], (layout.FieldMasks[field] >> 1) + 1);
                        if (layout.FieldValues[field] == SlotLayout.Mandatory)
                        {
                            anyMandatory = true;
                            hard = TBits.AddField(hard, layout.FieldShifts[field], (layout.FieldMasks[field] >> 1) + 1);
                        }
                        else
                        {
                            smallestWeight = Math.Min(smallestWeight, layout.FieldWeights[field]);
                            full = TBits.AddField(full, layout.FieldShifts[field], (ulong)layout.FieldCaps[field]);
                        }
                    }

                    // What a slot adds to a label's bits: one in every field of its Monster that counts slots of its value.
                    int positions = graph.recipeIngredients.Length;
                    positionProfiles = new TBits[positions];
                    for (int position = 0; position < positions; position++)
                    {
                        positionProfiles[position] = zero;
                        int value = layout.PositionValues[position];
                        if (value > 0)
                        {
                            int node = graph.recipeIngredients[position];
                            for (int field = layout.NodeFields[node]; field < layout.NodeFields[node + 1]; field++)
                            {
                                if (layout.FieldValues[field] <= value)
                                {
                                    positionProfiles[position] = TBits.AddField(positionProfiles[position], layout.FieldShifts[field], 1);
                                }
                            }
                        }
                    }

                    // The cheapest priced cost of every node, and from that the cheapest priced cost of the rest of a plan around every node ("context").
                    int[] sources = new int[nodeCount];
                    contexts = new long[nodeCount];
                    for (int node = 0; node < nodeCount; node++)
                    {
                        sources[node] = graph.nodeOwned[node] > 0 ? (tracked[node] ? layout.NodePrices[node] : 0) : Infinite;
                        contexts[node] = Unreachable;
                    }
                    minCosts = new int[nodeCount];
                    graph.Relax(sources, minCosts, new int[nodeCount]);
                    solvable = minCosts[Root] < Infinite;
                    // Some recipe costs more at these prices than a cost can hold, so it counts as one that cannot be used, while a plan of that cost could still be one
                    // that the search is after. A search with these prices would leave such plans out without knowing it. (It takes a search that has no plan to beat yet,
                    // in a game where costs double from one Monster to the next.)
                    PricesTooHigh = graph.relaxOverflowed && Threshold >= Infinite;
                    positionMinKeys = new long[positions];
                    for (int position = 0; position < positions; position++)
                    {
                        long key = minCosts[graph.recipeIngredients[position]];
                        positionMinKeys[position] = layout.PositionValues[position] > 0 ? Math.Min(key, layout.PositionKeys[position]) : key;
                    }

                    // Recipes with more than 2 ingredients are put together in two halves (see CombineHalves). The ingredient with the most expensive plans shares a half with the one with the cheapest,
                    // and of 3 ingredients the most expensive one is a half on its own: expensive plans are the ones that come in many variations.
                    wideRecipes = new int[graph.recipeResults.Length];
                    List<int> order = [];
                    Span<int> sorted = stackalloc int[MaxIngredients];
                    for (int recipe = 0; recipe < wideRecipes.Length; recipe++)
                    {
                        int start = graph.recipeIngredientStarts[recipe];
                        int count = graph.recipeIngredientStarts[recipe + 1] - start;
                        wideRecipes[recipe] = -1;
                        if (count <= 2)
                        {
                            continue;
                        }
                        wideRecipes[recipe] = order.Count / MaxIngredients;
                        for (int i = 0; i < count; i++)
                        {
                            int position = start + i;
                            int at = i;
                            while (at > 0 && minCosts[graph.recipeIngredients[sorted[at - 1]]] < minCosts[graph.recipeIngredients[position]])
                            {
                                sorted[at] = sorted[at - 1];
                                at--;
                            }
                            sorted[at] = position;
                        }
                        order.AddRange(count == MaxIngredients ? [sorted[0], sorted[3], sorted[1], sorted[2]] : [sorted[1], sorted[2], sorted[0], -1]);
                    }
                    halfPositions = order.ToArray();
                    halves = new List<Half>?[halfPositions.Length / 2];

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
                                possible = positionMinKeys[i] < Infinite;
                                total += positionMinKeys[i];
                            }
                            for (int i = graph.recipeIngredientStarts[recipe]; i < graph.recipeIngredientStarts[recipe + 1] && possible; i++)
                            {
                                int ingredient = graph.recipeIngredients[i];
                                if (total - positionMinKeys[i] < contexts[ingredient])
                                {
                                    contexts[ingredient] = total - positionMinKeys[i];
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
                /// True if the search skipped something: it ran into the work limit or into the limit on labels per Monster. Its result is then not proven to be the best.
                /// </summary>
                public bool Incomplete { get; private set; }

                /// <summary>
                /// True if the search left something out because it would have cost too much. If not, the cost to beat made no difference to what the search found.
                /// </summary>
                public bool Pruned { get; private set; }

                /// <summary>
                /// True if the search left out a plan because its cost is more than a label can hold (TooCostly). Such a search is incomplete, and one with more labels per Monster would be too.
                /// </summary>
                public bool Capped { get; private set; }

                /// <summary>
                /// True if the prices of the owned Monsters are too high for this search to be complete: the search is not to be run, and one without prices is (see ReducedSearch.Improve).
                /// </summary>
                public bool PricesTooHigh { get; }

                /// <summary>
                /// True if a cost is more than a label can hold, in which case the search is no longer complete.
                ///
                /// The cost of a label is the cost of its plan with all slots empty: with every Monster that the plan takes from the tracked inventory made some other way.
                /// That has little to do with what the plan costs. A slot can be worth thousands of actions, so a plan of a few hundred actions that takes a hundred Monsters from the inventory
                /// can have a label that costs more than any plan does. So the limit is not the one on plans (MaxActions), which is what it was once, with the result that the search left out
                /// such plans without a word and went on to prove a longer one. It is the most for which the sums of four costs are still an int. An inventory that gets there is not a player's:
                /// a few thousand Monsters, each of them hundreds of thousands of actions to make, and all of them in one plan.
                /// </summary>
                private bool TooCostly(int cost)
                {
                    if (cost < MaxLabelCost)
                    {
                        return false;
                    }
                    Capped = true;
                    Incomplete = true;
                    return true;
                }

                /// <summary>
                /// The highest bound that a label may have, to still be part of a plan that beats the best plan so far.
                /// </summary>
                private long Threshold => ((long)(best - 1) * Scale) + layout.Refund;

                private int Field(TBits bits, int field) => (int)TBits.Field(bits, layout.FieldShifts[field], layout.FieldMasks[field]);

                /// <summary>
                /// What a plan really costs: its cost with all slots empty, less the value of the slots that the player's Monsters go into.
                /// </summary>
                private int FilledCost(int cost, TBits profile)
                {
                    long total = cost;
                    for (int field = 0; field < fieldCount; field++)
                    {
                        total -= (long)layout.FieldWeights[field] * Field(profile, field);
                    }
                    return (int)total;
                }

                /// <summary>
                /// True if a finished label of the node makes a label with this cost and these slots pointless.
                /// </summary>
                private bool IsDominated(int node, int cost, int filled, long key, TBits profile)
                {
                    // Most labels are made pointless by one of a few strong labels. Those are kept at the front of the list, so that they are tried first.
                    // A label can only make another pointless if it is no more expensive, both with all slots empty and with all slots filled. That rules out most pairs without a look at the slots.
                    List<int> nodeLabels = dominators[node];
                    for (int i = 0; i < nodeLabels.Count; i++)
                    {
                        int other = nodeLabels[i];
                        if (labelCosts[other] <= cost && labelFilled[other] <= filled && labelKeys[other] <= key && Dominates(labelCosts[other], labelProfiles[other], cost, profile))
                        {
                            Work += i + 1;
                            nodeLabels.RemoveAt(i);
                            nodeLabels.Insert(0, other);
                            return true;
                        }
                    }
                    Work += nodeLabels.Count;
                    return false;
                }

                /// <summary>
                /// True if plans with the first cost and slots make plans (for the same thing) with the second cost and slots pointless:
                /// the first is at least as cheap, even after paying for every slot that the second has and the first lacks.
                /// </summary>
                private bool Dominates(int cost, TBits profile, int otherCost, TBits otherProfile)
                {
                    int budget = otherCost - cost;
                    if (budget < 0)
                    {
                        return false;
                    }
                    if (anyMandatory)
                    {
                        // A slot that cannot be left empty is no asset: there the first may not have more.
                        int more = TBits.Excess(profile, otherProfile, guards, excess);
                        for (int i = 0; i < more; i++)
                        {
                            if (layout.FieldValues[spareBitFields[excess[i]]] == SlotLayout.Mandatory)
                            {
                                return false;
                            }
                        }
                    }
                    // The fields in which the first has fewer slots. Each of those slots has to be paid for.
                    int count = TBits.Excess(otherProfile, profile, guards, excess);
                    if (count == 0)
                    {
                        return true;
                    }
                    if (!anyMandatory && (long)count * smallestWeight > budget)
                    {
                        return false;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        int field = spareBitFields[excess[i]];
                        if (layout.FieldValues[field] == SlotLayout.Mandatory)
                        {
                            continue;
                        }
                        long charge = (long)(Field(otherProfile, field) - Field(profile, field)) * layout.FieldWeights[field];
                        if (charge > budget)
                        {
                            return false;
                        }
                        budget -= (int)charge;
                    }
                    return true;
                }

                /// <summary>
                /// Makes a candidate for a label, unless it is certain to be pointless. The key that is passed in may be too low, never too high. The real key is only computed for the few candidates that get that far.
                /// </summary>
                private void Queue(int node, int cost, int option, TBits profile, long lowKey, int child0 = -1, int child1 = -1, int child2 = -1, int child3 = -1)
                {
                    if (contexts[node] == Unreachable)
                    {
                        return;
                    }
                    if (contexts[node] + lowKey > Threshold)
                    {
                        Pruned = true;
                        return;
                    }
                    if (cheapestQueued.TryGetValue((node, profile), out int queued) && queued <= cost)
                    {
                        return;
                    }
                    long key = (long)cost * Scale;
                    long filled = cost;
                    int slots = 0;
                    for (int field = 0; field < fieldCount; field++)
                    {
                        int count = Field(profile, field);
                        key += layout.FieldCoefficients[field] * count;
                        filled -= (long)layout.FieldWeights[field] * count;
                        slots += count;
                    }
                    long bound = contexts[node] + key;
                    if (bound > Threshold)
                    {
                        Pruned = true;
                        return;
                    }
                    cheapestQueued[(node, profile)] = cost;
                    // The label that stands for "a slot" is no plan for its Monster (see Run), so it is not one that has every slot either.
                    // It would pass for one where no slot has a value, which is where every slot is one that cannot be left empty.
                    if (cost < fullCosts[node] && profile.Equals(full) && !(option == OptionSource && tracked[node]))
                    {
                        fullCosts[node] = cost;
                    }
                    Work += EnqueueWork;
                    candidates.Enqueue(new Candidate(node, option, cost, slots, (int)filled, profile, key, child0, child1, child2, child3), new Priority(bound, contexts[node], cost, slots));
                }

                /// <summary>
                /// Returns the cheapest label of the target that costs less than the cost to beat, or -1 if there is none.
                /// </summary>
                public int Run()
                {
                    if (!solvable)
                    {
                        return -1;
                    }
                    for (int node = 0; node < graph.nodeCount; node++)
                    {
                        if (tracked[node])
                        {
                            // The label that stands for "a slot". Its cost and slots depend on the recipe that it is used in, see Combine.
                            // A tracked Monster needs no other labels without slots: making it some other way is what an empty slot is.
                            if (layout.SourceKeys[node] != long.MaxValue)
                            {
                                Queue(node, 0, OptionSource, zero, layout.SourceKeys[node]);
                            }
                            continue;
                        }
                        if (graph.nodeOwned[node] > 0)
                        {
                            Queue(node, 0, OptionSource, zero, 0);
                        }
                        if (graph.nodeAcquirable[node])
                        {
                            Queue(node, 1, OptionAcquire, zero, Scale);
                        }
                        if (graph.nodeScratch[node] < Infinite)
                        {
                            Queue(node, graph.nodeScratch[node] / Scale, OptionScratch, zero, graph.nodeScratch[node]);
                        }
                    }

                    while (candidates.TryDequeue(out Candidate candidate, out Priority priority) && priority.Bound <= Threshold)
                    {
                        if (Work >= maxWork)
                        {
                            Incomplete = true;
                            break;
                        }
                        int node = candidate.Node;
                        if (cheapestQueued[(node, candidate.Profile)] != candidate.Cost)
                        {
                            continue;
                        }
                        bool slot = candidate.Option == OptionSource && tracked[node];
                        if (finalLabels[node].Count >= labelsPerNode)
                        {
                            // The Monster has all the labels that this search allows it. This one might have been pointless anyway, but finding that out is the expensive part.
                            Incomplete = true;
                            continue;
                        }
                        bool dominated = !slot && ((tracked[node] && candidate.Slots == 0) || IsDominated(node, candidate.Cost, candidate.Filled, candidate.Key, candidate.Profile));
                        if (dominated)
                        {
                            continue;
                        }

                        int label = labelNodes.Count;
                        labelNodes.Add(node);
                        labelCosts.Add(candidate.Cost);
                        labelOptions.Add(candidate.Option);
                        labelProfiles.Add(candidate.Profile);
                        labelKeys.Add(candidate.Key);
                        labelFilled.Add(candidate.Filled);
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
                        if (!slot)
                        {
                            dominators[node].Add(label);
                        }
                        if (node == Root)
                        {
                            // A plan. It is not expanded: a plan that makes the target on the way to the target is never the cheapest.
                            int cost = candidate.Filled;
                            if (cost < best)
                            {
                                best = cost;
                                bestLabel = label;
                                if (best <= goodEnough)
                                {
                                    // No plan is cheaper than this, so there is nothing left to look for.
                                    break;
                                }
                            }
                            else
                            {
                                // A plan that costs too much to be one that this search is after, and that the threshold let through all the same: the threshold allows for every
                                // Monster that the player owns, and this plan takes fewer. It is left out like everything else that costs too much, and the search has to say so.
                                // It did not, for as long as it existed: a search for plans below a goal that met nothing but such a plan reported that it had left nothing out,
                                // which the caller takes to mean that no plan is cheaper than the best one so far, and the best one so far was proven to be the shortest.
                                Pruned = true;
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
                            if (finalLabels[result].Count >= labelsPerNode)
                            {
                                Incomplete = true;
                                continue;
                            }
                            long keyLimit = Threshold - contexts[result];
                            int start = graph.recipeIngredientStarts[recipe];
                            int end = graph.recipeIngredientStarts[recipe + 1];
                            for (int position = start; position < end; position++)
                            {
                                if (graph.recipeIngredients[position] != node)
                                {
                                    continue;
                                }
                                if (end - start <= 2)
                                {
                                    Combine(recipe, start, position, label, graph.recipeCosts[recipe] / Scale, zero, graph.recipeCosts[recipe], keyLimit);
                                }
                                else
                                {
                                    CombineHalves(recipe, position, label, keyLimit);
                                }
                            }
                        }
                    }
                    return bestLabel;
                }

                /// <summary>
                /// Creates the labels of a recipe's result that use the new label at the given ingredient position, by choosing a finished label for every other ingredient.
                /// Where the same Monster is an ingredient more than once, earlier positions only take older labels, so that every combination is created exactly once.
                /// The labels of a Monster are finished in order of their key, so the loop can stop at the first label that makes the combination too expensive.
                /// The key of a combination is at least the sum of the keys of its parts. Forgetting slots that can never be filled only raises it.
                /// </summary>
                private void Combine(int recipe, int current, int position, int newLabel, int cost, TBits profile, long lowKey, long keyLimit)
                {
                    int start = graph.recipeIngredientStarts[recipe];
                    int end = graph.recipeIngredientStarts[recipe + 1];
                    int result = graph.recipeResults[recipe];
                    if (current == end)
                    {
                        Queue(result, cost, recipe, profile, lowKey, chosen[0], end - start > 1 ? chosen[1] : -1, end - start > 2 ? chosen[2] : -1, end - start > 3 ? chosen[3] : -1);
                        return;
                    }

                    long soFar = lowKey;
                    for (int i = current + 1; i < end; i++)
                    {
                        soFar += positionMinKeys[i];
                    }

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
                    // A label of the result that has every slot there is, makes every label that is not cheaper pointless.
                    int costLimit = fullCosts[result];
                    for (int i = first; i < count; i++)
                    {
                        Work++;
                        int label = nodeLabels[i];
                        int newCost;
                        long newKey;
                        TBits total;
                        if (labelOptions[label] == OptionSource && tracked[ingredient])
                        {
                            // A slot. What it is worth depends on the recipe, and in some recipes it is worth nothing.
                            if (layout.PositionValues[current] == 0)
                            {
                                continue;
                            }
                            if (keyLimit - soFar < layout.PositionKeys[current])
                            {
                                Pruned = true;
                                continue;
                            }
                            newCost = cost + layout.PositionCosts[current];
                            newKey = lowKey + layout.PositionKeys[current];
                            total = TBits.Add(profile, positionProfiles[current]);
                        }
                        else
                        {
                            if (keyLimit - soFar < labelKeys[label])
                            {
                                Pruned = true;
                                break;
                            }
                            newCost = cost + labelCosts[label];
                            newKey = lowKey + labelKeys[label];
                            total = TBits.Add(profile, labelProfiles[label]);
                        }
                        // More slots than the player has Monsters for can never all be filled, so the least valuable ones are forgotten.
                        // The plan cannot exist if it has more slots that cannot be left empty than that.
                        if (newCost >= costLimit || TooCostly(newCost) || !TBits.Saturate(ref total, limits, guards, hard, layout.MaxWidth - 1))
                        {
                            continue;
                        }
                        chosen[current - start] = label;
                        Combine(recipe, current + 1, position, newLabel, newCost, total, newKey, keyLimit);
                    }
                }

                /// <summary>
                /// What a label is at an ingredient position: its cost, key and slots. False for a slot that is worth nothing at that position.
                /// </summary>
                private bool Item(int position, int label, out int cost, out long key, out TBits profile)
                {
                    if (IsSlot(label))
                    {
                        cost = layout.PositionCosts[position];
                        key = layout.PositionKeys[position];
                        profile = positionProfiles[position];
                        return layout.PositionValues[position] > 0;
                    }
                    cost = labelCosts[label];
                    key = labelKeys[label];
                    profile = labelProfiles[label];
                    return true;
                }

                /// <summary>
                /// Does what Combine does, for a recipe with 3 or 4 ingredients. Trying every combination of 4 labels is far too much work where the ingredients have hundreds of labels each,
                /// and nearly all of those combinations are pointless. So the ingredients are split into two halves. The combinations of labels within a half are kept in a list,
                /// without the ones that another combination of the same half makes pointless (see Dominates), and only what is in the lists of the two halves is combined.
                /// Whatever a pointless half could be part of, the half that makes it pointless fits in its place.
                ///
                /// A new label is combined with everything that is there already. Where the Monster of the new label is an ingredient more than once, the new label is not "there" yet
                /// at the positions that still get their turn, so that every combination is created exactly once.
                /// </summary>
                private void CombineHalves(int recipe, int position, int label, long keyLimit)
                {
                    int wide = wideRecipes[recipe];
                    int place = Array.IndexOf(halfPositions, position, MaxIngredients * wide, MaxIngredients) - (MaxIngredients * wide);
                    int half = place >> 1;
                    int sibling = halfPositions[(MaxIngredients * wide) + (place ^ 1)];
                    if (!Item(position, label, out int cost, out long key, out TBits profile))
                    {
                        return;
                    }

                    // The least that the rest of the recipe can cost.
                    long rest = graph.recipeCosts[recipe];
                    for (int i = 0; i < 2; i++)
                    {
                        int otherPosition = halfPositions[(MaxIngredients * wide) + (2 * (1 - half)) + i];
                        rest += otherPosition < 0 ? 0 : positionMinKeys[otherPosition];
                    }
                    if (sibling < 0)
                    {
                        // This ingredient is a half on its own.
                        if (keyLimit - rest < key)
                        {
                            Pruned = true;
                            return;
                        }
                        JoinHalves(recipe, half, new Half(cost, 0, key, profile, label, -1), label, position, keyLimit);
                        return;
                    }

                    int recipeCost = graph.recipeCosts[recipe] / Scale;
                    int costLimit = fullCosts[graph.recipeResults[recipe]] - recipeCost;
                    List<int> siblingLabels = finalLabels[graph.recipeIngredients[sibling]];
                    int count = siblingLabels.Count;
                    if (sibling > position && graph.recipeIngredients[sibling] == labelNodes[label])
                    {
                        count--;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        Work++;
                        int siblingLabel = siblingLabels[i];
                        if (!Item(sibling, siblingLabel, out int siblingCost, out long siblingKey, out TBits total))
                        {
                            continue;
                        }
                        if (keyLimit - rest - key < siblingKey)
                        {
                            Pruned = true;
                            if (IsSlot(siblingLabel))
                            {
                                continue;
                            }
                            break;
                        }
                        total = TBits.Add(total, profile);
                        if (cost + siblingCost >= costLimit || TooCostly(recipeCost + cost + siblingCost) || !TBits.Saturate(ref total, limits, guards, hard, layout.MaxWidth - 1))
                        {
                            continue;
                        }
                        int filled = FilledCost(cost + siblingCost, total);
                        Half entry = (place & 1) == 0 ? new Half(cost + siblingCost, filled, key + siblingKey, total, label, siblingLabel) : new Half(cost + siblingCost, filled, key + siblingKey, total, siblingLabel, label);
                        if (AddHalf((2 * wide) + half, entry))
                        {
                            JoinHalves(recipe, half, entry, label, position, keyLimit);
                        }
                    }
                }

                /// <summary>
                /// Adds a combination to the list of its half, unless one that is there makes it pointless. The ones that it makes pointless leave the list.
                /// </summary>
                private bool AddHalf(int index, Half entry)
                {
                    List<Half> list = halves[index] ??= [];
                    // As in IsDominated: the ones that make others pointless move towards the front, and most pairs are ruled out by their two costs.
                    int compared = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        Half item = list[i];
                        if (item.Cost <= entry.Cost && item.Filled <= entry.Filled)
                        {
                            compared++;
                            if (Dominates(item.Cost, item.Profile, entry.Cost, entry.Profile))
                            {
                                Work += compared + (i >> 3);
                                list[i] = list[i / 2];
                                list[i / 2] = item;
                                return false;
                            }
                        }
                    }
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        Half item = list[i];
                        if (item.Cost >= entry.Cost && item.Filled >= entry.Filled)
                        {
                            compared++;
                            if (Dominates(entry.Cost, entry.Profile, item.Cost, item.Profile))
                            {
                                list[i] = list[^1];
                                list.RemoveAt(list.Count - 1);
                            }
                        }
                    }
                    Work += compared + (list.Count >> 2);
                    list.Add(entry);
                    return true;
                }

                /// <summary>
                /// Combines a new combination of one half of a recipe with everything in the other half, which creates candidates for labels of the recipe's result.
                /// </summary>
                private void JoinHalves(int recipe, int half, Half entry, int newLabel, int position, long keyLimit)
                {
                    int wide = wideRecipes[recipe];
                    int start = graph.recipeIngredientStarts[recipe];
                    int ingredients = graph.recipeIngredientStarts[recipe + 1] - start;
                    int result = graph.recipeResults[recipe];
                    int recipeCost = graph.recipeCosts[recipe] / Scale;
                    int costLimit = fullCosts[result] - recipeCost - entry.Cost;
                    long limit = keyLimit - graph.recipeCosts[recipe] - entry.Key;
                    int own = (MaxIngredients * wide) + (2 * half);
                    int other = (MaxIngredients * wide) + (2 * (1 - half));
                    chosen[halfPositions[own] - start] = entry.First;
                    if (halfPositions[own + 1] >= 0)
                    {
                        chosen[halfPositions[own + 1] - start] = entry.Second;
                    }

                    if (halfPositions[other + 1] < 0)
                    {
                        // The other half is one ingredient: its labels are what there is to combine with.
                        int single = halfPositions[other];
                        List<int> labels = finalLabels[graph.recipeIngredients[single]];
                        int count = labels.Count;
                        if (single > position && graph.recipeIngredients[single] == labelNodes[newLabel])
                        {
                            count--;
                        }
                        for (int i = 0; i < count; i++)
                        {
                            Work++;
                            if (!Item(single, labels[i], out int cost, out long key, out TBits total))
                            {
                                continue;
                            }
                            if (limit < key)
                            {
                                Pruned = true;
                                if (IsSlot(labels[i]))
                                {
                                    continue;
                                }
                                break;
                            }
                            total = TBits.Add(total, entry.Profile);
                            if (cost >= costLimit || TooCostly(recipeCost + entry.Cost + cost) || !TBits.Saturate(ref total, limits, guards, hard, layout.MaxWidth - 1))
                            {
                                continue;
                            }
                            chosen[single - start] = labels[i];
                            Queue(result, recipeCost + entry.Cost + cost, recipe, total, graph.recipeCosts[recipe] + entry.Key + key, chosen[0], chosen[1], chosen[2], ingredients > 3 ? chosen[3] : -1);
                        }
                        return;
                    }

                    List<Half>? list = halves[(2 * wide) + 1 - half];
                    if (list == null)
                    {
                        return;
                    }
                    for (int i = 0; i < list.Count; i++)
                    {
                        Work++;
                        Half otherEntry = list[i];
                        if (limit < otherEntry.Key)
                        {
                            Pruned = true;
                            continue;
                        }
                        TBits total = TBits.Add(otherEntry.Profile, entry.Profile);
                        if (otherEntry.Cost >= costLimit || TooCostly(recipeCost + entry.Cost + otherEntry.Cost) || !TBits.Saturate(ref total, limits, guards, hard, layout.MaxWidth - 1))
                        {
                            continue;
                        }
                        chosen[halfPositions[other] - start] = otherEntry.First;
                        chosen[halfPositions[other + 1] - start] = otherEntry.Second;
                        Queue(result, recipeCost + entry.Cost + otherEntry.Cost, recipe, total, graph.recipeCosts[recipe] + entry.Key + otherEntry.Key, chosen[0], chosen[1], chosen[2], ingredients > 3 ? chosen[3] : -1);
                    }
                }

                /// <summary>
                /// Writes the plan that a label stands for into the plan tree, and counts how many of each owned node it takes from the inventory.
                /// </summary>
                public void AddToPlan(int label, PlanTree plan, int planNode, int[] used)
                {
                    // The player's Monsters go into the most valuable slots.
                    planSlots.Clear();
                    CollectSlots(label);
                    int[] order = new int[planSlots.Count];
                    for (int i = 0; i < order.Length; i++)
                    {
                        order[i] = i;
                    }
                    Array.Sort(order, (a, b) => planSlots[a].Value != planSlots[b].Value ? planSlots[b].Value.CompareTo(planSlots[a].Value) : a.CompareTo(b));
                    filled = new bool[planSlots.Count];
                    int[] left = (int[])layout.NodeCaps.Clone();
                    foreach (int slot in order)
                    {
                        if (left[planSlots[slot].Node] > 0)
                        {
                            left[planSlots[slot].Node]--;
                            filled[slot] = true;
                        }
                    }
                    nextSlot = 0;
                    AddLabelToPlan(label, plan, planNode, used);
                }

                /// <summary>
                /// Lists the slots of a label's plan, in the order in which AddLabelToPlan gets to them.
                /// </summary>
                private void CollectSlots(int rootLabel)
                {
                    Stack<(int Label, int PlanNode)> open = openLabels ??= new();
                    open.Push((rootLabel, 0));
                    while (open.Count > 0)
                    {
                        int label = open.Pop().Label;
                        int option = labelOptions[label];
                        if (option < 0)
                        {
                            continue;
                        }
                        int start = graph.recipeIngredientStarts[option];
                        int count = graph.recipeIngredientStarts[option + 1] - start;
                        int childStart = labelChildStarts[label];
                        for (int i = 0; i < count; i++)
                        {
                            if (IsSlot(labelChildren[childStart + i]))
                            {
                                planSlots.Add((graph.recipeIngredients[start + i], layout.PositionValues[start + i]));
                            }
                        }
                        // Pushed last to first: the label of the first ingredient comes next, with everything below it.
                        for (int i = count - 1; i >= 0; i--)
                        {
                            if (!IsSlot(labelChildren[childStart + i]))
                            {
                                open.Push((labelChildren[childStart + i], 0));
                            }
                        }
                    }
                }

                private bool IsSlot(int label) => labelOptions[label] == OptionSource && tracked[labelNodes[label]];

                /// <summary>
                /// Writes a label's plan into the plan tree, from the label down. The labels are read in the order of CollectSlots, which is how the slots are numbered:
                /// a label's own slots, then the label of its first ingredient with everything below it, then that of the second. (Not by recursion: see PlanTree.ExpandFromScratch.)
                /// </summary>
                private void AddLabelToPlan(int rootLabel, PlanTree plan, int rootPlanNode, int[] used)
                {
                    Stack<(int Label, int PlanNode)> open = openLabels ??= new();
                    open.Push((rootLabel, rootPlanNode));
                    Span<int> sources = stackalloc int[MaxIngredients];
                    Span<int> planChildren = stackalloc int[MaxIngredients];
                    while (open.Count > 0)
                    {
                        (int label, int planNode) = open.Pop();
                        int node = labelNodes[label];
                        int option = labelOptions[label];
                        if (option == OptionSource)
                        {
                            used[node]++;
                            plan.TakeFromInventory(planNode);
                            continue;
                        }
                        if (option == OptionAcquire)
                        {
                            plan.Acquire(planNode);
                            continue;
                        }
                        if (option == OptionScratch)
                        {
                            plan.ExpandFromScratch(planNode);
                            continue;
                        }

                        // The slots first. An empty slot turns the recipe into the one without that ingredient, or the ingredient is made some other way, whichever is cheaper.
                        int start = graph.recipeIngredientStarts[option];
                        int count = graph.recipeIngredientStarts[option + 1] - start;
                        int childStart = labelChildStarts[label];
                        sources.Clear();
                        planChildren.Clear();
                        int recipe = option;
                        for (int i = 0; i < count; i++)
                        {
                            if (!IsSlot(labelChildren[childStart + i]))
                            {
                                continue;
                            }
                            if (filled[nextSlot++])
                            {
                                sources[i] = FromInventory;
                                continue;
                            }
                            int ingredient = graph.recipeIngredients[start + i];
                            int recipeStart = graph.recipeIngredientStarts[recipe];
                            int target = graph.DropTarget(recipe, Array.IndexOf(graph.recipeIngredients, ingredient, recipeStart, graph.recipeIngredientStarts[recipe + 1] - recipeStart));
                            long without = target == DropImpossible ? long.MaxValue : ((target == DropToScratch ? graph.nodeScratch[node] : graph.recipeCosts[target]) - graph.recipeCosts[recipe]) / Scale;
                            if (without <= (layout.ReplaceCosts[ingredient] < Infinite ? layout.ReplaceCosts[ingredient] / Scale : int.MaxValue))
                            {
                                sources[i] = LeftOut;
                                recipe = target;
                            }
                            else
                            {
                                sources[i] = Made;
                            }
                        }
                        if (recipe == DropToScratch)
                        {
                            plan.ExpandFromScratch(planNode);
                            continue;
                        }

                        SolverIndex index = graph.index;
                        int synthId = graph.recipeSynths[recipe];
                        plan.Synthesize(planNode, synthId);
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
                            for (int j = 0; j < count; j++)
                            {
                                if ((taken & (1 << j)) == 0 && sources[j] != LeftOut && graph.nodeMonsters[graph.recipeIngredients[start + j]] == monster)
                                {
                                    taken |= 1 << j;
                                    planChildren[j] = child;
                                    break;
                                }
                            }
                        }
                        // Pushed last to first: the label of the first ingredient comes next, with everything below it.
                        for (int j = count - 1; j >= 0; j--)
                        {
                            int ingredient = graph.recipeIngredients[start + j];
                            if (sources[j] == FromInventory)
                            {
                                used[ingredient]++;
                                plan.TakeFromInventory(planChildren[j]);
                            }
                            else if (sources[j] == Made)
                            {
                                AddReplacementToPlan(ingredient, plan, planChildren[j], used);
                            }
                            else if (sources[j] == FromLabel)
                            {
                                open.Push((labelChildren[childStart + j], planChildren[j]));
                            }
                        }
                    }
                }

                /// <summary>
                /// Writes the cheapest way to make a Monster without the tracked inventory into the plan tree.
                /// </summary>
                private void AddReplacementToPlan(int rootNode, PlanTree plan, int rootPlanNode, int[] used)
                {
                    Stack<(int Node, int PlanNode)> open = openReplacements ??= new();
                    open.Push((rootNode, rootPlanNode));
                    while (open.Count > 0)
                    {
                        (int node, int planNode) = open.Pop();
                        int option = layout.ReplaceOptions[node];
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
                                    open.Push((graph.monsterNodes[monster], child));
                                }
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
                public List<(long Bound, long Refund, int Option, bool Exact)> Options { get; } = [];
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
