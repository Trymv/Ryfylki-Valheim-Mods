using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>
    /// Older versions had slots in two hidden rows, which now belong to Ryfylki - UI. Without that mod the game drops everything
    /// in them on the ground when the player appears, so the items get normal places first.
    /// </summary>
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.DropInvalidItems))]
    internal static class SlotLeftovers
    {
        /// <summary>True while the game drops what has no place. A favourite must not stop that, or it would be stuck.</summary>
        public static bool IsDropping { get; private set; }

        private static void Prefix(Humanoid __instance)
        {
            IsDropping = __instance == Player.m_localPlayer;
            if (IsDropping && !UiMod.IsInstalled)
            {
                MoveToNormalPlaces((Player)__instance);
            }
        }

        private static void Finalizer() => IsDropping = false;

        private static void MoveToNormalPlaces(Player player)
        {
            Inventory inventory = player.GetInventory();

            // What is worn comes first, as it is the worst to lose.
            List<ItemDrop.ItemData> outside = inventory.GetAllItems().Where(item => item.m_gridPos.y >= inventory.GetHeight()).OrderByDescending(item => item.m_equipped).ToList();
            if (outside.Count == 0)
            {
                return;
            }

            int moved = outside.Count(item => TryMove(inventory, item));
            GameAccess.NotifyChanged(inventory);
            string message = $"{moved} of {outside.Count} items without a place were moved in the inventory.";
            QualityOfLifePlugin.Log.LogInfo(message);
            if (moved < outside.Count)
            {
                player.Message(MessageHud.MessageType.Center, $"Your inventory is full. {outside.Count - moved} items without a place lie on the ground beside you.");
            }
        }

        private static bool TryMove(Inventory inventory, ItemDrop.ItemData item)
        {
            bool hasPlace = NormalPlaces.TryFindFree(inventory, out Vector2i place);
            item.m_gridPos = hasPlace ? place : item.m_gridPos;
            return hasPlace;
        }
    }
}
