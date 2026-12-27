using System;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildables.Building
{
    /// <summary>
    /// The key for the scaffolding menu. Ryfylki - Building Tools also uses Alt, so other mods do not get to see the key while a
    /// scaffolding is in hand.
    /// </summary>
    [HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKey), typeof(KeyCode), typeof(bool))]
    internal static class MenuKey
    {
        private static bool s_isReading;

        private static KeyCode Key => BuildablesPlugin.Options.MenuKey.Value;

        public static bool IsHeld
        {
            get
            {
                s_isReading = true;
                try
                {
                    return ZInput.GetKey(Key, false);
                }
                catch (Exception)
                {
                    // The input system of the game does not know every key.
                    return false;
                }
                finally
                {
                    s_isReading = false;
                }
            }
        }

        private static void Postfix(KeyCode key, ref bool __result)
        {
            if (__result && !s_isReading && !BuildingTools.IsAsked && key == Key && HeldPiece.IsScaffold(Player.m_localPlayer) && !BuildingTools.IsRotating)
            {
                __result = false;
            }
        }
    }
}
