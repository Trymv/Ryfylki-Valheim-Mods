using System.Linq;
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

        private static readonly float[] s_distances = { 0.9f, 1.3f, 1.8f, 2.5f, 3.5f };
        private static readonly int s_solidLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        /// <param name="center">Such as a bed.</param>
        /// <param name="avoided">Never on top of this. Can be null.</param>
        /// <param name="goal">Somewhere the settler must be able to walk to from there.</param>
        /// <returns>False when there is no such place near.</returns>
        public static bool TryFind(Vector3 center, Component avoided, Vector3 goal, out Vector3 place)
        {
            float start = Random.Range(0f, 360f);
            Vector3? found = s_distances
                .SelectMany(distance => Enumerable.Range(0, Directions).Select(turn => center + Quaternion.Euler(0f, start + turn * 360f / Directions, 0f) * Vector3.forward * distance))
                .Select(point => FloorAt(point, avoided))
                .FirstOrDefault(point => point.HasValue && HasWay(point.Value, goal));
            place = found ?? center;
            return found.HasValue;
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

        private static bool HasWay(Vector3 from, Vector3 goal) => Pathfinding.instance.HavePath(from, goal, GentlePaths.Climber);

        /// <returns>Null when there is no floor, or no room above it.</returns>
        private static Vector3? FloorAt(Vector3 point, Component avoided) => FloorBelow(point + Vector3.up * HighestStep, HighestStep * 2f, avoided);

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
