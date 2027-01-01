using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Yggdrasil.Baker.Emit;
using Yggdrasil.Baker.Rules;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Baker
{
    /// <summary>
    /// The Baker makes the games when the solution is built, so that nothing has to make them when the program runs.
    ///
    /// For each game it reads the data files (Data, which are part of this program), applies the rules of the games (Rules), and writes what came out as C# code (Emit)
    /// into the folder that it is given. That code is the whole source of the assembly Yggdrasil.Games, whose project runs the Baker before it compiles.
    /// So a mistake in the data stops the build, here, and not a player's browser.
    ///
    /// Usage: Yggdrasil.Baker [folder]
    /// A file that would not change is not written, so that a build that changes nothing about the games compiles nothing again.
    /// A file with generated code that is not one of this run's is deleted. Exits with 0 if all went well.
    /// </summary>
    internal static class Program
    {
        internal static int Main(string[] args)
        {
            // The same code, whatever the language of the machine that builds it.
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: Yggdrasil.Baker <the folder to write the code of the games into>");
                return 2;
            }

            try
            {
                string folder = Path.GetFullPath(args[0]);
                Directory.CreateDirectory(folder);
                HashSet<string> files = new(StringComparer.OrdinalIgnoreCase);
                List<string> changed = [];
                List<string> summary = [];

                void Write(string fileName, string code)
                {
                    string path = Path.Combine(folder, fileName);
                    files.Add(path);
                    // With a byte order mark: the names of the Monsters are not all ASCII, and a compiler should not have to guess.
                    byte[] bytes = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(code)];
                    if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                    {
                        File.WriteAllBytes(path, bytes);
                        changed.Add(fileName);
                    }
                }

                foreach (Game game in GameUtils.AllGames)
                {
                    GameData gameData = GameDataBuilder.Build(game);
                    foreach ((string fileName, string code) in GameEmitter.Emit(gameData))
                    {
                        Write(fileName, code);
                    }
                    summary.Add($"{GameUtils.GetShortName(game)}: {gameData.MonsterIdToMonster.Length} Monsters, {gameData.Recipes.Length} recipes, {gameData.SolverIndex.SynthResults.Length} Syntheses, {gameData.Locations.Length} progress levels");
                }
                (string gamesFileName, string gamesCode) = GameEmitter.EmitGames(GameUtils.AllGames);
                Write(gamesFileName, gamesCode);

                foreach (string path in Directory.GetFiles(folder, "*.g.cs").Where(path => !files.Contains(path)))
                {
                    File.Delete(path);
                    changed.Add(Path.GetFileName(path));
                }

                if (changed.Count > 0)
                {
                    Console.WriteLine($"Yggdrasil.Baker wrote {string.Join(", ", changed)} ({string.Join("; ", summary)}).");
                }
                return 0;
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException)
            {
                // In the form that a build shows as an error of its own.
                Console.Error.WriteLine($"Yggdrasil.Baker : error BAKE001: {exception.Message}");
                return 1;
            }
        }
    }
}
