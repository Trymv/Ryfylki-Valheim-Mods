using HarmonyLib;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Thralls;

namespace RyfylkiSettlers.Common
{
    /// <summary>The game zooms with the wheel without asking whether a window is open, so the wheel is hidden from it.</summary>
    [HarmonyPatch(typeof(ZInput), "Internal_GetMouseScrollWheel")]
    internal static class ScrollWheel
    {
        private static float s_turned;

        /// <summary>1 or -1 when the wheel was turned in this frame, otherwise 0.</summary>
        public static int ReadStep()
        {
            ZInput.GetMouseScrollWheel();
            if (s_turned > 0f)
            {
                return 1;
            }

            return s_turned < 0f ? -1 : 0;
        }

        private static void Postfix(ref float __result)
        {
            s_turned = __result;
            if (CityWindow.IsOpen || HornMenu.IsOpen || Selections.UsesWheelAndMapKey || SettlersPlugin.Settings.IsBlockingInput)
            {
                __result = 0f;
            }
        }
    }
}
