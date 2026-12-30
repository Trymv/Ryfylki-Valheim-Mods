using HarmonyLib;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>
    /// Keeps fires full. The game's own switch for endless fires would also take away the text and the key that puts them
    /// out.
    /// </summary>
    [HarmonyPatch(typeof(Fireplace), "UpdateFireplace")]
    internal static class EndlessFires
    {
        private const float AlmostFull = 0.5f;

        private static void Prefix(Fireplace __instance)
        {
            if (!QualityOfLifePlugin.Options.EndlessFires.Value || __instance.m_infiniteFuel || FireSwitch.IsSwitched(__instance) || !GameAccess.IsOwner(__instance))
            {
                return;
            }

            ZDO data = GameAccess.SavedData(__instance);
            if (data.GetFloat(ZDOVars.s_fuel) < __instance.m_maxFuel - AlmostFull)
            {
                data.Set(ZDOVars.s_fuel, __instance.m_maxFuel);
            }
        }
    }
}
