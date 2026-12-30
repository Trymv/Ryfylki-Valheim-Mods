using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>Keys for moving items, and for marking the item below the mouse.</summary>
    internal static class InventoryKeys
    {
        public static void Update(Player player)
        {
            bool isInventoryOpen = InventoryGui.IsVisible();
            if (isInventoryOpen ? !CanUseInventory() : !Keys.CanPlay(player))
            {
                return;
            }

            if (Keys.IsPressed(QualityOfLifePlugin.Options.StackKey))
            {
                ChestMover.PutAway(player);
            }
            else if (Keys.IsPressed(QualityOfLifePlugin.Options.RestockKey))
            {
                ChestMover.Restock(player);
            }
            else if (isInventoryOpen)
            {
                MarkHoveredItem(player);
            }
        }

        private static bool CanUseInventory()
        {
            return !TextInput.IsVisible() && !Console.IsVisible() && !UnifiedPopup.IsVisible() && !Menu.IsVisible() && (Chat.instance == null || !Chat.instance.HasFocus())
                && GameAccess.DraggedItem(InventoryGui.instance) == null && !InventoryGui.instance.m_splitDialog.IsActive;
        }

        private static void MarkHoveredItem(Player player)
        {
            ItemDrop.ItemData item = GameAccess.HoveredItem(GameAccess.PlayerGrid(InventoryGui.instance));
            if (item == null)
            {
                return;
            }

            QualityOptions options = QualityOfLifePlugin.Options;
            if (options.Favourites.Value && Keys.IsPressed(options.FavouriteKey))
            {
                ItemMarks.ToggleFavourite(item);
            }
            else if (options.QuickStack.Value && Keys.IsPressed(options.KeepKey))
            {
                ItemMarks.ToggleKeptType(player, item);
            }
            else if (options.AutoShield.Value && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield && Keys.IsPressed(options.AutoShieldKey))
            {
                ItemMarks.ToggleAutoShield(player, item);
            }
        }
    }
}
