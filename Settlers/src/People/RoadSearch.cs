using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Finds the nearest road or floor, so guards who walk around stay on them.</summary>
    internal static class RoadSearch
    {
        private const float FarthestRoad = 14f;
        private const float StepBetweenRings = 2f;
        private const int DirectionsAround = 12;

        private static readonly int s_pieces = LayerMask.GetMask("piece");

        /// <returns>The place itself when there is no road or floor near it.</returns>
        public static Vector3 NearestTo(Vector3 place) => PlacesAround(place).Where(IsRoadOrFloor).DefaultIfEmpty(place).First();

        /// <summary>Under the open sky. The floor of a house is no way for a patrol.</summary>
        public static bool IsOpenFloor(Collider part)
        {
            const float roofHeight = 12f;
            Piece piece = part.GetComponentInParent<Piece>();
            if (piece == null || (piece.m_usage & Piece.UsageTagFlags.Floor) == 0)
            {
                return false;
            }

            Vector3 top = new Vector3(part.bounds.center.x, part.bounds.max.y + 0.2f, part.bounds.center.z);
            return !Physics.Raycast(top, Vector3.up, roofHeight, s_pieces, QueryTriggerInteraction.Ignore);
        }

        /// <summary>From the inside to the outside, on the ground.</summary>
        private static IEnumerable<Vector3> PlacesAround(Vector3 place)
        {
            yield return place;
            for (float distance = StepBetweenRings; distance <= FarthestRoad; distance += StepBetweenRings)
            {
                for (int i = 0; i < DirectionsAround; i++)
                {
                    Vector3 point = place + Quaternion.Euler(0f, i * 360f / DirectionsAround, 0f) * Vector3.forward * distance;
                    yield return ZoneSystem.instance.GetGroundHeight(point, out float height) ? new Vector3(point.x, height, point.z) : point;
                }
            }
        }

        private static bool IsRoadOrFloor(Vector3 place)
        {
            const float above = 1f;
            const float below = 1.5f;
            GroundKind ground = RoadPaths.KindOf(place);
            return ground == GroundKind.Paved
                || ground == GroundKind.Path
                || (Physics.Raycast(place + Vector3.up * above, Vector3.down, out RaycastHit hit, below, s_pieces, QueryTriggerInteraction.Ignore) && IsOpenFloor(hit.collider));
        }
    }
}
