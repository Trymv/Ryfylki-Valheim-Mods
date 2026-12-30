using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>Takes things out of chests and puts them in, without disturbing a player who has the chest open.</summary>
    internal static class ChestAccess
    {
        /// <returns>False while somebody uses the chest.</returns>
        public static bool TryUse(Container chest)
        {
            if (chest == null || IsOpen(chest))
            {
                return false;
            }

            if (!chest.IsOwner())
            {
                chest.GetComponent<ZNetView>().ClaimOwnership();
            }

            // Another player may have changed the chest a moment ago.
            GameAccess.LoadChest(chest);
            return true;
        }

        /// <summary>By anybody. The game itself only knows this about the player of this computer.</summary>
        public static bool IsOpen(Container chest)
        {
            const int open = 1;
            ZDO data = chest.GetComponent<ZNetView>().GetZDO();
            bool isOpenElsewhere = data != null && !chest.IsOwner() && data.HasOwner() && data.GetInt(ZDOVars.s_inUse) == open;
            return chest.IsInUse() || isOpenElsewhere;
        }

        public static bool IsFull(Container chest) => chest.GetInventory().GetEmptySlots() == 0;

        public static List<ItemDrop.ItemData> ItemsIn(Container chest) => chest == null ? new List<ItemDrop.ItemData>() : chest.GetInventory().GetAllItems();

        public static int CountPrefab(Container chest, string prefabName) => ItemsIn(chest).Where(item => IsPrefab(item, prefabName)).Sum(item => item.m_stack);

        /// <summary>Call <see cref="TryUse"/> first.</summary>
        public static bool TryTake(Container chest, string prefabName, int amount)
        {
            if (CountPrefab(chest, prefabName) < amount)
            {
                return false;
            }

            int missing = amount;
            foreach (ItemDrop.ItemData item in ItemsIn(chest).Where(item => IsPrefab(item, prefabName)).ToList())
            {
                int taken = Mathf.Min(missing, item.m_stack);
                chest.GetInventory().RemoveItem(item, taken);
                missing -= taken;
            }

            return true;
        }

        /// <summary>Puts in as much as there is room for, and takes that out of the list. Call <see cref="TryUse"/> first.</summary>
        public static void PutIn(Container chest, Dictionary<string, int> carried)
        {
            foreach (string prefabName in carried.Keys.ToList())
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
                int left = prefab == null ? 0 : PutIn(chest.GetInventory(), prefab, carried[prefabName]);
                carried[prefabName] = left;
                if (left == 0)
                {
                    carried.Remove(prefabName);
                }
            }
        }

        /// <returns>What there was no room for.</returns>
        private static int PutIn(Inventory inventory, GameObject prefab, int amount)
        {
            ItemDrop.ItemData.SharedData shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            int left = amount;
            int room = RoomFor(inventory, shared);
            while (left > 0 && room > 0)
            {
                int stack = Mathf.Min(left, Mathf.Min(room, shared.m_maxStackSize));
                bool isAdded = inventory.AddItem(prefab, stack);
                left -= isAdded ? stack : 0;
                room = isAdded ? RoomFor(inventory, shared) : 0;
            }

            return left;
        }

        private static int RoomFor(Inventory inventory, ItemDrop.ItemData.SharedData shared)
        {
            return inventory.FindFreeStackSpace(shared.m_name, Game.m_worldLevel) + inventory.GetEmptySlots() * shared.m_maxStackSize;
        }

        private static bool IsPrefab(ItemDrop.ItemData item, string prefabName) => item.m_dropPrefab != null && item.m_dropPrefab.name == prefabName;
    }
}
