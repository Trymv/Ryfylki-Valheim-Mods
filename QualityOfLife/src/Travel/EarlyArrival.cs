using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// The game always waits 8 seconds in a portal, also when everything is ready before that. Only for the player who has the
    /// world on this PC: with others, the game does not know yet whether the server has sent everything.
    /// </summary>
    [HarmonyPatch(typeof(Player), "UpdateTeleport")]
    internal static class EarlyArrival
    {
        private const float LeastSeconds = 3.5f;
        private const float NormalSeconds = 8f;
        private const float SecondsBetweenChecks = 0.2f;
        private static float s_nextCheck;

        private static void Prefix(Player __instance, ref float ___m_teleportTimer, bool ___m_teleporting, bool ___m_distantTeleport, Vector3 ___m_teleportTargetPos)
        {
            bool canBeEarly = ___m_teleporting && ___m_distantTeleport && ___m_teleportTimer > LeastSeconds && ___m_teleportTimer < NormalSeconds;
            if (!canBeEarly || __instance != Player.m_localPlayer || !QualityOfLifePlugin.Options.FastPortals.Value || !ZNet.instance.IsServer() || Time.unscaledTime < s_nextCheck)
            {
                return;
            }

            s_nextCheck = Time.unscaledTime + SecondsBetweenChecks;
            if (ZoneSystem.instance.IsActiveAreaLoaded() && ZNetScene.instance.IsAreaReady(___m_teleportTargetPos))
            {
                ___m_teleportTimer = NormalSeconds;
            }
        }
    }
}
