using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Main
{
    [InlineArray(526)]
    public struct Inventory : IEquatable<Inventory>
    {
        private byte m_Element;

        public readonly bool Equals(Inventory other)
        {
            ReadOnlySpan<byte> span1 = this;
            ReadOnlySpan<byte> span2 = other;
            return span1.SequenceEqual(span2);
        }

        public override readonly bool Equals(object? obj) => obj is Inventory other && Equals(other);

        public override readonly int GetHashCode()
        {
            HashCode hasher = new();
            ReadOnlySpan<byte> span1 = this;
            hasher.AddBytes(span1);
            return hasher.ToHashCode();
        }

        public static bool operator ==(Inventory left, Inventory right) => left.Equals(right);

        public static bool operator !=(Inventory left, Inventory right) => !(left == right);
    }

    public static class InventoryUtils
    {
        public static Inventory FromDict(this Dictionary<Monster, int> dictInventory)
        {
            Inventory inventory = new();
            foreach ((Monster monster, int count) in dictInventory)
            {
                inventory[monster.ID] = (byte)count;
            }
            return inventory;
        }

        public static Inventory AddMonster(this Inventory inventory, Monster monster)
        {
            inventory[monster.ID]++;
            return inventory;
        }

        public static Inventory? TrySynthesize(this Inventory inventory, Synthesis synthesis)
        {
            foreach (Monster ingredient in synthesis.GetIngredients())
            {
                if (inventory[ingredient.ID] > 0)
                {
                    inventory[ingredient.ID]--;
                }
                else
                {
                    return default;
                }
            }
            inventory[synthesis.Result.ID]++;
            return inventory;
        }
    }
}
