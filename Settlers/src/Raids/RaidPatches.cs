using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    [HarmonyPatch(typeof(RandEventSystem), "UpdateRandomEvent")]
    internal static class RaidTimerPatch
    {
        private static void Prefix() => RaidPlanner.IsChosenByGame = true;

        private static void Finalizer() => RaidPlanner.IsChosenByGame = false;
    }

    /// <summary>Only players in a town attract raids.</summary>
    [HarmonyPatch(typeof(RandEventSystem), "GetValidEventPoints")]
    internal static class RaidPlacesPatch
    {
        private static void Postfix(List<Vector3> __result)
        {
            if (SettlersPlugin.Options.AreRaidsAtTowns.Value)
            {
                __result.RemoveAll(place => !RaidPlanner.MayRaid(place));
            }
        }
    }

    /// <summary>The raid that the game chose starts later. See <see cref="RaidPlanner"/>.</summary>
    [HarmonyPatch(typeof(RandEventSystem), "SetRandomEvent")]
    internal static class RaidStartPatch
    {
        private static bool Prefix(RandomEvent ev, Vector3 pos)
        {
            bool isPlanned = ev != null && RaidPlanner.IsChosenByGame && SettlersPlugin.Options.AreRaidsAtTowns.Value && RaidPlanner.TryPlan(ev, pos);
            return !isPlanned;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
    internal static class PlayerDeathPatch
    {
        private static void Prefix(Player __instance)
        {
            if (__instance == Player.m_localPlayer)
            {
                RaidNews.SendDeath();
            }
        }
    }

    [HarmonyPatch(typeof(RandEventSystem), nameof(RandEventSystem.GetCurrentSpawners))]
    internal static class RaidSizePatch
    {
        private static void Postfix(ref List<SpawnSystem.SpawnData> __result) => __result = RaidSpawning.Enlarge(__result);
    }

    [HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
    internal static class RaidSpawnListPatch
    {
        private static void Prefix(bool eventSpawners) => RaidSpawning.IsRaidList = eventSpawners;

        private static void Finalizer() => RaidSpawning.IsRaidList = false;
    }

    [HarmonyPatch(typeof(SpawnSystem), "FindBaseSpawnPoint")]
    internal static class RaidSpawnPointPatch
    {
        private static bool Prefix(SpawnSystem __instance, SpawnSystem.SpawnData spawn, List<Player> allPlayers, ref Vector3 spawnCenter, ref Player targetPlayer, ref bool __result)
        {
            if (!RaidSpawning.IsRaidList || !RaidSpawning.TryFindPlace(__instance, spawn, out Vector3 place))
            {
                return true;
            }

            spawnCenter = place;
            targetPlayer = allPlayers.FirstOrDefault();
            __result = true;
            return false;
        }
    }
}
