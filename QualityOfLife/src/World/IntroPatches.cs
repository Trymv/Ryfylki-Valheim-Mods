using HarmonyLib;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>Straight to the menu, and straight into a new world.</summary>
    internal static class IntroPatches
    {
        private static bool IsOn => QualityOfLifePlugin.Options.SkipIntro.Value;

        [HarmonyPatch(typeof(SceneLoader), "StartLoading")]
        internal static class LogoPatch
        {
            private static void Prefix(ref bool ____showLogos) => ____showLogos &= !IsOn;
        }

        [HarmonyPatch(typeof(FejdStartup), "TryPlayIntroCinematic")]
        internal static class FilmPatch
        {
            private static void Prefix()
            {
                if (IsOn && CinematicsManager.s_instance != null)
                {
                    CinematicsManager.s_instance.m_introOnStartup = false;
                }
            }
        }

        [HarmonyPatch(typeof(Game), "Start")]
        internal static class FlightPatch
        {
            private static void Postfix(ref bool ___m_queuedIntro) => ___m_queuedIntro &= !IsOn;
        }
    }
}
