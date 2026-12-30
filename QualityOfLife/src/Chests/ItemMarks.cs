using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using RyfylkiQualityOfLife.Slots;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>
    /// Marks that the player puts on items. Favourites and the auto shield are saved with the item itself, types that are
    /// never put away are saved with the character.
    /// </summary>
    internal static class ItemMarks
    {
        private const string FavouriteData = "ryfylki.favourite";
        private const string ShieldData = "ryfylki.autoshield";
        private const string KeptTypesData = "ryfylki.keptTypes";
        private const char Separator = '\n';

        public static bool IsFavourite(ItemDrop.ItemData item) => QualityOfLifePlugin.Options.Favourites.Value && item.m_customData.ContainsKey(FavouriteData);

        public static bool IsAutoShield(ItemDrop.ItemData item) => item.m_customData.ContainsKey(ShieldData);

        public static bool IsKeptType(Player player, ItemDrop.ItemData item) => KeptTypes(player).Contains(item.m_shared.m_name);

        public static bool IsNeverPutAway(Player player, ItemDrop.ItemData item) => IsFavourite(item) || IsKeptType(player, item);

        public static void ToggleFavourite(ItemDrop.ItemData item) => Toggle(item, FavouriteData);

        /// <summary>Only one shield can be the auto shield.</summary>
        public static void ToggleAutoShield(Player player, ItemDrop.ItemData item)
        {
            bool wasMarked = IsAutoShield(item);
            foreach (ItemDrop.ItemData other in player.GetInventory().GetAllItems())
            {
                other.m_customData.Remove(ShieldData);
            }

            if (!wasMarked)
            {
                item.m_customData[ShieldData] = "1";
            }
        }

        public static void ToggleKeptType(Player player, ItemDrop.ItemData item)
        {
            List<string> types = KeptTypes(player).ToList();
            if (!types.Remove(item.m_shared.m_name))
            {
                types.Add(item.m_shared.m_name);
            }

            player.m_customData[KeptTypesData] = string.Join(Separator.ToString(), types);
        }

        private static string[] KeptTypes(Player player)
        {
            return player.m_customData.TryGetValue(KeptTypesData, out string types) ? types.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
        }

        private static void Toggle(ItemDrop.ItemData item, string mark)
        {
            if (!item.m_customData.Remove(mark))
            {
                item.m_customData[mark] = "1";
            }
        }

        /// <summary>Only while the inventory is open. The game also drops items by itself, for example when a row disappears.</summary>
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.DropItem))]
        internal static class DropPatch
        {
            private static bool Prefix(Humanoid __instance, ItemDrop.ItemData item, ref bool __result)
            {
                if (__instance != Player.m_localPlayer || !InventoryGui.IsVisible() || SlotLeftovers.IsDropping || UiMod.IsDroppingLeftovers || !IsFavourite(item))
                {
                    return true;
                }

                __instance.Message(MessageHud.MessageType.Center, $"This is a favourite. Press {QualityOfLifePlugin.Options.FavouriteKey.Value} on it first.");
                __result = false;
                return false;
            }
        }

        /// <summary>The game's own "Stack all" skips equipped items, so marked items are called equipped while it runs.</summary>
        [HarmonyPatch(typeof(Inventory), nameof(Inventory.StackAll))]
        internal static class StackAllPatch
        {
            public static bool IsRunning { get; private set; }

            private static void Prefix() => IsRunning = true;

            private static void Finalizer() => IsRunning = false;
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.IsItemEquiped))]
        internal static class SkipMarkedPatch
        {
            private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, ref bool __result)
            {
                if (StackAllPatch.IsRunning && !__result && __instance == Player.m_localPlayer)
                {
                    __result = IsNeverPutAway(Player.m_localPlayer, item) || UiMod.IsInSlot(item);
                }
            }
        }
    }
}
