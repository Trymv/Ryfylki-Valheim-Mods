using System;
using Ryfylki.Shared;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>What Ryfylki - UI tells about its slots. Without that mod there are no slots, and everything is as in the game.</summary>
    internal static class UiMod
    {
        public static bool IsInstalled => ModLinks.Find<Func<Inventory, int>>(ModLinks.NormalRows) != null;

        /// <summary>True while the key of the tool menu and the wheel choose arrows.</summary>
        public static bool IsChangingArrows => Ask(ModLinks.IsChangingArrows);

        /// <summary>The strength belt can be worn together with another utility item.</summary>
        public static bool HasBeltSlot => Ask(ModLinks.HasBeltSlot);

        public static bool IsDroppingLeftovers => Ask(ModLinks.IsDroppingLeftovers);

        /// <summary>The rows that the player sees in the inventory, without the hidden ones for the slots.</summary>
        public static int NormalRowsOf(Inventory inventory) => ModLinks.Find<Func<Inventory, int>>(ModLinks.NormalRows)?.Invoke(inventory) ?? inventory.GetHeight();

        public static bool IsInSlot(ItemDrop.ItemData item) => Ask(ModLinks.IsInSlot, item);

        public static bool IsBeltWithOwnSlot(ItemDrop.ItemData item) => Ask(ModLinks.IsBeltWithOwnSlot, item);

        private static bool Ask(string question) => ModLinks.Find<Func<bool>>(question)?.Invoke() ?? false;

        private static bool Ask(string question, ItemDrop.ItemData item) => ModLinks.Find<Func<ItemDrop.ItemData, bool>>(question)?.Invoke(item) ?? false;
    }
}
