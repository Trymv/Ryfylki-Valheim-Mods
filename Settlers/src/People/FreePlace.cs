using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Finds room to stand, for settlers who get up or were put somewhere.</summary>
    internal static class FreePlace
    {
        private const float BodyRadius = 0.35f;
        private const float BodyHeight = 1.8f;
        private const float AboveFloor = 0.15f;
        private const float HighestStep = 1f;
        private const float FlattestUp = 0.75f;
        private const int Directions = 12;

        /// <summary>Somebody who can walk this far, in metres, does not stand on something with edges all around.</summary>
        private const float ExitDistance = 7f;
        private const int MostTries = 14;
        private const float ChestHeight = 1.2f;

        private static readonly float[] s_distances = { 0f, 0.9f, 1.3f, 1.8f, 2.5f, 3.5f };
        private static readonly int s_solidLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        /// <param name="center">Such as a bed.</param>
        /// <param name="avoided">Never on top of this. Can be null.</param>
        /// <returns>False when there is no such place near. Places with a way to somewhere else are better, but the map may not be ready.</returns>
        public static bool TryFind(Vector3 center, Component avoided, out Vector3 place)
        {
            float start = Random.Range(0f, 360f);
            List<Vector3> floors = s_distances
                .SelectMany(distance => Enumerable.Range(0, Directions).Select(turn => center + Quaternion.Euler(0f, start + turn * 360f / Directions, 0f) * Vector3.forward * distance))
                .Select(point => FloorAt(point, avoided))
                .Where(point => point.HasValue)
                .Select(point => point.Value)
                .OrderBy(point => Footing.IsBlocked(center + Vector3.up * ChestHeight, point + Vector3.up * ChestHeight))
                .ThenBy(IsSomebodyAt)
                .ToList();
            place = floors.Take(MostTries).Where(HasExit).Concat(floors).DefaultIfEmpty(center).First();
            return floors.Count > 0;
        }

        /// <summary>False on top of a table or bed, which the maps show as small islands.</summary>
        public static bool HasExit(Vector3 place)
        {
            const float besideMap = 0.7f;
            const int exits = 8;
            return GentlePaths.IsOnMap(place, GentlePaths.Climber, besideMap)
                && Enumerable.Range(0, exits)
                    .Select(turn => place + Quaternion.Euler(0f, turn * 360f / exits, 0f) * Vector3.forward * ExitDistance)
                    .Any(point => HasWay(place, point) || (ZoneSystem.instance.GetGroundHeight(point, out float ground) && HasWay(place, new Vector3(point.x, ground, point.z))));
        }

        public static bool IsOnFurniture(Vector3 place)
        {
            const float depth = 0.6f;
            return Physics.Raycast(place + Vector3.up * depth * 0.5f, Vector3.down, out RaycastHit hit, depth, s_solidLayers, QueryTriggerInteraction.Ignore) && IsFurniture(hit.collider);
        }

        public static bool IsFree(Vector3 place, Component avoided)
        {
            Vector3? floor = FloorAt(place, avoided);
            return floor.HasValue && Mathf.Abs(floor.Value.y - place.y) < HighestStep * 0.5f;
        }

        /// <param name="above">How far above the point the floor may be, in metres.</param>
        /// <returns>False when there is no floor, or no room above it.</returns>
        public static bool TryFindFloor(Vector3 point, float above, float below, out Vector3 floor)
        {
            Vector3? found = FloorBelow(point + Vector3.up * (above + AboveFloor), above + below + AboveFloor, null);
            floor = found ?? point;
            return found.HasValue;
        }

        public static bool HasFloorAt(Vector3 place, float tolerance) =>
            Physics.Raycast(place + Vector3.up * tolerance, Vector3.down, tolerance * 2f, s_solidLayers, QueryTriggerInteraction.Ignore);

        /// <summary>Settlers do not block each other, so several could be put in the same place.</summary>
        private static bool IsSomebodyAt(Vector3 place)
        {
            const float room = 1f;
            return SettlerBody.All.Any(body => Vector3.Distance(body.transform.position, place) < room);
        }

        private static bool HasWay(Vector3 from, Vector3 goal) => Pathfinding.instance.HavePath(from, goal, GentlePaths.Climber);

        /// <returns>Null when there is no floor, or no room above it.</returns>
        private static Vector3? FloorAt(Vector3 point, Component avoided)
        {
            Vector3? floor = FloorBelow(point + Vector3.up * HighestStep, HighestStep * 2f, avoided);
            return floor.HasValue && IsOnFurniture(floor.Value) ? null : floor;
        }

        /// <summary>What makes a home comfortable is furniture, except for carpets.</summary>
        private static bool IsFurniture(Collider part)
        {
            Piece piece = part.GetComponentInParent<Piece>();
            return piece != null
                && ((piece.m_comfort > 0 && piece.m_comfortGroup != Piece.ComfortGroup.Carpet)
                    || piece.GetComponent<Container>() != null
                    || piece.GetComponent<CommanderTable>() != null
                    || piece.GetComponent<CraftingStation>() != null
                    || piece.GetComponent<CookingStation>() != null
                    || piece.GetComponent<Fermenter>() != null
                    || piece.GetComponent<Turret>() != null);
        }

        private static Vector3? FloorBelow(Vector3 above, float depth, Component avoided)
        {
            if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, depth, s_solidLayers) || hit.normal.y < FlattestUp || (avoided != null && hit.collider.transform.IsChildOf(avoided.transform)))
            {
                return null;
            }

            Vector3 feet = hit.point + Vector3.up * (BodyRadius + AboveFloor);
            Vector3 head = hit.point + Vector3.up * (BodyHeight - BodyRadius);
            return Physics.CheckCapsule(feet, head, BodyRadius, s_solidLayers) ? (Vector3?)null : hit.point;
        }
    }
}
