# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Yggdrasil is a synthesis planner for a monster-collecting game: given the player's inventory, a target monster and how far they have progressed, it should produce the shortest ordered list of scout / egg / synthesize actions that yields the target. The data layer is built; the solver itself (`SolverUtils.Solve`) is an unimplemented stub, and the web UI is still the default Blazor template.

## Commands

Requires the .NET 11 SDK (`net11.0`, set for every project in `Directory.Build.props`). The solution file is `Yggdrasil.slnx`.

```bash
dotnet build                                   # build everything
dotnet test                                    # run all tests (MSTest)
dotnet test --filter "Name=TestGetGameData"    # run a single test by method name
dotnet test --filter "Name~Deserialize"        # run tests whose name contains a substring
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
3. **`Main/GameDataUtils.cs`** — `GetGameData()` turns the JSON records into a `GameData` record: a set of precomputed lookup tables (arrays indexed by monster ID or by progression level) intended to be built once and shared by the solver.
4. **`Main/SolverUtils.cs`** — defines the output vocabulary (`GameAction` → `AcquireAction` with `AcquireType` Scout/Egg/Special, or `SynthAction`) and the `Solve` signature. The body throws `NotImplementedException`; its XML doc comment is the spec for the intended behaviour. The solver tests in `Tests/Tests.cs` are commented out and use older signatures.
5. **`Main/InventoryUtils.cs`** — `Inventory` is an `[InlineArray(526)]` struct of `byte` counts indexed by monster ID, with value equality and hashing so it can serve as a search-state key. Its extension methods take the struct by value and return the modified copy.

### Domain rules encoded in `GameDataUtils`

These are easy to miss and span several methods:

- **Monster IDs** are `Monster.json`'s `Number` minus 1, giving 0–525. Rows with a null `Number` are placeholders (e.g. `"??? Family (A)"`) and are dropped, which is why 606 JSON rows become 526 monsters. `Inventory`'s fixed size of 526 depends on this count.
- **Recipes are flattened to concrete monster pairs.** A parent slot in `Syntheses.json` is either a monster name or a constraint string like `"Dragon Family (D)"` (parsed by `FamilyRankRegex`). `GetAllParentSyntheses` expands the three cases — monster × monster, monster × family, family × family — into every matching concrete pair. This expansion is why 714 JSON recipes become ~145k `Synthesis` records.
- **"Special" ingredients** are ones named explicitly in a recipe rather than produced by a family/rank constraint (`Parent1IsSpecial` / `Parent2IsSpecial`; grandparent recipes are always all-special). Reverse search (`SpecialIngredientMonsterIdToResultMonsters`) only considers special ingredients.
- **Canonical ordering.** `Parents` and `Grandparents` sort their monsters by ID in the constructor so that record equality deduplicates recipes regardless of input order.
- **Pruning order in `GetGameData` matters:** distinct → drop recipes whose result is also an ingredient → drop non-special duplicates of special recipes → classify monsters → drop recipes that use egg-only or specially-obtained ingredients (unless that would leave a monster with no recipe) → assign `Synthesis.ID` by final position.
- **Monster acquisition classes.** A monster that is neither scoutable anywhere nor the result of any synthesis is "special"; those with an egg type are egg-only (unlocked at the location given by `EggGradeUnlock.json`), and the remainder are `SpeciallyObtainedMonsters`.
- **Progression levels** are the 35 entries of `LocationProgression.json` ordered by `unlock_order`, used as indices 0–34. The per-level scoutable and egg-only sets are cumulative (`UnionSets`): each level includes everything from earlier levels.

### Tests as data invariants

Most tests in `Tests/Tests.cs` assert exact counts (526 monsters, 144821 syntheses, 35 locations, and so on). Any change to the JSON data or to the pruning logic will shift these numbers, so expect to re-derive and update them deliberately. Where a code comment and a test disagree on a size (the `SynthIdToSynth` comment says 166307), the test is current.
