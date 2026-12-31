# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Yggdrasil is a synthesis planner for a monster-collecting game: given the player's inventory, a target monster and how far they have progressed, it should produce the shortest ordered list of scout / egg / synthesize actions that yields the target. The data layer and the solver (`SolverUtils.Solve`) are built; the web UI is still the default Blazor template.

## Commands

Requires the .NET 11 SDK (`net11.0`, set for every project in `Directory.Build.props`). The solution file is `Yggdrasil.slnx`.

```bash
dotnet build                                   # build everything
dotnet test                                    # run all tests (MSTest)
dotnet test --filter "Name=TestGetGameData"    # run a single test by method name
dotnet test --filter "Name~Deserialize"        # run tests whose name contains a substring (needed for [DataRow] tests)
dotnet run --project WebApp                    # serve the Blazor WASM app at http://localhost:5000
```

There is no separate lint step: `Directory.Build.props` turns on .NET analyzers (`AnalysisMode=Recommended`) with `TreatWarningsAsErrors`, so analyzer warnings fail the build.

Deployment is automatic: every push to `main` runs `.github/workflows/gh-pages.yml`, which publishes `WebApp` with `-p:GHPages=true` and force-pushes `publish/wwwroot` to the `gh-pages` branch.

## Build settings that affect how code must be written

All set solution-wide in `Directory.Build.props`:

- `ImplicitUsings` is **disabled** — every file needs explicit `using` directives, including `System`, `System.Linq` and `System.Collections.Generic`. (The Tests project adds only a global using for `Microsoft.VisualStudio.TestTools.UnitTesting`.)
- `Nullable` is enabled and warnings are errors, so nullability mistakes break the build.
- `CheckForOverflowUnderflow` is on — integer arithmetic throws on overflow. This matters for `Inventory`, whose per-monster counts are `byte`.

## Architecture

Three projects:

- **`Yggdrasil/`** — class library holding all game data and logic. No package dependencies.
- **`Tests/`** — MSTest project referencing `Yggdrasil`. Tests run in parallel at method level (`MSTestSettings.cs`).
- **`WebApp/`** — Blazor WebAssembly app using MudBlazor, deployed to GitHub Pages. It does **not** yet reference the `Yggdrasil` project; a `ProjectReference` must be added before the UI can use the library.

### Data pipeline (in `Yggdrasil/`)

1. **`Data/**/*.json`** are compiled in as embedded resources (`<EmbeddedResource Include="Data\**" />`). Nothing is read from disk at runtime, which is what lets the library work inside WASM. Resource names follow `Yggdrasil.Data.<folder>.<File>.json`.
   - `raw/` — game-dump tables (`Monster.json`, `EggType.json`), PascalCase keys.
   - `computed/` — derived tables (`Syntheses.json`, `MonsterLocations.json`).
   - `reference/` — hand-maintained progression tables (`LocationProgression.json`, `EggGradeUnlock.json`), snake_case keys mapped with `[JsonPropertyName]`.
2. **`Json/*JsonUtils.cs`** — one static class per data file, each with a `ResourcePath` constant, a record matching the JSON shape, and a `Get…Json()` loader built on `JsonUtils.GetJsonObject<T>`. Adding a data file means adding one of these and a matching deserialize-count test.
3. **`Main/GameDataUtils.cs`** — `GetGameData()` turns the JSON records into a `GameData` record: a set of precomputed lookup tables (arrays indexed by monster ID or by progression level) intended to be built once and shared by the solver. Its last member is the `SolverIndex`.
4. **`Main/SolverIndexUtils.cs`** — `SolverIndex` is the solver's own view of the game data: flat arrays of the syntheses (ingredients, "used in" and "produced by" lists) and, per progression level, how each monster can be acquired and its from-scratch cost (`ScratchCosts`, the fewest actions with an empty inventory) with the synthesis that achieves it.
5. **`Main/SolverUtils.cs`** — the output vocabulary (`GameAction` → `AcquireAction` with `AcquireType` Scout/Egg/Special, or `SynthAction`) and the solver. See "The solver" below.
6. **`Main/InventoryUtils.cs`** — `Inventory` is an `[InlineArray(526)]` struct of `byte` counts indexed by monster ID, with value equality and hashing so it can serve as a search-state key. Its extension methods take the struct by value and return the modified copy.

### Domain rules encoded in `GameDataUtils`

These are easy to miss and span several methods:

- **Monster IDs** are `Monster.json`'s `Number` minus 1, giving 0–525. Rows with a null `Number` are placeholders (e.g. `"??? Family (A)"`) and are dropped, which is why 606 JSON rows become 526 monsters. `Inventory`'s fixed size of 526 depends on this count.
- **Recipes are flattened to concrete monster pairs.** A parent slot in `Syntheses.json` is either a monster name or a constraint string like `"Dragon Family (D)"` (parsed by `FamilyRankRegex`). `GetAllParentSyntheses` expands the three cases — monster × monster, monster × family, family × family — into every matching concrete pair. This expansion is why 714 JSON recipes become ~145k `Synthesis` records.
- **"Special" ingredients** are ones named explicitly in a recipe rather than produced by a family/rank constraint (`Parent1IsSpecial` / `Parent2IsSpecial`; grandparent recipes are always all-special). Reverse search (`SpecialIngredientMonsterIdToResultMonsters`) only considers special ingredients.
- **Canonical ordering.** `Parents` and `Grandparents` sort their monsters by ID in the constructor so that record equality deduplicates recipes regardless of input order.
- **Pruning order in `GetGameData` matters:** distinct → drop recipes whose result is also an ingredient → drop non-special duplicates of special recipes → classify monsters → drop recipes that use egg-only or specially-obtained ingredients (unless that would leave a monster with no recipe) → assign `Synthesis.ID` by final position.
- **Monster acquisition classes.** A monster that is neither scoutable anywhere nor the result of any synthesis is "special"; those with an egg type are egg-only (unlocked at the location given by `EggGradeUnlock.json`), and the remainder are `SpeciallyObtainedMonsters`.
- **Progression levels** are the 35 entries of `LocationProgression.json` ordered by `unlock_order`, used as indices 0–34. The per-level scoutable and egg-only sets are cumulative (`UnionSets`): each level includes everything from earlier levels.

### The solver (`Main/SolverUtils.cs`)

`Solve(gameData, inventory, target, progressLevel)` returns the shortest list of actions, with syntheses scheduled as early as possible. It always searches until its plan is proven to be the shortest: it is `SolveWithLimit(..., long.MaxValue).Actions`. `SolveWithLimit` takes a search limit and also returns `IsShortest`, for a caller that prefers a bounded amount of work to a proof. Both are pure: no static mutable state, and limits count search steps rather than time, so results are deterministic. Keep it that way.

The XML doc comments in the file explain each part and why it is correct. The shape of it:

- A plan is a tree: each monster in it is taken from the inventory (0 actions), acquired (1) or synthesized (1 + its ingredients). Without an inventory the cost of a monster is a fixed number (`ScratchCosts`). Pretending owned monsters are unlimited gives a lower bound (`ComputeRelaxedCosts`); if it equals the from-scratch cost, the from-scratch plan is returned.
- Otherwise `ReducedSearch` builds a reduced graph of only the monsters the inventory can make cheaper, tightens the lower bound by pricing the owned monsters that are in short supply (`TunePrices`, a Lagrangian relaxation), finds a first plan greedily (`Dive`), and usually a better one with a narrow label search.
- While the best plan still costs more than the lower bound, two exact searches take turns, in turns that double in length (the loop at the end of `SolveWithLimit`):
  - `Improve` runs `LabelSearch`: a dynamic program over (cost, how many of each contended owned monster is used) per monster. With a cap on labels per monster it is the narrow plan finder; without, it is exact. It is fast when few owned monster types are contended and hopeless with dozens, so it is not used once its labels need more than 128 bits.
  - `Branch` runs `CountSearch`: branch and bound on how often each recipe is used, bounded by a linear program (`CountProgram`, a dual simplex in floating point). It copes with any number of contended types, but can take long over small inputs that the label search finishes at once.
- `PlanTree.ToActions` turns the plan into the ordered action list.

Neither exact search can be dropped: each needs seconds to minutes for inputs that the other one finishes in milliseconds. The floating point in the count search can only cost time, never correctness: every bound it prunes with and every "no solution" is derived again in integer arithmetic (`Bound`, `Infeasible`), every plan is rebuilt from whole numbers and checked, and if the simplex gives up the label search finishes alone. Keep that property when changing it.

Typical queries take well under a millisecond. The slow ones (a few tenths of a second, native) have a large inventory with dozens of contended monster types, or a target that cannot be made although its relaxed cost is finite.

### Tests as data invariants

Most tests in `Tests/Tests.cs` assert exact counts (526 monsters, 144821 syntheses, 35 locations, and so on). Any change to the JSON data or to the pruning logic will shift these numbers, so expect to re-derive and update them deliberately. Where a code comment and a test disagree on a size (the `SynthIdToSynth` comment says 166307), the test is current.

### Solver tests

`Tests/SolverTests.cs` holds the solver tests (`Tests/Tests.cs` has a few small solver smoke tests, and some obsolete commented-out ones). Two of them are the exactness checks and must keep passing after any change to the solver: `TestSolveMatchesBruteForce` compares against a breadth-first search over all action sequences on small random games, and `TestSolveMatchesExhaustivePlans` compares against a naive enumeration of all (cost, inventory use) pairs on larger random games with contended inventories. Both build their games through `GetGameData` with synthetic JSON records.

Both solve every query four ways (`SolveEveryWay`): the way `Solve` does, and with each exact search on its own, through the internal `SolveWithLimit(..., ExactSearch)` overload (`Yggdrasil.csproj` makes internals visible to `Tests` for this). The games are small enough that the normal way rarely gets as far as the count search, so the `ExactSearch.Counts` runs are what check it; `ExactSearch.WideLabels` checks the array-backed labels that real inputs only need if the count search gives up.

`TestSolveRandomInventories` runs about 9,000 random queries on the real data, including the large inventories that are hard for the solver. Every plan must work when simulated and be proven shortest, and the total plan length per row must equal a regression value, which has to be re-derived when the game data changes (like the exact counts above).
