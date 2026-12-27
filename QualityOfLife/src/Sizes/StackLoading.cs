using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Sizes
{
    /// <summary>
    /// The game cuts stacks that are too large when it loads a character or a chest, and the rest is lost. That could happen
    /// when a server has smaller stacks than the player's own world, so here the stack keeps its size.
    /// </summary>
    [HarmonyPatch(typeof(Inventory), "AddItem", typeof(int), typeof(int), typeof(float), typeof(Vector2i), typeof(bool), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Dictionary<string, string>), typeof(int), typeof(bool), typeof(bool), typeof(bool))]
    internal static class StackLoading
    {
        internal struct Changed
        {
            public ItemDrop.ItemData.SharedData Item;
            public int StackSize;
        }

        private static void Prefix(int prefabHash, int stack, out Changed __state)
        {
            __state = default;
            GameObject prefab = ObjectDB.instance.GetItemPrefab(prefabHash);
            ItemDrop item = prefab == null ? null : prefab.GetComponent<ItemDrop>();
            ItemDrop.ItemData.SharedData shared = item == null ? null : item.m_itemData.m_shared;
            if (shared != null && shared.m_maxStackSize > 1 && stack > shared.m_maxStackSize)
            {
                __state = new Changed { Item = shared, StackSize = shared.m_maxStackSize };
                shared.m_maxStackSize = stack;
            }
        }

        private static void Finalizer(Changed __state)
        {
            if (__state.Item != null)
            {
                __state.Item.m_maxStackSize = __state.StackSize;
            }
        }
    }
}
