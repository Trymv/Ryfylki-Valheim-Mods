using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    public static class PolygonMath
    {
        public static float Cross(Vector2 first, Vector2 second) => (first.x * second.y) - (first.y * second.x);

        /// <summary>Positive for counter-clockwise polygons, negative for clockwise ones.</summary>
        public static float SignedArea(IReadOnlyList<Vector2> points)
        {
            float doubleArea = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                doubleArea += Cross(points[i] - points[0], points[(i + 1) % points.Count] - points[0]);
            }

            return doubleArea * 0.5f;
        }

        public static Vector2 Centroid(IReadOnlyList<Vector2> points)
        {
            Vector2 origin = points[0];
            Vector2 weightedSum = Vector2.zero;
            float doubleArea = 0f;
            for (int i = 1; i < points.Count - 1; i++)
            {
                Vector2 first = points[i] - origin;
                Vector2 second = points[i + 1] - origin;
                float triangleDoubleArea = Cross(first, second);
                weightedSum += (first + second) * (triangleDoubleArea / 3f);
                doubleArea += triangleDoubleArea;
            }

            return Mathf.Abs(doubleArea) < 1e-9f ? origin : origin + (weightedSum / doubleArea);
        }

        public static bool Contains(IReadOnlyList<Vector2> points, Vector2 candidate)
        {
            bool isInside = false;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 start = points[i];
                Vector2 end = points[(i + 1) % points.Count];
                bool crossesCandidateHeight = start.y > candidate.y != end.y > candidate.y;
                if (crossesCandidateHeight
                    && candidate.x < ((end.x - start.x) * (candidate.y - start.y) / (end.y - start.y)) + start.x)
                {
                    isInside = !isInside;
                }
            }

            return isInside;
        }

        /// <summary>The counter-clockwise outline around all points.</summary>
        public static List<Vector2> ConvexHull(IEnumerable<Vector2> points)
        {
            List<Vector2> sorted = points.OrderBy(point => point.x).ThenBy(point => point.y).ToList();
            List<Vector2> lowerHalf = HalfHull(sorted);
            sorted.Reverse();
            List<Vector2> upperHalf = HalfHull(sorted);
            return lowerHalf.Take(lowerHalf.Count - 1).Concat(upperHalf.Take(upperHalf.Count - 1)).ToList();
        }

        private static List<Vector2> HalfHull(List<Vector2> sortedPoints)
        {
            List<Vector2> hull = new List<Vector2>();
            foreach (Vector2 point in sortedPoints)
            {
                while (hull.Count >= 2
                    && Cross(hull[hull.Count - 1] - hull[hull.Count - 2], point - hull[hull.Count - 1]) <= 1e-7f)
                {
                    hull.RemoveAt(hull.Count - 1);
                }

                hull.Add(point);
            }

            return hull;
        }

        /// <summary>How far along the segment (0 to 1) the closest point to the candidate is.</summary>
        public static float ClosestShareOnSegment(Vector2 start, Vector2 end, Vector2 candidate)
        {
            Vector2 direction = end - start;
            float squaredLength = direction.sqrMagnitude;
            return squaredLength < 1e-9f ? 0f : Mathf.Clamp01(Vector2.Dot(candidate - start, direction) / squaredLength);
        }

        public static float DistanceToSegment(Vector2 start, Vector2 end, Vector2 candidate)
        {
            float share = ClosestShareOnSegment(start, end, candidate);
            return Vector2.Distance(Vector2.Lerp(start, end, share), candidate);
        }
    }
}
