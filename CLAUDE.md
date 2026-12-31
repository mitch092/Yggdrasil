# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Yggdrasil is a synthesis planner for two monster-collecting games, Dragon Quest Monsters: The Dark Prince (DQM3) and The Withered World (DQM4): given the player's inventory, a target monster and how far they have progressed, it produces the shortest ordered list of scout / egg / synthesize actions that yields the target. It is a class library with the game data and the solver (`SolverUtils.Solve`), and a Blazor WebAssembly site on GitHub Pages with three panels: Setup (target, progress, inventory), Plan (the steps, with Done and Undo) and Recipes (reverse search).

## Commands

Requires the .NET 11 SDK (`net11.0`, set for every project in `Directory.Build.props`). The solution file is `Yggdrasil.slnx`. Publishing the site also needs the `wasm-tools` workload (`dotnet workload install wasm-tools`), because the Release configuration of `WebApp` is compiled ahead of time; building, the tests and the dev server do not need it.

```bash
dotnet build                                   # build everything
dotnet test                                    # run all tests (MSTest)
dotnet test --filter "Name=TestGetGameData"    # run a single test by method name
dotnet test --filter "Name~Deserialize"        # run tests whose name contains a substring (needed for [DataRow] tests)
dotnet run --project WebApp                    # serve the Blazor WASM app at http://localhost:5000
```

There is no separate lint step: `Directory.Build.props` turns on .NET analyzers (`AnalysisMode=Recommended`) with `TreatWarningsAsErrors`, so analyzer warnings fail the build.

The dev server does not pick up a rebuild: after `dotnet build`, restart `dotnet run`, or the page fails to load its (renamed) framework files. Changes to files in `wwwroot` (css, js, images) only need a reload.

Deployment is automatic: every push to `main` runs `.github/workflows/gh-pages.yml`, which installs the `wasm-tools` workload, publishes `WebApp` with `-p:GHPages=true` and force-pushes `publish/wwwroot` to the `gh-pages` branch. To try a published build locally, publish the same way and serve `publish/wwwroot` from a static server **under the path `/Yggdrasil/`**: the publish step rewrites `<base href>` to the repository's name. A publish takes minutes, nearly all of it compiling ahead of time. With `-p:RunAOTCompilation=false` it takes half a minute and gives the same site running in the interpreter, which will do wherever speed is not what is being checked.

## Build settings that affect how code must be written

All set solution-wide in `Directory.Build.props`:

- `ImplicitUsings` is **disabled** — every `.cs` file needs explicit `using` directives, including `System`, `System.Linq` and `System.Collections.Generic`. (The Tests project adds only a global using for `Microsoft.VisualStudio.TestTools.UnitTesting`; `.razor` files get theirs from `WebApp/_Imports.razor`.)
- `Nullable` is enabled and warnings are errors, so nullability mistakes break the build.
- `CheckForOverflowUnderflow` is on — integer arithmetic throws on overflow.

Two analyzer quirks in `WebApp`: JS interop calls must be inside a `try`/`catch` (BL0016; `Services/Browser.cs` and `Services/SolverClient.cs` are the two places that make them), and a `for` loop in Razor markup crashes an analyzer (AD0001), so markup loops are `foreach` over `Enumerable.Range`.

## Architecture

Three projects:

- **`Yggdrasil/`** — class library holding all game data and logic. No package dependencies.
- **`Tests/`** — MSTest project referencing `Yggdrasil`. Tests run in parallel at method level (`MSTestSettings.cs`).
- **`WebApp/`** — Blazor WebAssembly app (MudBlazor for buttons, icons, tooltips and the snack bar; everything else is its own markup and `wwwroot/css/app.css`). References `Yggdrasil`.

### Data pipeline (in `Yggdrasil/`)

Everything takes a `Game` (`Main/Game.cs`: `Dqm3`, `Dqm4`). The two games share all code; only the data differs.

1. **`Data/<Game>/**/*.json`** are compiled in as embedded resources (`<EmbeddedResource Include="Data\**" />`). Nothing is read from disk at runtime, which is what lets the library work inside WASM. Resource names follow `Yggdrasil.Data.<Game>.<folder>.<File>.json`.
   - `raw/` — tables copied verbatim from [MetalKid's Databases](https://github.com/MetalKid/Databases) (`Monster`, `MonsterSynthesis`, `MonsterLocation`, `Location`, and per game `Season`/`Weather`/`EggType` or `TimeOfDay`/`Environment`). Rows refer to each other by database ID. `dotnet run tools/UpdateGameData.cs -- <checkout of that repository>` refreshes them, together with the portraits in `WebApp/wwwroot/sprites`.
   - `reference/` — hand-maintained: `LocationProgression.json` (the order in which locations unlock) and, for DQM3, `EggGradeUnlock.json`. snake_case keys mapped with `[JsonPropertyName]`. The DQM4 order was partly inferred from the game's map numbering.
2. **`Json/*JsonUtils.cs`** — one static class per table, each with a record matching the JSON shape and a `Get…Json(Game)` loader. `GameJsonUtils.GetGameJson(game)` loads all tables of a game into one `GameJson`; a table that a game does not have is empty. Deserialization is source-generated (`GameJsonContext` in `JsonUtils.cs`), because the published site is trimmed: a new record type has to be added to that context.
3. **`Main/GameDataUtils.cs`** — `GetGameData(game)` turns a `GameJson` into a `GameData`: the catalog that the UI shows (monsters, locations, where each monster can be scouted and under which conditions, egg sources, and the recipes as the game states them) with lookup tables indexed by monster ID. It is cheap to build. Its `SolverIndex` is built on first use.
4. **`Main/SolverIndexUtils.cs`** — `SolverIndex` is the solver's own view of the game: the recipes flattened into concrete syntheses, in flat arrays (ingredients, "used in" and "produced by" lists), and per progression level how each monster can be acquired and its from-scratch cost (`ScratchCosts`, the fewest actions with an empty inventory; computed per level on first use). `CreateSolverIndex` holds the domain rules below.
5. **`Main/SolverUtils.cs`** — the output vocabulary (`GameAction` → `AcquireAction` with `AcquireType` Scout/Egg/Special, or `SynthAction`) and the solver. See "The solver" below.
6. **`Main/PlannerUtils.cs`** — what the web app calls: `Plan(gameData, PlanRequest)` returns a `PlanResponse` of `PlanStep`s (plain IDs, no object references), both convertible to json because they cross to a web worker. Also `ApplyStep` (what a step does to an inventory) and `GetUnlockLevel` (the first progression level at which a monster can be had).

### Domain rules

These are easy to miss. Most of them are in `SolverIndexUtils.CreateSolverIndex`, whose doc comment has the full list.

- **Monster IDs** are `Monster.json`'s `Number` minus 1 (0–525 in DQM3, 0–579 in DQM4). Rows with a null `Number` are placeholders that stand for a family and rank (`"Dragon Family (D)"`); recipes point at them where they take any monster of a family.
- **A `Recipe` is what the game states; a synthesis is one concrete way to follow it.** A parent slot of a recipe is a monster or a family-and-rank constraint. Flattening expands the three cases — monster × monster, monster × family (family members up to the rank of the named monster), family × family (one member has exactly the recipe's rank, the other at most that) — into every matching pair. This is why 714 recipes become ~145k syntheses in DQM3. The Recipes panel shows `Recipe`s; the solver only sees syntheses. `TestSynthesesMatchIndex` and the rank notes in `WebApp/Components/RecipeView.razor` depend on these rules: change them together.
- **"Special" ingredients** are the ones a recipe names (as opposed to "any monster of a family"); grandparent recipes name all four. Reverse search (`SpecialIngredientMonsterIdToRecipes`) lists the recipes that name a monster.
- **Canonical ordering.** `Parents` and `Grandparents` sort their monsters by ID in the constructor, and the index stores ingredients ascending, so that equal syntheses are equal regardless of input order.
- **Pruning order matters:** drop syntheses whose result is also an ingredient → merge duplicates (the most "special" one stays) → classify monsters → per result, drop syntheses that need a plus-value total, then those with specially-obtained ingredients, then those with egg-only ingredients, each only if that leaves the monster at least one synthesis → number the syntheses by final position.
- **Monster acquisition classes.** A monster that is neither scoutable anywhere nor the result of any synthesis is "special"; those with an egg grade that unlocks somewhere are egg-only, and the remainder are specially obtained (gifts, events, DLC). Mini-boss encounters count as scoutable. DQM4 has no eggs.
- **Progression levels** are the entries of `LocationProgression.json` ordered by `unlock_order` (35 in DQM3, 38 in DQM4; DQM4 has more locations in `Location.json` than are in the progression). What can be scouted or hatched is cumulative: each level includes everything from earlier levels.
- **Plus-value recipes** (`MinPlusTotal > 0`, DQM4 only) are shown in the Recipes panel but never used in plans, because the solver cannot count what raising plus values costs.

### The solver (`Main/SolverUtils.cs`)

`Solve(gameData, inventory, target, progressLevel)` returns the shortest list of actions, with syntheses scheduled as early as possible and owned monsters used by the first steps that want them. It always searches until its plan is proven to be the shortest: it is `SolveWithLimit(..., long.MaxValue).Actions`. `SolveWithLimit` takes a search limit and also returns `IsShortest`, for a caller that prefers a bounded amount of work to a proof. Both are pure: no static mutable state, and limits count search steps rather than time, so results are deterministic. Keep it that way.

The XML doc comments in the file explain each part and why it is correct. The shape of it:

- A plan is a tree: each monster in it is taken from the inventory (0 actions), acquired (1) or synthesized (1 + its ingredients). Without an inventory the cost of a monster is a fixed number (`ScratchCosts`). Pretending owned monsters are unlimited gives a lower bound (`ComputeRelaxedCosts`); if it equals the from-scratch cost, the from-scratch plan is returned.
- Otherwise `ReducedSearch` builds a reduced graph of only the monsters the inventory can make cheaper, tightens the lower bound by pricing the owned monsters that are in short supply (`TunePrices`, a Lagrangian relaxation), finds a first plan greedily (`Dive`), and usually a better one with a narrow label search.
- While the best plan still costs more than the lower bound, two exact searches take turns, in turns that double in length (the loop at the end of `SolveWithLimit`):
  - `Improve` runs `LabelSearch`: a dynamic program over (cost, how many of each contended owned monster is used) per monster. With a cap on labels per monster it is the narrow plan finder; without, it is exact. It is fast when few owned monster types are contended and hopeless with dozens, so it is not used once its labels need more than 128 bits.
  - `Branch` runs `CountSearch`: branch and bound on how often each recipe is used, bounded by a linear program (`CountProgram`, a dual simplex in floating point). It copes with any number of contended types, but can take long over small inputs that the label search finishes at once.
- Of the plans of one length, one is preferred to whatever the searches found: the from-scratch plan with the player's monsters taken out of it where the plan first comes to them (`preferredPlan` in `SolveWithLimit`).
- `PlanTree.ToActions` orders the actions. Which copy of a monster the tree gave to which synthesis does not matter to it: it works from counts of what is on hand, what is left to acquire and what is left to synthesize. The synthesis that needs the fewest acquisitions goes next and takes what is on hand first, so an owned monster is never saved for a later step while another one is acquired for an earlier step. Ties go to the synthesis that comes first when what is left of the plan is read from the target down (`PlanReader`).

Those last two make the solver agree with itself: after the first action of a preferred plan, solving again gives the rest of that plan, in the same order. The web app solves again after every step that the player completes, and relies on this for the list not to be rearranged under the player's hands. It holds wherever the answer is the preferred plan (`TestSolveAgreesWithItself`), which it always is with nothing owned, but not for every inventory: where owned monsters make other syntheses worthwhile, the searches return whichever shortest plan they come across first, and after a step that can be another one of the same length. (Measured on 775 plans for random inventories in both games: in about one plan in eight, some step is followed by a list that is not the rest of the list before. The step that comes next is another one after 1 to 4 steps in a hundred, and after one in ten with DQM4 inventories of 60 and more kinds of monster.)

`SolveWithLimit` also takes a `knownLength`, for a caller that knows how long the shortest plan is: after a step of a proven plan, one less. The plan is the same with or without it, and that has to stay so (`TestSolveWithKnownLength`, `SolveEveryWay`). It only comes sooner, because the search stops at the first plan of that length, and does not search at all if the preferred plan has it.

Neither exact search can be dropped: each needs seconds to minutes for inputs that the other one finishes in milliseconds. The floating point in the count search can only cost time, never correctness: every bound it prunes with and every "no solution" is derived again in integer arithmetic (`Bound`, `Infeasible`), every plan is rebuilt from whole numbers and checked, and if the simplex gives up the label search finishes alone. Keep that property when changing it.

Typical queries take well under a millisecond natively. The slow ones (a few tenths of a second) have a large inventory with dozens of contended monster types, or a target that cannot be made although its relaxed cost is finite. In the browser the published site, which is compiled ahead of time, takes about 2.6 times as long as native code. A Release build that runs in the interpreter takes 13 times as long, and the dev server, a Debug build in the interpreter, two to three times as long again.

### The web app (`WebApp/`)

- **`Services/AppState.cs`** is the single source of truth: per game the inventory, target and progress (saved in `localStorage`), the plan, and an undo stack. Components that show it inherit `Components/StateComponent.cs`, which re-renders on `AppState.Changed`; a component that only takes parameters does not need to.
- **The plan depends on the inventory, the target and the progress level, and on nothing else.** `AppState.Plan` is always an answer of the solver, and every change to one of the three is solved again, however it came about: an edit in Setup, Done (which applies the first step to the inventory) or Undo. Nothing of a plan is carried over from one inventory to the next, so the list never depends on how the player got to an inventory. Do not bring that back: a plan that was kept across Done is what the user asked to be rid of.
- **The plan follows the input through a channel of size one** (`Services/PlannerEngine.cs`). Every change to the solver's input gets a version number and is written to a bounded channel that drops the older job. One loop reads it and solves in two stages: a bounded search that answers fast and nearly always with a proven plan, then, only if needed, an unlimited one while the first plan is on screen. Answers carry their version, and `AppState` ignores an answer for an older one.
- **Waiting for the solver.** Until the answer to a change is there, the plan from before stays on screen, and Done does nothing (`AppState.IsPlanCurrent`). The page shows that it is waiting only after 150 ms (`IsLate`): the answer is nearly always there sooner, and then the page changes once instead of twice. After Done and Undo the request carries the known length of its answer when the plan before was proven (`PlanRequest.KnownLength`), which the engine solves in a single stage. That takes a small fraction of a millisecond for most plans. On a hard input it takes as long as finding the plan did the first time, and Done waits for it. (Measured natively, in Release, over 19,000 completed steps of random plans: the median is under 0.03 ms. On the published site, which takes 2.6 times as long, that comes to more than a tenth of a second after at most 0.06% of the steps with up to 25 kinds of monster owned, and after 6 to 17% with DQM4 inventories of 60 to 150 kinds. More than a second came up only with the largest of those, after 2% of their steps.) Answers are not kept, and not worked out ahead of time, although the input that follows Done is known beforehand: the user asked for the solver to be run on every change, and a cache is one more thing that could show a plan that does not belong to the input.
- **The solver runs in a web worker** with a .NET runtime of its own (`wwwroot/js/solver-client.js`, `solver-worker.js`, `SolverExports.cs` with `[JSExport]`, `Services/SolverHost.cs`). Nothing is shared with the page, so requests and answers cross as json (`PlannerUtils.ToJson`). A search cannot be interrupted from outside, so a stage that outlives a newer job by more than a moment is ended by terminating the worker; the next job starts a new one. If the worker cannot start, the solver runs in the page with the bounded search only (`SolverClient.SearchLimitInPage`), and the UI says when a plan is not proven.
- **`Services/GameView.cs`** holds what the UI derives from a `GameData` (search, sprite and icon addresses, location groups). The page builds a `GameData` of its own for display, but leaves the `SolverIndex` to the worker.
- **Layout.** `Pages/Home.razor` is the frame: top bar with the game switch, and the three panels, all mounted at once. Below 900px one panel shows at a time, chosen in the bottom navigation; from 900px Setup and Plan sit side by side. `Components/Sheet.razor` is the modal (full screen on a phone) behind the monster picker (`MonsterPicker.razor`, a virtualized list) and About; whichever component opens one, it is drawn through the `SectionOutlet` in `Layout/MainLayout.razor`, because inside a panel it would be layered underneath the top bar. The theme is the `data-theme` attribute of `<html>`, set by an inline script in `index.html` before first paint and mirrored in `AppTheme.cs` for MudBlazor.
- **Publishing.** The `PublishSPAforGitHubPages.Build` package rewrites the published `index.html`: the base href, a `404.html` copy, and a loader that fetches the runtime's files Brotli-compressed (`*.br`). The worker loads the same compressed files (`solver-worker.js`) so that the browser does not download the runtime twice; the two loaders have to stay in step.
- **Compiled ahead of time when published.** `RunAOTCompilation` is on for the Release configuration of `WebApp`, because the user asked for it. Measured on 2,409 requests, in a browser and in Node with the published files: the solver takes 2.6 times as long as native code, where the interpreter takes 13 times, so it is five times as fast. What it costs: a first visit downloads 5.4 MB instead of 2.5 MB (`dotnet.native.wasm` grows from 0.4 MB to 3.6 MB compressed), a publish takes two and a half minutes instead of half a minute, and publishing needs the `wasm-tools` workload, which the workflow installs. Starting up takes as long as it did (about two seconds to the first plan over a local connection). Only Release is compiled: `dotnet build`, the tests and `dotnet run` are Debug, need no workload and run in the interpreter, so the dev server is much slower than the site, and timings taken there say little about it. The page's runtime and the worker's load the same compiled files.

`SolverHost` caches one `GameData` per game in a static dictionary. That is the app's cache, not the solver's: the library itself stays free of static mutable state.

### Tests as data invariants

Most tests in `Tests/Tests.cs` assert exact counts per game (526 / 580 monsters, 714 / 850 recipes, 144821 / 176756 syntheses, 35 / 38 progression levels, and so on). Any change to the JSON data or to the flattening and pruning rules will shift these numbers, so expect to re-derive and update them deliberately. `TestLocationProgressionNamesExist` ties the hand-maintained tables to the raw ones.

### Solver tests

`Tests/SolverTests.cs` holds the solver tests (`Tests/Tests.cs` has a few small solver and planner smoke tests). Two of them are the exactness checks and must keep passing after any change to the solver: `TestSolveMatchesBruteForce` compares against a breadth-first search over all action sequences on small random games, and `TestSolveMatchesExhaustivePlans` compares against a naive enumeration of all (cost, inventory use) pairs on larger random games with contended inventories. Both build their games through `GetGameData` with synthetic JSON records.

Both solve every query four ways (`SolveEveryWay`): the way `Solve` does, and with each exact search on its own, through the internal `SolveWithLimit(..., ExactSearch)` overload (`Yggdrasil.csproj` makes internals visible to `Tests` for this). The games are small enough that the normal way rarely gets as far as the count search, so the `ExactSearch.Counts` runs are what check it; `ExactSearch.WideLabels` checks the array-backed labels that real inputs only need if the count search gives up.

`TestSolveRandomInventories` runs about 9,000 random queries on the real DQM3 data, including the large inventories that are hard for the solver. Every plan must work when simulated and be proven shortest, and the total plan length per row must equal a regression value, which has to be re-derived when the game data changes (like the exact counts above).

Three tests are about the order of the steps and about solving again after a step, which the web app does: `TestSolveUsesOwnedMonstersFirst` (the plan for Corvus with and without a Dragonthorn and a Cyclops in the inventory; its numbers are regression values too), `TestSolveAgreesWithItself` (following a plan and solving again after every action gives the rest of the plan each time) and `TestSolveWithKnownLength`.

The web app has no automated tests. Check a change to it in a browser, at phone and desktop widths and in both themes.
