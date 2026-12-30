using HarmonyLib;
using RyfylkiSettlers.Common;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The game frees the mouse and ignores its own keys while it thinks that a text is written.</summary>
    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    internal static class WindowFreesMousePatch
    {
        private static void Postfix(ref bool __result) => __result |= CityWindow.IsBlockingInput || SettlersPlugin.Settings.IsBlockingInput;
    }

    /// <summary>A click that chooses something must not swing a weapon too.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
    internal static class NoAttackWhileSelectingPatch
    {
        private static void Prefix(Player __instance, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block, ref bool blockHold)
        {
            if (Selections.IsBlockingAttacks && __instance == Player.m_localPlayer)
            {
                attack = false;
                attackHold = false;
                secondaryAttack = false;
                secondaryAttackHold = false;
                block = false;
                blockHold = false;
            }
        }
    }

    /// <summary>Escape first ends what this mod shows in the world.</summary>
    [HarmonyPatch(typeof(Menu), nameof(Menu.Show))]
    internal static class NoMenuWhileCancellingPatch
    {
        private static bool Prefix() => !Selections.IsActive && !Reveals.IsActive && !EscapeKey.IsUsed;
    }

    /// <summary>M moves the area that is being changed.</summary>
    [HarmonyPatch(typeof(Minimap), nameof(Minimap.SetMapMode))]
    internal static class NoMapWhileSelectingPatch
    {
        private static bool Prefix(Minimap.MapMode mode) => mode != Minimap.MapMode.Large || !Selections.UsesWheelAndMapKey;
    }
}
