using System.Linq;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>What the settlers eat. The shared chest comes first, and then the settler's own chest.</summary>
    internal static class FoodStore
    {
        public static float ValueOf(ItemDrop.ItemData item) => item.m_shared.m_food + item.m_shared.m_foodStamina + item.m_shared.m_foodEitr;

        public static bool IsFood(ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && item.m_shared.m_food > 0f;

        public static int CountMeals(Container chest) => ChestAccess.ItemsIn(chest).Where(IsFood).Sum(item => item.m_stack);

        /// <summary>Whether there is something to eat in the chests this settler eats from.</summary>
        public static bool HasFood(CommanderTable table, SettlerRecord settler)
        {
            return CountMeals(table.Objects.FindChest(table.Record.FoodChestId)) > 0 || CountMeals(table.Objects.FindChest(settler.ChestId)) > 0;
        }

        public static bool IsHungry(SettlerRecord settler) => IsHungry(settler, ZNet.instance.GetTimeSeconds());

        /// <param name="time">In seconds of the world's clock.</param>
        public static bool IsHungry(SettlerRecord settler, double time) => time >= settler.FedUntil;

        /// <returns>True when the settler has eaten something new.</returns>
        public static bool TryEat(CommanderTable table, SettlerRecord settler) => TryEat(table, settler, ZNet.instance.GetTimeSeconds());

        /// <param name="time">When the settler eats, in seconds of the world's clock.</param>
        public static bool TryEat(CommanderTable table, SettlerRecord settler, double time)
        {
            return TryEatFrom(table.Objects.FindChest(table.Record.FoodChestId), table, settler, time) || TryEatFrom(table.Objects.FindChest(settler.ChestId), table, settler, time);
        }

        private static bool TryEatFrom(Container chest, CommanderTable table, SettlerRecord settler, double time)
        {
            ItemDrop.ItemData best = ChestAccess.TryUse(chest) ? ChestAccess.ItemsIn(chest).Where(IsFood).OrderByDescending(ValueOf).FirstOrDefault() : null;
            if (best == null)
            {
                return false;
            }

            settler.MealValue = ValueOf(best);
            settler.FedUntil = time + EnvMan.instance.m_dayLengthSec * SettlersPlugin.Options.MealDays.Value;
            chest.GetInventory().RemoveItem(best, 1);
            table.Save();
            return true;
        }
    }
}
