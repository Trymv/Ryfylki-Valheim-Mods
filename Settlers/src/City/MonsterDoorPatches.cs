using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.AI;

namespace RyfylkiSettlers.City
{
    /// <summary>
    /// Leaves the doors of cities out when the game works out where creatures can walk. Settlers open them, and monsters come to
    /// the door and attack it instead of standing helpless outside the wall. Torches are left out too, because one beside a door
    /// often closes the way through it.
    /// </summary>
    [HarmonyPatch(typeof(NavMeshBuilder), nameof(NavMeshBuilder.CollectSources), typeof(Bounds), typeof(int), typeof(NavMeshCollectGeometry), typeof(int), typeof(List<NavMeshBuildMarkup>), typeof(List<NavMeshBuildSource>))]
    internal static class WalkThroughDoorsPatch
    {
        private static void Prefix(Bounds __0, List<NavMeshBuildMarkup> __4)
        {
            foreach (Component part in Cities.All.SelectMany(table => table.Objects.Doors.Concat<Component>(table.Objects.Torches)).Where(part => IsInside(__0, part.transform.position)))
            {
                __4.Add(new NavMeshBuildMarkup { root = part.transform, ignoreFromBuild = true });
            }
        }

        /// <summary>With some room, because half of a door at the edge can be inside.</summary>
        private static bool IsInside(Bounds bounds, Vector3 point)
        {
            const float room = 3f;
            return Mathf.Abs(point.x - bounds.center.x) < bounds.extents.x + room && Mathf.Abs(point.z - bounds.center.z) < bounds.extents.z + room;
        }
    }

    /// <summary>Sends monsters to the doors of a town when a door is in their way, and never to other parts of it.</summary>
    [HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
    internal static class MonstersAttackDoorsPatch
    {
        /// <summary>A door this close, on the way to somebody the monster cannot see, is in its way.</summary>
        private const float BlockingDistance = 4f;

        /// <summary>How far a monster looks for a door when it wanted to attack another part of the town.</summary>
        private const float SearchDistance = 30f;

        private static void Postfix(MonsterAI __instance, bool canSeeTarget)
        {
            if (!SettlersPlugin.Options.DoMonstersAttackDoors.Value || __instance.GetComponent<Character>().IsTamed())
            {
                return;
            }

            StaticTarget target = GameAccess.TargetObject(__instance);
            Character creature = GameAccess.TargetCreature(__instance);
            if (target != null && target.GetComponent<Door>() == null && Cities.At(target.transform.position) != null)
            {
                Aim(__instance, FindDoor(__instance.transform.position, SearchDistance));
            }
            else if (creature != null && !canSeeTarget && __instance.IsAlerted())
            {
                Door door = FindDoor(__instance.transform.position, BlockingDistance);
                if (door != null && IsBetween(__instance.transform.position, door.transform.position, creature.transform.position))
                {
                    GameAccess.TargetCreature(__instance) = null;
                    Aim(__instance, door);
                }
            }
        }

        private static void Aim(MonsterAI monster, Door door)
        {
            GameAccess.TargetObject(monster) = door == null ? null : door.GetComponent<StaticTarget>();
        }

        private static Door FindDoor(Vector3 place, float distance)
        {
            return Cities.All
                .Where(table => table.Record.Area.Contains(place, distance))
                .SelectMany(table => table.Objects.Doors)
                .Where(door => !DoorKeeper.IsOpen(door) && Vector3.Distance(door.transform.position, place) < distance)
                .OrderBy(door => Vector3.Distance(door.transform.position, place))
                .FirstOrDefault();
        }

        private static bool IsBetween(Vector3 monster, Vector3 door, Vector3 target) => Vector3.Dot(door - monster, target - monster) > 0f;
    }
}
