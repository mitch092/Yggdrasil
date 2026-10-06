using System.Collections.Frozen;

namespace Yggdrasil.Main
{
    public static class GameDataUtils
    {
        public sealed record Monster(int ID, string Name, FamilyType Family, RankType Rank);

        public abstract record Ingredients;
        public sealed record Parents(Monster A, Monster B);
        public sealed record Grandparents(Monster A, Monster B, Monster C, Monster D);

        public sealed record Fusion(Ingredients Ingredients, Monster Result);

        public sealed record GameData(
            // Array of size 526.
            // Given the Monster's ID, find its record.
            Monster[] MonstersbyId,

            // Given the Monster's name, find its record.
            FrozenDictionary<string, Monster> MonstersByName,

            // Array of size 526.
            // Given the Monster's ID, find all fusions that produce Monster.
            // i.e. King Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            FrozenSet<Fusion>[] FusionsByResult,

            // Array of size 526.
            // Given the Monster's ID, find all fusions that consume Monster.
            // i.e. Behemoth Slime => ((Behemoth Slime, Behemoth Slime), King Slime)
            FrozenSet<Fusion>[] FusionsByParent,

            // Array of size 526.
            // Given the Monster's ID, returns every Monster that is part of its entire, concrete fusion graph (aka, all of its possible ancestors).
            FrozenSet<Fusion>[] RelevantMonsters,

            // Array of size 35.
            // Given the LocationProgress ID, returns all Monsters that can be scouted at that point in the game.
            FrozenSet<Monster>[] ScoutableMonsters);
    }
}
