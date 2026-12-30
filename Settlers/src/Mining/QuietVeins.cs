using HarmonyLib;

namespace RyfylkiSettlers.Mining
{
    /// <summary>The wishbone no longer reacts to a vein that was dug free, and finds the next one instead.</summary>
    [HarmonyPatch(typeof(Beacon), nameof(Beacon.FindClosestBeaconInRange))]
    internal static class QuietVeinsPatch
    {
        private static void Postfix(UnityEngine.Vector3 point, ref Beacon __result)
        {
            if (__result != null && Vein.IsDugFree(__result))
            {
                // Without a range it is never found again, so this asks at most once for each vein.
                __result.m_range = 0f;
                __result = Beacon.FindClosestBeaconInRange(point);
            }
        }
    }
}
