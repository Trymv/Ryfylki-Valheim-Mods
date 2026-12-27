using HarmonyLib;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// Fixes a mistake in the game: when the map closes while the mouse button is down, the map never hears that the button
    /// was released. The next time it opens it still follows the mouse, until the next click.
    /// </summary>
    internal static class MapDrag
    {
        private const int LeftButton = 0;

        /// <summary>The release also counts as a click, and the map may hear about it one frame late.</summary>
        private const int FramesToWait = 3;

        private static int s_framesReleased;

        private static bool IsOn => QualityOfLifePlugin.Options.MapDragFix.Value;

        [HarmonyPatch(typeof(Minimap), nameof(Minimap.SetMapMode))]
        internal static class OpenPatch
        {
            private static void Prefix(Minimap __instance, Minimap.MapMode mode, ref bool ___m_dragView, ref float ___m_leftDownTime)
            {
                if (IsOn && mode != __instance.m_mode)
                {
                    ___m_dragView = false;
                    ___m_leftDownTime = 0f;
                }
            }
        }

        [HarmonyPatch(typeof(Minimap), "UpdateMap")]
        internal static class ReleasePatch
        {
            private static void Prefix(ref bool ___m_dragView, ref float ___m_leftDownTime)
            {
                s_framesReleased = ZInput.GetMouseButton(LeftButton) ? 0 : s_framesReleased + 1;
                if (IsOn && s_framesReleased >= FramesToWait && !ZInput.IsTouchActive())
                {
                    ___m_dragView = false;
                    ___m_leftDownTime = 0f;
                }
            }
        }
    }
}
