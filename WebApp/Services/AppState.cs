using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.PlannerUtils;

namespace WebApp.Services
{
    public enum AppTab
    {
        Setup,
        Plan,
        Recipes,
    }

    /// <summary>
    /// The plan that the Plan panel shows.
    /// </summary>
    /// <param name="Version">The version of the player's input that the plan is for. See AppState.</param>
    /// <param name="Steps">What is left to do, in order.</param>
    /// <param name="IsShortest">True if no shorter plan exists. False while the Solver is still looking for one.</param>
    /// <param name="TargetOwned">True if the target is in the inventory.</param>
    /// <param name="ScratchCost">The number of actions that the target takes with an empty inventory, or -1 if it cannot be had that way yet.</param>
    /// <param name="UnlockLevel">For a target that cannot be had: the first progress level at which it can, or -1.</param>
    public sealed record PlanView(long Version, IReadOnlyList<PlanStep> Steps, bool IsShortest, bool TargetOwned, int ScratchCost, int UnlockLevel);

    /// <summary>
    /// What one game's part of the app looks like when it is saved in the browser.
    /// </summary>
    public sealed record SavedSession(int Level, int? Target, int[] MonsterIds, int[] Counts, int? Recipe);

    [JsonSerializable(typeof(SavedSession))]
    internal sealed partial class StateJsonContext : JsonSerializerContext;

    /// <summary>
    /// Everything that the player has entered, and the plan that follows from it. The pages show this and call its methods; nothing else changes it.
    ///
    /// Each game has its own inventory, target and progress, and all of it is saved in the browser, so that it is still there on the next visit.
    ///
    /// Every change to the input of the Solver gets a new version number and goes to the PlannerEngine. Answers carry the version that they are for,
    /// and an answer for an older version is ignored: the player has moved on.
    /// </summary>
    public sealed class AppState
    {
        /// <summary>
        /// The most that the inventory holds of one Monster.
        /// </summary>
        public const int MaxCount = 99;

        private const string GameKey = "yggdrasil.game";
        private const string ThemeKey = "yggdrasil.theme";
        private const string TabKey = "yggdrasil.tab";

        private readonly Browser browser;
        private readonly PlannerEngine engine;
        private readonly Dictionary<Game, GameView> views = [];
        private readonly Stack<UndoEntry> undo = new();
        private readonly List<Monster> recipeTrail = [];
        private Dictionary<int, int> inventory = [];
        private long version;

        /// <summary>
        /// Something that can be undone: what the inventory and the plan were before it.
        /// </summary>
        private sealed record UndoEntry(string Description, Dictionary<int, int> Inventory, PlanView? Plan, int StepsDone);

        public AppState(Browser browser, PlannerEngine engine)
        {
            ArgumentNullException.ThrowIfNull(browser);
            ArgumentNullException.ThrowIfNull(engine);
            this.browser = browser;
            this.engine = engine;
            engine.Updated += OnSolveUpdate;
            engine.DiagnosticsChanged += Notify;

            IsDarkMode = browser.IsDark();
            Tab = Enum.TryParse(browser.StorageGet(TabKey), out AppTab tab) && Enum.IsDefined(tab) ? tab : AppTab.Setup;
            Game = browser.StorageGet(GameKey) == "4" ? Game.Dqm4 : Game.Dqm3;
            View = GetView(Game);
            LoadSession();
            Submit();
        }

        /// <summary>
        /// Raised after anything here has changed.
        /// </summary>
        public event Action? Changed;

        public Game Game { get; private set; }

        /// <summary>
        /// The data of the current game.
        /// </summary>
        public GameView View { get; private set; }

        public AppTab Tab { get; private set; }

        public bool IsDarkMode { get; private set; }

        /// <summary>
        /// The position in GameData.Locations of the last location that the player has unlocked.
        /// </summary>
        public int ProgressLevel { get; private set; }

        public Location? ProgressLocation => ProgressLevel < View.Data.Locations.Length ? View.Data.Locations[ProgressLevel] : null;

        /// <summary>
        /// The Monster that the player wants, if they have picked one.
        /// </summary>
        public Monster? Target { get; private set; }

        /// <summary>
        /// The Monsters that the player has: Monster ID to how many.
        /// </summary>
        public IReadOnlyDictionary<int, int> Inventory => inventory;

        public int InventoryTotal => inventory.Values.Sum();

        /// <summary>
        /// The Monster that the Recipes panel is about, if any.
        /// </summary>
        public Monster? RecipeMonster { get; private set; }

        /// <summary>
        /// True if the Recipes panel can go back to a Monster that it showed before.
        /// </summary>
        public bool CanGoBackInRecipes => recipeTrail.Count > 0;

        /// <summary>
        /// The latest plan. It can be for an older version of the input than the current one: see IsPlanCurrent.
        /// </summary>
        public PlanView? Plan { get; private set; }

        /// <summary>
        /// False while the plan that is shown is still the one from before the player's last change.
        /// </summary>
        public bool IsPlanCurrent => Plan != null && Plan.Version == version;

        /// <summary>
        /// True while the Solver is working on the current input.
        /// </summary>
        public bool IsSearching { get; private set; }

        /// <summary>
        /// What went wrong with the current input, if something did.
        /// </summary>
        public string? PlanError { get; private set; }

        /// <summary>
        /// How many steps of the plan the player has completed since the plan was made.
        /// </summary>
        public int StepsDone { get; private set; }

        public bool CanUndo => undo.Count > 0;

        /// <summary>
        /// How many things can be undone, one after the other. Whoever offers to undo the latest one remembers this number,
        /// and can tell by it whether that one is still the latest.
        /// </summary>
        public int UndoCount => undo.Count;

        /// <summary>
        /// What Undo would take back, e.g. "Scouted Slime".
        /// </summary>
        public string? UndoDescription => undo.Count > 0 ? undo.Peek().Description : null;

        public EngineDiagnostics Diagnostics => engine.Diagnostics;

        public int GetCount(Monster monster)
        {
            ArgumentNullException.ThrowIfNull(monster);
            return inventory.GetValueOrDefault(monster.ID);
        }

        public void SetGame(Game game)
        {
            if (game == Game)
            {
                return;
            }
            Game = game;
            View = GetView(game);
            browser.StorageSet(GameKey, game == Game.Dqm4 ? "4" : "3");
            undo.Clear();
            recipeTrail.Clear();
            Plan = null;
            LoadSession();
            Submit();
        }

        public void SetTab(AppTab tab)
        {
            if (tab == Tab)
            {
                return;
            }
            Tab = tab;
            browser.StorageSet(TabKey, tab.ToString());
            Notify();
        }

        public void ToggleDarkMode()
        {
            IsDarkMode = !IsDarkMode;
            browser.SetDark(IsDarkMode);
            browser.StorageSet(ThemeKey, IsDarkMode ? "dark" : "light");
            Notify();
        }

        public void SetTarget(Monster? monster)
        {
            if (monster == Target)
            {
                return;
            }
            Target = monster;
            // A plan for another target is of no use, not even to look at while the new one is worked out.
            Plan = null;
            undo.Clear();
            Submit();
        }

        public void SetProgressLevel(int level)
        {
            level = Math.Clamp(level, 0, Math.Max(0, View.Data.Locations.Length - 1));
            if (level == ProgressLevel)
            {
                return;
            }
            ProgressLevel = level;
            undo.Clear();
            Submit();
        }

        /// <summary>
        /// Adds to (or, with a negative number, takes from) how many of a Monster the player has. At 0 the Monster leaves the inventory.
        /// </summary>
        public void ChangeCount(Monster monster, int delta)
        {
            ArgumentNullException.ThrowIfNull(monster);
            SetCount(monster, inventory.GetValueOrDefault(monster.ID) + delta);
        }

        public void SetCount(Monster monster, int count)
        {
            ArgumentNullException.ThrowIfNull(monster);
            count = Math.Clamp(count, 0, MaxCount);
            if (count == inventory.GetValueOrDefault(monster.ID))
            {
                return;
            }
            if (count == 0)
            {
                inventory.Remove(monster.ID);
            }
            else
            {
                inventory[monster.ID] = count;
            }
            undo.Clear();
            Submit();
        }

        public void ClearInventory()
        {
            if (inventory.Count == 0)
            {
                return;
            }
            undo.Push(new UndoEntry("Cleared the inventory", inventory, IsPlanCurrent ? Plan : null, StepsDone));
            inventory = [];
            Submit();
        }

        /// <summary>
        /// The player has done the first step of the plan: its Monster joins the inventory, and what it used up leaves.
        ///
        /// The rest of the plan stays as it is. If the plan was the shortest one, then so is the rest of it for the new inventory
        /// (a shorter way to finish would have made the whole plan shorter), and the Solver is not even asked.
        /// If the Solver was still looking for a shorter plan, it goes on looking from the new inventory, and only a plan that really is shorter replaces what is shown.
        /// Either way the player never sees the steps that they are following reshuffled into another plan of the same length.
        /// </summary>
        public void CompleteNextStep()
        {
            if (Plan == null || !IsPlanCurrent || Plan.Steps.Count == 0)
            {
                return;
            }
            PlanStep step = Plan.Steps[0];
            Dictionary<int, int>? next = ApplyStep(inventory, step);
            if (next == null)
            {
                return;
            }
            undo.Push(new UndoEntry(Describe(step), inventory, Plan, StepsDone));
            inventory = next;
            version++;
            StepsDone++;
            List<PlanStep> rest = Plan.Steps.Skip(1).ToList();
            Plan = Plan with { Version = version, Steps = rest, TargetOwned = rest.Count == 0 };
            PlanError = null;
            IsSearching = !Plan.IsShortest;
            if (IsSearching)
            {
                engine.Submit(new SolveJob(version, Game, ProgressLevel, CreateRequest()));
            }
            SaveSession();
            Notify();
        }

        /// <summary>
        /// Takes back the last completed step, or the last clearing of the inventory.
        /// </summary>
        public void Undo()
        {
            if (undo.Count == 0)
            {
                return;
            }
            UndoEntry entry = undo.Pop();
            inventory = entry.Inventory;
            if (entry.Plan == null)
            {
                Submit();
                return;
            }
            version++;
            StepsDone = entry.StepsDone;
            Plan = entry.Plan with { Version = version };
            PlanError = null;
            IsSearching = !Plan.IsShortest;
            if (IsSearching)
            {
                engine.Submit(new SolveJob(version, Game, ProgressLevel, CreateRequest()));
            }
            SaveSession();
            Notify();
        }

        /// <summary>
        /// Points the Recipes panel at a Monster, or at none.
        /// </summary>
        /// <param name="monster"></param>
        /// <param name="remember">True to be able to go back to the Monster that the panel showed until now.</param>
        public void SetRecipeMonster(Monster? monster, bool remember = false)
        {
            if (monster == RecipeMonster)
            {
                return;
            }
            if (remember && RecipeMonster != null && monster != null)
            {
                recipeTrail.Add(RecipeMonster);
            }
            else
            {
                recipeTrail.Clear();
            }
            RecipeMonster = monster;
            SaveSession();
            Notify();
        }

        public void GoBackInRecipes()
        {
            if (recipeTrail.Count == 0)
            {
                return;
            }
            RecipeMonster = recipeTrail[^1];
            recipeTrail.RemoveAt(recipeTrail.Count - 1);
            SaveSession();
            Notify();
        }

        private static string SessionKey(Game game) => game == Game.Dqm4 ? "yggdrasil.session.dqm4" : "yggdrasil.session.dqm3";

        private GameView GetView(Game game)
        {
            if (!views.TryGetValue(game, out GameView? view))
            {
                view = new GameView(SolverHost.GetGameData(game));
                views[game] = view;
            }
            return view;
        }

        private string Describe(PlanStep step)
        {
            string name = View.GetMonster(step.MonsterId)?.Name ?? "a monster";
            return step.Kind switch
            {
                StepKind.Scout => $"Scouted {name}",
                StepKind.Egg => $"Hatched {name}",
                StepKind.Synthesize => $"Synthesized {name}",
                _ => $"Got {name}",
            };
        }

        private PlanRequest CreateRequest() =>
            new(Game, ProgressLevel, Target?.ID ?? -1, inventory.Keys.ToArray(), inventory.Values.ToArray(), long.MaxValue);

        /// <summary>
        /// The input of the Solver has changed: asks for a new plan.
        /// The old plan stays to look at until the new one is there, unless it was dropped by the caller.
        /// </summary>
        private void Submit()
        {
            version++;
            StepsDone = 0;
            PlanError = null;
            if (Target == null)
            {
                Plan = null;
                IsSearching = false;
                // Nothing to solve, but the Solver can get ready for when there is.
                engine.Submit(new SolveJob(version, Game, ProgressLevel, null));
            }
            else
            {
                IsSearching = true;
                engine.Submit(new SolveJob(version, Game, ProgressLevel, CreateRequest()));
            }
            SaveSession();
            Notify();
        }

        private void OnSolveUpdate(SolveUpdate update)
        {
            if (update.Version != version)
            {
                return;
            }
            IsSearching = !update.IsFinal;
            if (update.Response is PlanResponse response)
            {
                // The plan on screen for this same input is either an earlier answer of the Solver or the rest of a plan that the player is following.
                // It only makes way for a shorter one.
                bool keep = Plan != null && IsPlanCurrent && Plan.Steps.Count > 0 && response.Steps.Count >= Plan.Steps.Count;
                if (!keep)
                {
                    Plan = new PlanView(version, response.Steps, response.IsShortest, response.TargetOwned, response.ScratchCost, response.UnlockLevel);
                }
                else if (response.IsShortest && response.Steps.Count == Plan!.Steps.Count)
                {
                    Plan = Plan with { IsShortest = true };
                }
            }
            PlanError = update.Error;
            Notify();
        }

        private void LoadSession()
        {
            inventory = [];
            ProgressLevel = 0;
            Target = null;
            RecipeMonster = null;
            SavedSession? saved = null;
            try
            {
                if (browser.StorageGet(SessionKey(Game)) is string json)
                {
                    saved = JsonSerializer.Deserialize(json, StateJsonContext.Default.SavedSession);
                }
            }
            catch (JsonException)
            {
                // Whatever is in there was not written by this version of the app. Start afresh.
            }
            if (saved == null)
            {
                return;
            }
            ProgressLevel = Math.Clamp(saved.Level, 0, Math.Max(0, View.Data.Locations.Length - 1));
            Target = View.GetMonster(saved.Target);
            RecipeMonster = View.GetMonster(saved.Recipe);
            for (int i = 0; i < Math.Min(saved.MonsterIds?.Length ?? 0, saved.Counts?.Length ?? 0); i++)
            {
                if (View.GetMonster(saved.MonsterIds![i]) is Monster monster && saved.Counts![i] > 0)
                {
                    inventory[monster.ID] = Math.Min(saved.Counts[i], MaxCount);
                }
            }
        }

        private void SaveSession()
        {
            SavedSession session = new(ProgressLevel, Target?.ID, inventory.Keys.ToArray(), inventory.Values.ToArray(), RecipeMonster?.ID);
            browser.StorageSet(SessionKey(Game), JsonSerializer.Serialize(session, StateJsonContext.Default.SavedSession));
        }

        private void Notify() => Changed?.Invoke();
    }
}
