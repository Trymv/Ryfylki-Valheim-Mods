using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Recipes;
using RyfylkiQualityOfLife.Stands;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>The game ignores its keys and frees the mouse while it believes that the player writes a text.</summary>
    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    internal static class WritingPatch
    {
        private static void Postfix(ref bool __result) => __result |= QualityOfLifePlugin.Settings.IsBlockingInput || ChestSearch.IsTyping || RecipeSearch.IsTyping || StandWindow.IsBlockingInput;
    }

    /// <summary>E, I and Tab would close the inventory in the middle of a word.</summary>
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
    internal static class KeepInventoryOpenPatch
    {
        private static bool Prefix() => MustClose(Player.m_localPlayer) || (!ChestSearch.IsTyping && !RecipeSearch.IsTyping);

        private static bool MustClose(Player player) => player == null || player.IsDead() || player.InCutscene() || player.IsTeleporting();
    }

    /// <summary>The key that closes the window of an armour stand must not open the inventory at the same time.</summary>
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
    internal static class KeepInventoryClosedPatch
    {
        private static bool Prefix() => !StandWindow.IsBlockingInput;
    }
}
