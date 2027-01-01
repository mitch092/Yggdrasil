// Refreshes the game data and the monster portraits from a checkout of https://github.com/MetalKid/Databases:
//
//     git clone --depth 1 https://github.com/MetalKid/Databases ../Databases
//     dotnet run tools/UpdateGameData.cs -- ../Databases
//
// For both games it copies
//   - the raw json tables that the Baker reads, into Yggdrasil.Baker/Data/Dqm3/raw and Yggdrasil.Baker/Data/Dqm4/raw;
//   - the portrait of every monster in Monster.json, into WebApp/wwwroot/sprites/dqm3 and dqm4 (and removes the portraits of monsters that are gone);
//   - the family icons, into WebApp/wwwroot/icons.
// It does not touch the hand-maintained tables in Yggdrasil.Baker/Data/*/reference, nor the egg pictures (those were cut out of their black background by hand).
//
// Afterwards, run "dotnet test". The tests assert exact counts of monsters, recipes, locations and so on, and regression totals of the solver,
// so they fail when the data has changed: check that the new numbers make sense, then update them. TestLocationProgressionNamesExist fails
// if a location in a reference table has been renamed, and a new location has to be added to LocationProgression.json before plans can use it.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;

(string Folder, string Name, string[] Tables)[] games =
[
    ("DragonQuestMonsters3", "Dqm3", ["Monster", "MonsterSynthesis", "MonsterLocation", "Location", "Season", "Weather", "EggType"]),
    ("DragonQuestMonsters4", "Dqm4", ["Monster", "MonsterSynthesis", "MonsterLocation", "Location", "TimeOfDay", "Environment"]),
];
// Both games use the family icons of the first: the second has none for the slime family.
string[] icons = ["slime", "dragon", "nature", "beast", "material", "demon", "undead", "boss"];

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet run tools/UpdateGameData.cs -- <the folder of a checkout of https://github.com/MetalKid/Databases>");
    return 1;
}
string source = Path.GetFullPath(args[0]);
string repo = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
string wwwroot = Path.Combine(repo, "WebApp", "wwwroot");
string iconsFrom = Path.Combine(source, games[0].Folder, "images", "Misc");
string unknownFrom = Path.Combine(source, games[0].Folder, "images", "Sprites", "unknown-thumb.png");

// Nothing is changed unless everything that is needed is there.
List<string> needed = [unknownFrom, .. icons.Select(icon => Path.Combine(iconsFrom, icon + ".png"))];
foreach ((string folder, _, string[] tables) in games)
{
    needed.AddRange(tables.Select(table => Path.Combine(source, folder, "data", "json", "raw", table + ".json")));
}
string[] absent = needed.Where(file => !File.Exists(file)).ToArray();
if (absent.Length > 0)
{
    Console.Error.WriteLine("Not found:" + Environment.NewLine + string.Join(Environment.NewLine, absent));
    return 1;
}

foreach ((string folder, string name, string[] tables) in games)
{
    string tablesFrom = Path.Combine(source, folder, "data", "json", "raw");
    string tablesTo = Path.Combine(repo, "Yggdrasil.Baker", "Data", name, "raw");
    foreach (string table in tables)
    {
        File.Copy(Path.Combine(tablesFrom, table + ".json"), Path.Combine(tablesTo, table + ".json"), overwrite: true);
    }

    string spritesFrom = Path.Combine(source, folder, "images", "Sprites");
    string spritesTo = Path.Combine(wwwroot, "sprites", name.ToLowerInvariant());
    Directory.CreateDirectory(spritesTo);
    HashSet<string> portraits = [];
    List<string> missing = [];
    using JsonDocument monsters = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(tablesTo, "Monster.json")));
    foreach (JsonElement monster in monsters.RootElement.EnumerateArray())
    {
        // Rows without a number stand for a whole family and rank ("Dragon Family (D)"). They have no portrait of their own.
        if (monster.GetProperty("Number").ValueKind == JsonValueKind.Null)
        {
            continue;
        }
        // The app asks for exactly this name (GameView.SpriteUrl), and the site's server tells upper case from lower case.
        string portrait = monster.GetProperty("Identifier").GetString() + "-thumb.png";
        if (File.Exists(Path.Combine(spritesFrom, portrait)))
        {
            File.Copy(Path.Combine(spritesFrom, portrait), Path.Combine(spritesTo, portrait), overwrite: true);
            portraits.Add(portrait);
        }
        else
        {
            // The app shows sprites/unknown-thumb.png for these.
            missing.Add(monster.GetProperty("Name").GetString() ?? portrait);
        }
    }
    foreach (string file in Directory.GetFiles(spritesTo, "*.png").Where(file => !portraits.Contains(Path.GetFileName(file))))
    {
        File.Delete(file);
    }
    Console.WriteLine($"{name}: {tables.Length} tables, {portraits.Count} of {portraits.Count + missing.Count} portraits");
    if (missing.Count > 0)
    {
        Console.WriteLine($"{name}: no portrait for {string.Join(", ", missing)}");
    }
}

foreach (string icon in icons)
{
    File.Copy(Path.Combine(iconsFrom, icon + ".png"), Path.Combine(wwwroot, "icons", icon + ".png"), overwrite: true);
}
File.Copy(unknownFrom, Path.Combine(wwwroot, "sprites", "unknown-thumb.png"), overwrite: true);

Console.WriteLine("Done. Now run \"dotnet test\" and update the numbers that the tests assert (see the notes at the top of this file).");
return 0;

static string ThisFile([CallerFilePath] string path = "") => path;
