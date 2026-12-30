using HarmonyLib;
using RyfylkiQualityOfLife.Combat;
using RyfylkiQualityOfLife.Farming;
using RyfylkiQualityOfLife.Slots;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>Lets a feature use the wheel without the game zooming or turning a piece at the same time.</summary>
    [HarmonyPatch(typeof(ZInput), "Internal_GetMouseScrollWheel")]
    internal static class ScrollWheel
    {
        private static float s_turned;

        private static bool IsTakenByMod => QualityOfLifePlugin.Settings.IsBlockingInput || ToolWheel.IsOpen || ArrowWheel.IsActive || PlantMenu.IsOpen;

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
            if (IsTakenByMod)
            {
                __result = 0f;
            }
        }
    }
}
