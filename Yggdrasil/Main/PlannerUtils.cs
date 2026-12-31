using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverIndexUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Yggdrasil.Main
{
    /// <summary>
    /// The Solver for a caller that cannot share records with it: the web app runs the Solver in a web worker, and all that crosses to and from a worker is text.
    /// A request and its answer are plain records of IDs that turn into json and back.
    /// Like the Solver, everything here is a pure function.
    /// </summary>
    public static class PlannerUtils
    {
        public enum StepKind
        {
            Scout,
            Egg,
            Special,
            Synthesize,
        }

        /// <summary>
        /// One action of a plan.
        /// </summary>
        /// <param name="Kind"></param>
        /// <param name="MonsterId">The Monster that the action adds to the inventory.</param>
        /// <param name="IngredientIds">The Monsters that a synthesis takes out of the inventory: 2 or 4, with a Monster that is needed twice listed twice. Empty for an acquisition.</param>
        /// <param name="MinPlusTotal">The plus values of the ingredients have to add up to at least this for the synthesis to work. 0 for nearly every synthesis: see SolverIndex.SynthMinPlusTotals.</param>
        public sealed record PlanStep(StepKind Kind, int MonsterId, int[] IngredientIds, int MinPlusTotal);

        /// <summary>
        /// What to solve.
        /// </summary>
        /// <param name="Game"></param>
        /// <param name="ProgressLevel">The position of the last location that the player has unlocked: see GameData.Locations.</param>
        /// <param name="TargetId">The Monster that the player wants.</param>
        /// <param name="InventoryIds">The Monsters that the player has.</param>
        /// <param name="InventoryCounts">How many of each, in the same order.</param>
        /// <param name="SearchLimit">See SolverUtils.SolveWithLimit. long.MaxValue to search until the plan is proven to be the shortest.</param>
        /// <param name="KnownLength">
        /// The number of steps of the shortest plan, for a caller that knows it, or SolverUtils.UnknownLength (see SolverUtils.SolveWithLimit).
        /// The answer has the same steps either way. With a known length it comes sooner, and it has to be the right length.
        /// </param>
        public sealed record PlanRequest(Game Game, int ProgressLevel, int TargetId, int[] InventoryIds, int[] InventoryCounts, long SearchLimit, int KnownLength = UnknownLength);

        /// <summary>
        /// The answer to a PlanRequest.
        /// </summary>
        /// <param name="Steps">The actions, in the order in which the player has to do them. Empty if the target is owned, or if no plan was found.</param>
        /// <param name="IsShortest">True if Steps is proven to be the shortest plan (or, when it is empty, that the target is owned or cannot be had). False if the search limit was reached first.</param>
        /// <param name="TargetOwned">True if the target is in the inventory.</param>
        /// <param name="ScratchCost">The number of actions that the target would take with an empty inventory, or -1 if it cannot be had that way at this progress level.</param>
        /// <param name="UnlockLevel">Only for a target that is proven impossible to get: the first progress level at which it can be made from an empty inventory, or -1 if there is none.</param>
        public sealed record PlanResponse(List<PlanStep> Steps, bool IsShortest, bool TargetOwned, int ScratchCost, int UnlockLevel);

        /// <summary>
        /// Solves a request. The GameData has to be the one of the request's game.
        /// Monsters that the game does not have and counts below 1 are ignored, and the progress level is clamped, the way the Solver does.
        /// A request with a search limit below 0 or without an inventory is taken for one with a limit of 0 or an empty inventory: whatever the json was, there is an answer.
        /// </summary>
        public static PlanResponse Plan(GameData gameData, PlanRequest request)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(request);
            if (gameData.Game != request.Game)
            {
                throw new ArgumentException($"The request is for {request.Game}, but the data is of {gameData.Game}.", nameof(request));
            }

            Monster[] monsters = gameData.MonsterIdToMonster;
            SolverIndex index = gameData.SolverIndex;
            int levelCount = index.AcquireKinds.Length;
            if (request.TargetId < 0 || request.TargetId >= monsters.Length || levelCount == 0)
            {
                return new PlanResponse([], true, false, -1, -1);
            }
            Monster target = monsters[request.TargetId];
            int level = Math.Clamp(request.ProgressLevel, 0, levelCount - 1);

            // A request comes in as json, which can leave out what the record promises to have.
            int[] inventoryIds = request.InventoryIds ?? [];
            int[] inventoryCounts = request.InventoryCounts ?? [];
            Dictionary<Monster, int> inventory = [];
            for (int i = 0; i < Math.Min(inventoryIds.Length, inventoryCounts.Length); i++)
            {
                int monsterId = inventoryIds[i];
                if (monsterId >= 0 && monsterId < monsters.Length && inventoryCounts[i] > 0)
                {
                    inventory[monsters[monsterId]] = (int)Math.Min(int.MaxValue, (long)inventory.GetValueOrDefault(monsters[monsterId]) + inventoryCounts[i]);
                }
            }

            Solution solution = SolveWithLimit(gameData, inventory, target, level, Math.Max(0, request.SearchLimit), request.KnownLength);
            List<PlanStep> steps = solution.Actions.Select(action => ToStep(gameData, action)).ToList();
            bool targetOwned = inventory.ContainsKey(target);
            int scratchCost = index.ScratchCosts[level][target.ID];
            bool impossible = steps.Count == 0 && solution.IsShortest && !targetOwned;
            return new PlanResponse(steps, solution.IsShortest, targetOwned, scratchCost == Unobtainable ? -1 : scratchCost, impossible ? GetUnlockLevel(gameData, target) : -1);
        }

        /// <summary>
        /// The first progress level at which a Monster can be made from an empty inventory, or -1 if there is none.
        /// More progress never takes anything away, so the levels at which it can be made are all the levels from the first one on.
        /// </summary>
        public static int GetUnlockLevel(GameData gameData, Monster monster)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(monster);
            SolverIndex index = gameData.SolverIndex;
            int high = index.AcquireKinds.Length - 1;
            if (high < 0 || index.ScratchCosts[high][monster.ID] == Unobtainable)
            {
                return -1;
            }
            int low = 0;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (index.ScratchCosts[middle][monster.ID] == Unobtainable)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }
            return low;
        }

        public static PlanStep ToStep(GameData gameData, GameAction action)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            switch (action)
            {
                case AcquireAction acquire:
                    StepKind kind = acquire.AcquireType switch
                    {
                        AcquireType.Scout => StepKind.Scout,
                        AcquireType.Egg => StepKind.Egg,
                        _ => StepKind.Special,
                    };
                    return new PlanStep(kind, acquire.Monster.ID, [], 0);
                case SynthAction synth:
                    return new PlanStep(StepKind.Synthesize, synth.Synthesis.Result.ID, synth.Synthesis.GetIngredients().Select(monster => monster.ID).ToArray(), gameData.SolverIndex.SynthMinPlusTotals.GetValueOrDefault(synth.Synthesis.ID));
                default:
                    throw new ArgumentException("This kind of action is not known.", nameof(action));
            }
        }

        /// <summary>
        /// True if the step is a hard acquisition: scouting a Monster that is hard to scout, hatching an egg, or obtaining a Monster by special means.
        /// A plan only has one where its target cannot be made without it (see SolverIndexUtils.CreateSolverIndex). This does not need the SolverIndex, so the web app's pages can ask.
        /// </summary>
        public static bool IsHardAcquisition(GameData gameData, PlanStep step)
        {
            ArgumentNullException.ThrowIfNull(gameData);
            ArgumentNullException.ThrowIfNull(step);
            return step.Kind is StepKind.Egg or StepKind.Special
                || (step.Kind == StepKind.Scout && step.MonsterId >= 0 && step.MonsterId < gameData.MonsterIdToIsHardToScout.Length && gameData.MonsterIdToIsHardToScout[step.MonsterId]);
        }

        /// <summary>
        /// What a step does to an inventory (Monster ID to count): an acquisition adds its Monster, and a synthesis takes its ingredients and adds its result.
        /// Returns the new inventory, or null if the step is a synthesis and an ingredient is missing. The inventory that was passed in is left as it is.
        /// </summary>
        public static Dictionary<int, int>? ApplyStep(IReadOnlyDictionary<int, int> inventory, PlanStep step)
        {
            ArgumentNullException.ThrowIfNull(inventory);
            ArgumentNullException.ThrowIfNull(step);
            Dictionary<int, int> next = new(inventory);
            foreach (int ingredientId in step.IngredientIds)
            {
                int count = next.GetValueOrDefault(ingredientId);
                if (count <= 0)
                {
                    return null;
                }
                if (count == 1)
                {
                    next.Remove(ingredientId);
                }
                else
                {
                    next[ingredientId] = count - 1;
                }
            }
            next[step.MonsterId] = next.GetValueOrDefault(step.MonsterId) + 1;
            return next;
        }

        public static string ToJson(PlanRequest request) => JsonSerializer.Serialize(request, PlannerJsonContext.Default.PlanRequest);

        public static string ToJson(PlanResponse response) => JsonSerializer.Serialize(response, PlannerJsonContext.Default.PlanResponse);

        public static PlanRequest? RequestFromJson(string json) => JsonSerializer.Deserialize(json, PlannerJsonContext.Default.PlanRequest);

        public static PlanResponse? ResponseFromJson(string json) => JsonSerializer.Deserialize(json, PlannerJsonContext.Default.PlanResponse);
    }

    [JsonSerializable(typeof(PlannerUtils.PlanRequest))]
    [JsonSerializable(typeof(PlannerUtils.PlanResponse))]
    internal sealed partial class PlannerJsonContext : JsonSerializerContext;
}
