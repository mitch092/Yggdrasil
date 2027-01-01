using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;

namespace WebApp.Services
{
    /// <summary>
    /// Locations that belong together, for the list in which the player picks how far they are.
    /// </summary>
    /// <param name="Region">What they have in common, or null for a list without headings.</param>
    /// <param name="Locations"></param>
    public sealed record LocationGroup(string? Region, IReadOnlyList<Location> Locations);

    /// <summary>
    /// A game's data, with what the pages need on top of it: sprites, search, and the locations grouped by region.
    /// Nothing here touches GameData.SolverIndex, which is megabytes of tables that only the Solver's worker has a use for.
    /// </summary>
    public sealed class GameView
    {
        private const int NoMatch = int.MaxValue;

        private readonly string[] foldedNames;

        public GameView(GameData data)
        {
            ArgumentNullException.ThrowIfNull(data);
            Data = data;
            foldedNames = data.MonsterIdToMonster.Select(monster => Fold(monster.Name)).ToArray();
            Families = Enum.GetValues<FamilyType>().Where(family => data.MonsterIdToMonster.Any(monster => monster.Family == family)).ToArray();

            // Headings only help if every region is one stretch of the unlock order. In DQM3 the circles take turns, so its list has none.
            List<LocationGroup> groups = [];
            foreach (Location location in data.Locations)
            {
                if (groups.Count > 0 && groups[^1].Region == location.Region)
                {
                    ((List<Location>)groups[^1].Locations).Add(location);
                }
                else
                {
                    groups.Add(new LocationGroup(location.Region, new List<Location> { location }));
                }
            }
            bool grouped = groups.All(group => group.Region != null) && groups.Select(group => group.Region).Distinct().Count() == groups.Count;
            LocationGroups = grouped ? groups : [new LocationGroup(null, data.Locations)];
        }

        public GameData Data { get; }

        public Game Game => Data.Game;

        public Monster[] Monsters => Data.MonsterIdToMonster;

        /// <summary>
        /// The families that the game has Monsters of.
        /// </summary>
        public IReadOnlyList<FamilyType> Families { get; }

        public IReadOnlyList<LocationGroup> LocationGroups { get; }

        public Monster? GetMonster(int? id) => id is int index && index >= 0 && index < Monsters.Length ? Monsters[index] : null;

        public string SpriteUrl(Monster monster)
        {
            ArgumentNullException.ThrowIfNull(monster);
            return $"sprites/dqm{(int)Game}/{monster.Identifier}-thumb.png";
        }

        /// <summary>
        /// The name of a family as the games write it. The last family is the one that the games call "???".
        /// </summary>
        public static string FamilyName(FamilyType family) => family == FamilyType.Boss ? "???" : family.ToString();

        public static string FamilyIconUrl(FamilyType family) => $"icons/{family.ToString().ToLowerInvariant()}.png";

        /// <summary>
        /// The Monsters that match what the player typed, best match first. Without text: all of them, in the order of the game's own list.
        /// A match needs every word that was typed to be part of the name. Case, accents and punctuation do not matter, and a number finds the Monster with that number.
        /// If nothing matches, the Monsters whose name has the typed letters in that order are returned instead, which forgives a letter left out.
        /// </summary>
        public List<Monster> Search(string? text, FamilyType? family)
        {
            IEnumerable<Monster> pool = family is FamilyType wanted ? Monsters.Where(monster => monster.Family == wanted) : Monsters;
            string query = Fold(text ?? "");
            if (query.Length == 0)
            {
                return pool.ToList();
            }

            string[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string letters = query.Replace(" ", "", StringComparison.Ordinal);
            bool isNumber = letters.All(char.IsAsciiDigit);
            List<(int Score, Monster Monster)> matches = [];
            List<Monster> loose = [];
            foreach (Monster monster in pool)
            {
                string name = foldedNames[monster.ID];
                int score = Score(name, query, words);
                if (isNumber)
                {
                    string number = monster.Number.ToString(CultureInfo.InvariantCulture);
                    score = number == letters ? 0 : number.StartsWith(letters, StringComparison.Ordinal) ? Math.Min(score, 2) : score;
                }
                if (score != NoMatch)
                {
                    matches.Add((score, monster));
                }
                else if (letters.Length >= 3 && IsSubsequence(letters, name))
                {
                    loose.Add(monster);
                }
            }
            return matches.Count > 0
                ? matches.OrderBy(match => match.Score).ThenBy(match => match.Monster.Name, StringComparer.Ordinal).Select(match => match.Monster).ToList()
                : loose;
        }

        /// <summary>
        /// 0 for the name itself, 1 if the name starts with the query, 2 if every word of the query starts a word of the name, 3 if every word is somewhere in the name.
        /// </summary>
        private static int Score(string name, string query, string[] words)
        {
            if (name == query)
            {
                return 0;
            }
            if (name.StartsWith(query, StringComparison.Ordinal))
            {
                return 1;
            }
            int score = 2;
            foreach (string word in words)
            {
                if (name.StartsWith(word, StringComparison.Ordinal) || name.Contains(" " + word, StringComparison.Ordinal))
                {
                    continue;
                }
                if (!name.Contains(word, StringComparison.Ordinal))
                {
                    return NoMatch;
                }
                score = 3;
            }
            return score;
        }

        private static bool IsSubsequence(string letters, string name)
        {
            int next = 0;
            foreach (char c in name)
            {
                if (next < letters.Length && c == letters[next])
                {
                    next++;
                }
            }
            return next == letters.Length;
        }

        /// <summary>
        /// Text as the search compares it: lower case, without accents or punctuation, words separated by one space.
        /// </summary>
        public static string Fold(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            StringBuilder folded = new(text.Length);
            foreach (char original in text)
            {
                char c = char.ToLowerInvariant(original) switch
                {
                    'à' or 'á' or 'â' or 'ä' or 'ã' or 'å' => 'a',
                    'è' or 'é' or 'ê' or 'ë' => 'e',
                    'ì' or 'í' or 'î' or 'ï' => 'i',
                    'ò' or 'ó' or 'ô' or 'ö' or 'õ' or 'ø' => 'o',
                    'ù' or 'ú' or 'û' or 'ü' => 'u',
                    'ñ' => 'n',
                    'ç' => 'c',
                    char lower => lower,
                };
                if (char.IsAsciiLetterOrDigit(c))
                {
                    folded.Append(c);
                }
                else if ((char.IsWhiteSpace(c) || c == '-') && folded.Length > 0 && folded[^1] != ' ')
                {
                    folded.Append(' ');
                }
            }
            return folded.ToString().TrimEnd();
        }
    }
}
