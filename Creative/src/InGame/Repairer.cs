using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    internal static class Repairer
    {
        public static void RepairEverything(Player player, float radius)
        {
            int itemCount = RepairItems(player);
            int pieceCount = RepairPieces(player.transform.position, radius);
            player.Message(MessageHud.MessageType.Center, $"Repaired {itemCount} items and {pieceCount} building pieces");
        }

        private static int RepairItems(Player player)
        {
            List<ItemDrop.ItemData> wornItems = player.GetInventory().GetAllItems()
                .Where(item => item.m_shared.m_useDurability && item.m_durability < item.GetMaxDurability()).ToList();
            foreach (ItemDrop.ItemData item in wornItems)
            {
                item.m_durability = item.GetMaxDurability();
            }

            return wornItems.Count;
        }

        private static int RepairPieces(Vector3 centre, float radius)
        {
            return WearNTear.GetAllInstances().ToList()
                .Where(piece => piece != null && Vector3.Distance(piece.transform.position, centre) <= radius)
                .Count(piece => piece.Repair());
        }
    }
}
