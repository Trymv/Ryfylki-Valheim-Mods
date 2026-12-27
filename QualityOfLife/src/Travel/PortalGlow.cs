using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>With the portal map every portal leads somewhere, so all of them light up and not only pairs with the same name.</summary>
    [HarmonyPatch(typeof(TeleportWorld), "UpdatePortal")]
    internal static class PortalGlow
    {
        private const float SecondsBetweenCounts = 1f;
        private static float s_nextCount;
        private static bool s_hasOthers;

        private static void Postfix(TeleportWorld __instance, ref bool ___m_hadTarget)
        {
            if (!QualityOfLifePlugin.Options.PortalMap.Value || Game.m_noMap || __instance.m_proximityRoot == null || GameAccess.SavedData(__instance) == null || !HasOthers())
            {
                return;
            }

            ___m_hadTarget = true;
            Player player = Player.GetClosestPlayer(__instance.m_proximityRoot.position, __instance.m_activationRange);
            if (player != null && player.IsTeleportable(__instance.m_allowAllItems))
            {
                __instance.m_target_found.SetActive(true);
            }
        }

        private static bool HasOthers()
        {
            if (Time.time >= s_nextCount || Time.time < s_nextCount - SecondsBetweenCounts)
            {
                s_nextCount = Time.time + SecondsBetweenCounts;
                s_hasOthers = ZDOMan.instance.GetPortalList().Count > 1;
            }

            return s_hasOthers;
        }
    }
}
