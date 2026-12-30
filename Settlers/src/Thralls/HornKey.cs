using HarmonyLib;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>
    /// The key for the orders. Other mods use Alt too, such as the tool menu of Ryfylki - Quality of Life+, so they do not get to
    /// see it while the horn is in the hand.
    /// </summary>
    [HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKey), typeof(KeyCode), typeof(bool))]
    internal static class HornKey
    {
        private static bool s_isReading;

        public static string Name
        {
            get
            {
                KeyCode key = SettlersPlugin.Options.HornKey.Value;
                return key == KeyCode.LeftAlt || key == KeyCode.RightAlt ? "Alt" : key.ToString();
            }
        }

        public static bool IsHeld
        {
            get
            {
                KeyCode key = SettlersPlugin.Options.HornKey.Value;
                s_isReading = true;
                bool isHeld = key != KeyCode.None && ZInput.GetKey(key, false);
                s_isReading = false;
                return isHeld;
            }
        }

        private static void Postfix(KeyCode key, ref bool __result)
        {
            if (__result && !s_isReading && key == SettlersPlugin.Options.HornKey.Value && ThrallHorn.IsHeldBy(Player.m_localPlayer))
            {
                __result = false;
            }
        }
    }
}
