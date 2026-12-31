using HarmonyLib;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>What players built is safe from a settler who swings a sword or axe beside it, whatever the setting says.</summary>
    [HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
    internal static class NoDamageFromSettlersPatch
    {
        private static bool Prefix(WearNTear __instance, HitData hit) => !(hit.GetAttacker() is SettlerBody) || !IsOfPlayers(__instance);

        private static bool IsOfPlayers(WearNTear building)
        {
            Piece piece = building.GetComponent<Piece>();
            return Cities.At(building.transform.position) != null || (piece != null && piece.IsPlacedByPlayer());
        }
    }

    /// <summary>The research for stronger doors.</summary>
    [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.ApplyDamage))]
    internal static class ReinforcedDoorsPatch
    {
        /// <param name="hitData">Null for rain and the like, which stays as it is.</param>
        private static void Prefix(WearNTear __instance, ref float damage, HitData hitData)
        {
            if (hitData != null && __instance.GetComponent<Door>() != null)
            {
                int level = DefensiveMeasures.TownAround(__instance.transform.position)?.Record.DoorLevel ?? 0;
                damage /= DoorStrength.HealthFactor(level, IsWooden(__instance.m_materialType));
            }
        }

        private static bool IsWooden(WearNTear.MaterialType material) => material == WearNTear.MaterialType.Wood || material == WearNTear.MaterialType.HardWood || material == WearNTear.MaterialType.Timberwood;
    }

    /// <summary>The research for stronger buildings. Spikes also wear out by each monster that they hurt, and that counts too.</summary>
    [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.ApplyDamage))]
    internal static class DefensiveMeasuresPatch
    {
        /// <param name="hitData">Null for rain and the like, which stays as it is.</param>
        private static void Prefix(WearNTear __instance, ref float damage, HitData hitData)
        {
            if (hitData != null && DefensiveMeasures.IsFor(__instance))
            {
                damage /= DoorStrength.BuildingFactor(DefensiveMeasures.LevelAt(__instance.transform.position));
            }
        }
    }

    /// <summary>Monsters can damage doors in a town, and nothing else.</summary>
    [HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
    internal static class ProtectBuildingsPatch
    {
        private static bool Prefix(WearNTear __instance, HitData hit)
        {
            return !SettlersPlugin.Options.IsCityProtected.Value
                || !IsFromMonster(hit)
                || __instance.GetComponent<Door>() != null
                || Cities.At(__instance.transform.position) == null;
        }

        private static bool IsFromMonster(HitData hit)
        {
            Character attacker = hit.GetAttacker();
            return attacker != null ? !attacker.IsPlayer() : hit.m_hitType == HitData.HitType.EnemyHit || hit.m_hitType == HitData.HitType.CinderFire;
        }
    }

    /// <summary>Raiders never appear in a town, whatever the setting says.</summary>
    [HarmonyPatch(typeof(SpawnSystem), "Spawn")]
    internal static class NoSpawningPatch
    {
        private static bool Prefix(Vector3 spawnPoint, bool eventSpawner) => (!eventSpawner && !SettlersPlugin.Options.IsSpawningStopped.Value) || Cities.At(spawnPoint) == null;
    }

    /// <summary>Single monsters that belong to a place in the world.</summary>
    [HarmonyPatch(typeof(CreatureSpawner), "UpdateSpawner")]
    internal static class NoCreatureSpawnerPatch
    {
        private static bool Prefix(CreatureSpawner __instance) => !SettlersPlugin.Options.IsSpawningStopped.Value || Cities.At(__instance.transform.position) == null;
    }

    /// <summary>Nests, such as those of greydwarfs, that stand near a town.</summary>
    [HarmonyPatch(typeof(SpawnArea), "FindSpawnPoint")]
    internal static class NoNestSpawningPatch
    {
        private static void Postfix(ref Vector3 point, ref bool __result)
        {
            __result &= !SettlersPlugin.Options.IsSpawningStopped.Value || Cities.At(point) == null;
        }
    }
}
