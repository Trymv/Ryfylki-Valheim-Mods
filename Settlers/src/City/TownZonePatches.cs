using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>The ground of the whole town.</summary>
    [HarmonyPatch(typeof(ZoneSystem), "CreateLocalZones")]
    internal static class TownGroundPatch
    {
        /// <param name="__result">True when a new square was made. The game makes one at a time.</param>
        private static void Postfix(ZoneSystem __instance, Vector3 refPoint, ref bool __result)
        {
            if (__result)
            {
                return;
            }

            foreach (Vector2s zone in TownZones.Around(ZoneSystem.GetZone(refPoint)))
            {
                // Also the squares that are there already must be asked for, or the game removes them.
                __result = __result || GameAccess.KeepZone(__instance, zone);
            }
        }
    }

    /// <summary>Everything that stands in the town: made on this computer, and sent to other players.</summary>
    [HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.FindSectorObjects))]
    internal static class TownObjectsPatch
    {
        private static readonly HashSet<ZoneSystem.SectorIndex> s_visited = new HashSet<ZoneSystem.SectorIndex>();

        private static void Postfix(ZDOMan __instance, Vector2s sector, SimulationDistance simulationDistance, List<ZDO> sectorObjects, List<ZDO> distantSectorObjects)
        {
            if (!IsAroundPlayer(simulationDistance, distantSectorObjects))
            {
                return;
            }

            s_visited.Clear();
            foreach (Vector2s zone in TownZones.Around(sector))
            {
                if (!IsIncluded(sector, zone, simulationDistance))
                {
                    GameAccess.FindObjectsIn(__instance, zone, sectorObjects, s_visited);
                }
            }
        }

        /// <summary>The game also uses the method to count animals and to see whether one place is ready.</summary>
        private static bool IsAroundPlayer(SimulationDistance distance, List<ZDO> distantObjects)
        {
            bool isForOwners = distance.FarSimulationDistance == 0 && (distance.NearSimulationDistance > 1 || (distance.NearSimulationDistance == 1 && distance.IsClassic));
            return distantObjects != null || isForOwners;
        }

        /// <summary>The same question that the game asks. Nothing may be in the list twice, or it would be made twice.</summary>
        private static bool IsIncluded(Vector2s sector, Vector2s zone, SimulationDistance distance)
        {
            int near = distance.NearSimulationDistance;
            bool isInSquare = Mathf.Abs(zone.x - sector.x) <= near && Mathf.Abs(zone.y - sector.y) <= near;
            return isInSquare && (zone == sector || distance.IsClassic || ZoneSystem.instance.ZonesWithinRadius(sector, zone, near));
        }
    }

    /// <summary>Things outside of this area belong to nobody, so settlers there would not move.</summary>
    [HarmonyPatch(typeof(ZNetScene), "PointInsideActiveArea")]
    internal static class TownLifePatch
    {
        private static void Postfix(Vector2s zone, Vector3 point, ref bool __result) => __result = __result || TownZones.Around(zone).Contains(ZoneSystem.GetZone(point));
    }
}
