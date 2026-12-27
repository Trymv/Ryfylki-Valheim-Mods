using HarmonyLib;

namespace RyfylkiBuildables.Common
{
    /// <summary>The game frees the mouse and ignores its own keys while it thinks that a text is written.</summary>
    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    internal static class SettingsWindowPatch
    {
        private static void Postfix(ref bool __result) => __result |= BuildablesPlugin.Settings.IsBlockingInput;
    }
}
