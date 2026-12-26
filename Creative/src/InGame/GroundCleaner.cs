using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    internal static class GroundCleaner
    {
        /// <summary>Removes items that lie loose. Placed items, chests, item stands, graves and swimming fish are left alone.</summary>
        public static void RemoveNearby(Player player, float radius)
        {
            List<ItemDrop> items = Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None)
                .Where(item => Vector3.Distance(item.transform.position, player.transform.position) <= radius)
                .Where(IsLoose).ToList();
            foreach (ItemDrop item in items)
            {
                item.GetComponent<ZNetView>().ClaimOwnership();
                ZNetScene.instance.Destroy(item.gameObject);
            }

            player.Message(MessageHud.MessageType.Center, $"Removed {items.Sum(item => item.m_itemData.m_stack)} items from the ground");
        }

        private static bool IsLoose(ItemDrop item)
        {
            ZNetView view = item.GetComponent<ZNetView>();
            Fish fish = item.GetComponent<Fish>();
            return view != null && view.IsValid() && !item.IsPiece() && (fish == null || fish.IsOutOfWater());
        }
    }
}
