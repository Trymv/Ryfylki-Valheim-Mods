using RyfylkiQualityOfLife.Chests;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>Destroys the item that the player holds with the mouse, after a question.</summary>
    internal static class TrashCan
    {
        public static void Use()
        {
            Player player = Player.m_localPlayer;
            InventoryGui window = InventoryGui.instance;
            ItemDrop.ItemData item = GameAccess.DraggedItem(window);
            if (item == null)
            {
                player.Message(MessageHud.MessageType.Center, "Pick up an item with the mouse first, then click Trash");
                return;
            }

            if (item.m_shared.m_questItem || ItemMarks.IsFavourite(item))
            {
                player.Message(MessageHud.MessageType.Center, "This item cannot be destroyed");
                return;
            }

            Inventory inventory = GameAccess.DraggedFrom(window);
            int amount = GameAccess.DraggedAmount(window);
            GameAccess.StopDragging(window);
            Ask(player, inventory, item, amount);
        }

        private static void Ask(Player player, Inventory inventory, ItemDrop.ItemData item, int amount)
        {
            string name = Localization.instance.Localize(item.m_shared.m_name);
            string question = $"{amount} x {name} will be gone for good.";
            UnifiedPopup.Push(new YesNoPopup("Destroy this item?", question, () => Destroy(player, inventory, item, amount), UnifiedPopup.Pop));
        }

        private static void Destroy(Player player, Inventory inventory, ItemDrop.ItemData item, int amount)
        {
            UnifiedPopup.Pop();
            if (!SharedChest.IsContentOfOpenChest(inventory) || !SharedChest.MustWait(() => Remove(player, inventory, item, amount)))
            {
                Remove(player, inventory, item, amount);
            }
        }

        private static void Remove(Player player, Inventory inventory, ItemDrop.ItemData chosenItem, int amount)
        {
            ItemDrop.ItemData item = SharedChest.FindAgain(inventory, chosenItem);
            if (player == null || item == null)
            {
                return;
            }

            player.RemoveEquipAction(item);
            player.UnequipItem(item, false);
            inventory.RemoveItem(item, amount);
        }
    }
}
