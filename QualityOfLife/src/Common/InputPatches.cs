using HarmonyLib;
using RyfylkiQualityOfLife.Chests;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>The game ignores its keys and frees the mouse while it believes that the player writes a text.</summary>
    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    internal static class WritingPatch
    {
        private static void Postfix(ref bool __result) => __result |= QualityOfLifePlugin.Settings.IsBlockingInput || ChestSearch.IsTyping;
    }

    /// <summary>E, I and Tab would close the inventory in the middle of a word.</summary>
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
    internal static class KeepInventoryOpenPatch
    {
        private static bool Prefix() => !ChestSearch.IsTyping;
    }
}
