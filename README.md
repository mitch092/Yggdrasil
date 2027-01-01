# Yggdrasil

A synthesis planner for **Dragon Quest Monsters: The Dark Prince** (DQM3) and **Dragon Quest Monsters: The Withered World** (DQM4).

Tell it which monsters you have, how far you are in the game and which monster you want. It answers with the shortest list of steps (scout this, hatch that, synthesize these two) that gets you there, and proves that no shorter list exists. Recipes that take a monster that is hard to get (a metal slime, or one that only comes from an egg or in a special way) are left out wherever their result can be made without one, so a plan only asks for such a monster where it is needed.

**Use it here: <https://mitch092.github.io/Yggdrasil/>**

## What it does

- **Setup.** Pick your target, the latest location you have unlocked, and the monsters you own. Monsters are picked from a searchable list with their portraits; you can filter by family, search by name or number, and press Enter to take the best match.
- **Plan.** The steps, in order, with syntheses placed as early as possible and the monsters you own used before anything is scouted. A scouting step lists the places you have unlocked where the monster appears, with the season, weather or time of day it needs. *Done* ticks off the next step and updates your inventory; *Undo* takes it back. The plan depends on your inventory, your target and your progress, and on nothing else: it is worked out again whenever one of them changes, whether you edit the inventory yourself or tick off a step.
- **Recipes.** Look up a monster to see every recipe that names it, the recipes that make it, and where to find it. Recipes are shown the way the game states them: "Phantom Fencer + any Material monster", not a list of every Material monster.
- A switch at the top changes between the two games. Each keeps its own inventory, target and progress, saved in your browser.

Everything runs in the browser. There is no server, and nothing you enter leaves your device.

## How it works

- `Yggdrasil/` is a class library with what a game is made of and the solver. `SolverUtils.Solve` is a pure function that returns a shortest plan; see the comments in `Main/SolverUtils.cs` for how, and why the answer is exact.
- `Yggdrasil.Baker/` is a console program that makes the games when the solution is built: it has the data files (json) and the rules of the games (which recipes a plan may use is decided here, in `Rules/SolverIndexBuilder.cs`), and it writes what comes out as C# code.
- `Yggdrasil.Games/` is that code, compiled: the two games as constants. Its project runs the Baker before it compiles, so nothing about a game is read or worked out in the browser, and a mistake in the data stops the build.
- `WebApp/` is a Blazor WebAssembly app. The solver runs in a web worker, so the page never waits for it. Changes go into a channel that holds one job (a newer one replaces a waiting one), and a single loop feeds the solver from it.
- `Tests/` checks the data against exact counts, and the solver against brute-force searches and against itself on random made-up games (`CLAUDE.md` says how to run those for hours).

`CLAUDE.md` describes the architecture in more detail.

## Development

Requires the .NET 11 SDK. Publishing the site also needs the `wasm-tools` workload (`dotnet workload install wasm-tools`): the published site is compiled ahead of time to WebAssembly, which makes the solver about five times as fast in the browser. The dev server runs in the interpreter and does without the workload.

```bash
dotnet build                  # build everything (analyzer warnings are errors)
dotnet test                   # run all tests
dotnet run --project WebApp   # serve the site at http://localhost:5000
```

Every push to `main` publishes the site to GitHub Pages (`.github/workflows/gh-pages.yml`).

### Updating the game data

The data and the portraits are copied from [MetalKid's Databases](https://github.com/MetalKid/Databases). To refresh them:

```bash
git clone --depth 1 https://github.com/MetalKid/Databases ../Databases
dotnet run tools/UpdateGameData.cs -- ../Databases
dotnet test
```

The tests assert exact counts, so they fail when the data has changed. Check that the new numbers make sense, then update them.

Two things are maintained by hand, in `Yggdrasil.Baker/Data/*/reference`: the order in which locations unlock, and (for DQM3) where each grade of egg starts to appear. The DQM4 order is partly inferred from the game's map numbering; corrections are welcome.

## Credits

- Game data and monster portraits: [MetalKid's Databases](https://github.com/MetalKid/Databases) (MIT license, © Dan Lorenz), which also power the databases at <https://dev.metalkid.info/>. Its license is in `THIRD-PARTY-NOTICES.md`.
- UI components: [MudBlazor](https://mudblazor.com/).

This is an unofficial fan project. Dragon Quest, Dragon Quest Monsters and all related names, monsters and artwork are the property of Square Enix and its licensors. This project is not affiliated with or endorsed by them.
