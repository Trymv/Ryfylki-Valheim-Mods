using HarmonyLib;
using RyfylkiUI.Sheet;

namespace RyfylkiUI.Common
{
    /// <summary>The game ignores its keys and frees the mouse while it believes that the player writes a text.</summary>
    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    internal static class WritingPatch
    {
        private static void Postfix(ref bool __result) => __result |= UiPlugin.Settings.IsBlockingInput || SearchField.IsTyping;
    }

    /// <summary>E, I and Tab would close the inventory in the middle of a word.</summary>
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
    internal static class KeepInventoryOpenPatch
    {
        private static bool Prefix() => MustClose(Player.m_localPlayer) || !SearchField.IsTyping;

        private static bool MustClose(Player player) => player == null || player.IsDead() || player.InCutscene() || player.IsTeleporting();
    }
}
