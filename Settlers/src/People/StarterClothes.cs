using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>What new settlers wear when they come to the town.</summary>
    internal static class StarterClothes
    {
        private static readonly string[] s_prefabs = { "ArmorRagsChest", "ArmorRagsLegs" };

        public static void Dress(SettlerRecord settler)
        {
            foreach (string name in s_prefabs)
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(name);
                if (prefab == null)
                {
                    SettlersPlugin.Log.LogWarning($"The game has no {name}, so {settler.Name} comes without it.");
                }
                else
                {
                    GearBox.Give(settler, MakeItem(prefab));
                }
            }
        }

        private static ItemDrop.ItemData MakeItem(GameObject prefab)
        {
            ItemDrop.ItemData item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();

            // Items are saved by the name of their prefab.
            item.m_dropPrefab = prefab;
            item.m_stack = 1;
            item.m_durability = item.GetMaxDurability();
            return item;
        }
    }
}
