using HarmonyLib;
using RyfylkiQualityOfLife.Combat;
using RyfylkiQualityOfLife.Farming;
using RyfylkiQualityOfLife.Slots;
using UnityEngine;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>
    /// The key for the menus of tools and plants. Other mods, such as Ryfylki - Building Tools, also use Alt, so they do
    /// not get to see it while one of the menus here is in use.
    /// </summary>
    [HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKey), typeof(KeyCode), typeof(bool))]
    internal static class MenuKey
    {
        private static bool s_isReading;

        public static bool IsHeld
        {
            get
            {
                s_isReading = true;
                bool isHeld = Keys.IsHeld(QualityOfLifePlugin.Options.ToolWheelKey);
                s_isReading = false;
                return isHeld;
            }
        }

        private static void Postfix(KeyCode key, ref bool __result)
        {
            if (__result && !s_isReading && key == QualityOfLifePlugin.Options.ToolWheelKey.Value && (ToolWheel.IsOpen || ArrowWheel.IsActive || PlantGrid.IsHoldingPlant))
            {
                __result = false;
            }
        }
    }
}
