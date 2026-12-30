using HarmonyLib;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>Everything in the inventory window that changes the open chest waits for the turn of <see cref="SharedChest"/>.</summary>
    internal static class SharedChestClicks
    {
        private static bool ChangesChest(InventoryGui window, InventoryGrid grid, ItemDrop.ItemData item, InventoryGrid.Modifier modifier)
        {
            bool isInChest = SharedChest.IsContentOfOpenChest(grid.GetInventory());
            if (GameAccess.DraggedItem(window) != null)
            {
                return isInChest || SharedChest.IsContentOfOpenChest(GameAccess.DraggedFrom(window));
            }

            bool isMoved = modifier == InventoryGrid.Modifier.Move || (modifier == InventoryGrid.Modifier.Drop && isInChest);
            return item != null && isMoved;
        }

        [HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
        internal static class SelectPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item, Vector2i pos, InventoryGrid.Modifier mod)
            {
                bool isDragging = GameAccess.DraggedItem(__instance) != null;
                return !ChangesChest(__instance, grid, item, mod) || !SharedChest.MustWait(() => SelectAgain(__instance, grid, item, pos, mod, isDragging));
            }

            /// <summary>Only when the player would still click the same, and not when somebody else was faster.</summary>
            private static void SelectAgain(InventoryGui window, InventoryGrid grid, ItemDrop.ItemData seen, Vector2i place, InventoryGrid.Modifier modifier, bool wasDragging)
            {
                ItemDrop.ItemData item = grid.GetInventory().GetItemAt(place.x, place.y);
                bool isDragging = GameAccess.DraggedItem(window) != null;
                if (isDragging == wasDragging && SharedChest.IsSameKind(item, seen))
                {
                    GameAccess.SelectItem(window, grid, item, place, modifier);
                }
            }
        }

        [HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
        internal static class RightClickPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(InventoryGrid grid, ItemDrop.ItemData item)
            {
                return item == null || !SharedChest.IsContentOfOpenChest(grid.GetInventory()) || !SharedChest.MustWait(() => UseAgain(grid.GetInventory(), item));
            }

            private static void UseAgain(Inventory chest, ItemDrop.ItemData seen)
            {
                ItemDrop.ItemData item = SharedChest.FindAgain(chest, seen);
                if (item != null)
                {
                    Player.m_localPlayer.UseItem(chest, item, true);
                }
            }
        }

        [HarmonyPatch(typeof(InventoryGui), "OnTakeAll")]
        internal static class TakeAllPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(InventoryGui __instance) => !SharedChest.MustWait(() => GameAccess.TakeAllFromChest(__instance));
        }

        [HarmonyPatch(typeof(InventoryGui), "OnStackAll")]
        internal static class StackAllPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(InventoryGui __instance) => !SharedChest.MustWait(() => GameAccess.StackAllInChest(__instance));
        }

        [HarmonyPatch(typeof(InventoryGui), "OnDropOutside")]
        internal static class DropOutsidePatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(InventoryGui __instance)
            {
                return !SharedChest.IsContentOfOpenChest(GameAccess.DraggedFrom(__instance)) || !SharedChest.MustWait(() => GameAccess.DropOutside(__instance));
            }
        }
    }
}
