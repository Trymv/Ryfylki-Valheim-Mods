using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Adds things to what a settler carries, in amounts for each prefab name.</summary>
    internal static class Goods
    {
        public static void Add(Dictionary<string, int> carried, string prefabName, int amount)
        {
            if (amount > 0)
            {
                carried.TryGetValue(prefabName, out int before);
                carried[prefabName] = before + amount;
            }
        }

        /// <param name="leftOut">An item that is not added, or null.</param>
        public static void AddDrops(Dictionary<string, int> carried, DropTable table, GameObject leftOut = null)
        {
            // The game uses the same list again for the next roll.
            foreach (ItemDrop.ItemData item in table.GetDropListItems().Where(item => leftOut == null || item.m_dropPrefab != leftOut).ToList())
            {
                Add(carried, item.m_dropPrefab.name, item.m_stack);
            }
        }

        /// <summary>More or less of everything than usual, such as after research.</summary>
        /// <param name="factor">1 for the normal amount.</param>
        /// <param name="find">Adds the normal amount.</param>
        public static void AddTimes(Dictionary<string, int> carried, float factor, System.Action<Dictionary<string, int>> find)
        {
            Dictionary<string, int> found = new Dictionary<string, int>();
            find(found);
            found.ToList().ForEach(goods => Add(carried, goods.Key, WorkMath.WholeAmount(goods.Value * factor, Random.value)));
        }

        /// <summary>Puts everything on the ground.</summary>
        public static void Drop(Dictionary<string, int> carried, Vector3 place)
        {
            foreach (KeyValuePair<string, int> goods in carried)
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(goods.Key);
                int left = prefab == null ? 0 : goods.Value;
                while (left > 0)
                {
                    ItemDrop.ItemData item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
                    item.m_dropPrefab = prefab;
                    item.m_stack = Mathf.Min(left, item.m_shared.m_maxStackSize);
                    ItemDrop.DropItem(item, item.m_stack, place, Quaternion.identity);
                    left -= item.m_stack;
                }
            }

            carried.Clear();
        }

        /// <summary>What somebody gets who picks a plant.</summary>
        public static void AddPicked(Dictionary<string, int> carried, Pickable plant)
        {
            int amount = plant.m_dontScale ? plant.m_amount : Mathf.Max(plant.m_minAmountScaled, Game.instance.ScaleDrops(plant.m_itemPrefab, plant.m_amount));
            Add(carried, plant.m_itemPrefab.name, amount);
            if (!plant.m_extraDrops.IsEmpty())
            {
                AddDrops(carried, plant.m_extraDrops);
            }
        }

        public static bool TryTake(Dictionary<string, int> carried, string prefabName, int amount)
        {
            carried.TryGetValue(prefabName, out int before);
            if (before < amount)
            {
                return false;
            }

            carried[prefabName] = before - amount;
            if (before == amount)
            {
                carried.Remove(prefabName);
            }

            return true;
        }
    }
}
