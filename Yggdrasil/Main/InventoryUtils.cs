using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Yggdrasil.Json;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Main
{
    [InlineArray(526)]
    public struct Inventory
    {
        private byte m_Element;
    }

    public static class InventoryUtils
    {
        public static Inventory Scout(this Inventory inventory, Monster monster)
        {
            inventory[monster.ID]++;
            return inventory;
        }

        public static Inventory Synthesize(this Inventory inventory, Synthesis synthesis)
        {
            foreach (Monster ingredient in synthesis.GetIngredients())
            {
                inventory[ingredient.ID]--;
            }
            inventory[synthesis.Result.ID]++;
            return inventory;
        }

        public static bool CanSynthesize(this Inventory inventory, Synthesis synthesis)
        {
            foreach (Monster ingredient in synthesis.GetIngredients())
            {
                if (inventory[ingredient.ID] > 0)
                {
                    inventory[ingredient.ID]--;
                }
                else
                {
                    return false;
                }
            }
            return true;
        }
    }
}
