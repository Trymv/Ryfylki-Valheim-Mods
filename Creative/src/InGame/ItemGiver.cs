using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>Puts items in the inventory, and on the ground when it is full.</summary>
    internal static class ItemGiver
    {
        private const int MostStacksOnGround = 10;

        public static void Give(Player player, CatalogItem item, int amount, int quality)
        {
            int remaining = amount;
            int stacksOnGround = 0;
            while (remaining > 0 && stacksOnGround < MostStacksOnGround)
            {
                ItemDrop.ItemData stack = CreateStack(item, remaining, quality);
                int stackSize = stack.m_stack;
                if (!player.GetInventory().AddItem(stack))
                {
                    // The inventory leaves the number that did not fit in the stack.
                    Drop(player, stack);
                    stacksOnGround++;
                }

                remaining -= stackSize;
            }

            int given = amount - Mathf.Max(0, remaining);
            string place = stacksOnGround > 0 ? ". The inventory is full, so some are on the ground" : string.Empty;
            player.Message(MessageHud.MessageType.TopLeft, $"{item.Name} x{given}{place}", 0, item.Icon);
        }

        private static ItemDrop.ItemData CreateStack(CatalogItem item, int wantedCount, int quality)
        {
            ItemDrop.ItemData stack = item.Item.Clone();
            stack.m_dropPrefab = item.Prefab;
            stack.m_stack = Mathf.Min(wantedCount, Mathf.Max(1, stack.m_shared.m_maxStackSize));
            stack.m_quality = Mathf.Clamp(quality, 1, item.HighestQuality);
            stack.m_durability = stack.GetMaxDurability();
            stack.m_worldLevel = (byte)Game.m_worldLevel;
            stack.m_cheated = !PlayerProfile.s_bypassCheatChecks;
            stack.m_pickedUp = false;
            return stack;
        }

        private static void Drop(Player player, ItemDrop.ItemData stack)
        {
            Vector3 position = player.transform.position + player.transform.forward + Vector3.up;
            ItemDrop.DropItem(stack, stack.m_stack, position, Quaternion.identity);
        }
    }
}
