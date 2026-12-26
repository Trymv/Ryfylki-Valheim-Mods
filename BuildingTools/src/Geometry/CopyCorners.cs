using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Finds the corners of a copied building that it can be held by.</summary>
    public static class CopyCorners
    {
        // Walls and floors of one house do not end at exactly the same place.
        private const float SmallestBend = 0.25f;
        private const float SamePlace = 0.3f;

        /// <summary>Seen from above these are the outer corners. Each is at the height closest to the ground, which is zero.</summary>
        public static List<Vector3> Find(IReadOnlyList<Vector3> snapPoints)
        {
            if (snapPoints.Count == 0)
            {
                return new List<Vector3>();
            }

            return WithoutSmallBends(PolygonMath.ConvexHull(snapPoints.Select(SeenFromAbove)))
                .ConvertAll(corner => snapPoints
                    .Where(point => Vector2.Distance(SeenFromAbove(point), corner) < SamePlace)
                    .OrderBy(point => Mathf.Round(Mathf.Abs(point.y) / SamePlace))
                    .ThenBy(point => Vector2.Distance(SeenFromAbove(point), corner))
                    .First());
        }

        private static List<Vector2> WithoutSmallBends(List<Vector2> corners)
        {
            List<Vector2> left = new List<Vector2>(corners);
            int straightest = StraightestCorner(left);
            while (left.Count > 3 && BendAt(left, straightest) < SmallestBend)
            {
                left.RemoveAt(straightest);
                straightest = StraightestCorner(left);
            }

            return left;
        }

        private static int StraightestCorner(List<Vector2> corners)
        {
            return Enumerable.Range(0, corners.Count).OrderBy(i => BendAt(corners, i)).FirstOrDefault();
        }

        private static float BendAt(List<Vector2> corners, int corner)
        {
            Vector2 before = corners[(corner + corners.Count - 1) % corners.Count];
            Vector2 after = corners[(corner + 1) % corners.Count];
            return PolygonMath.DistanceToSegment(before, after, corners[corner]);
        }

        private static Vector2 SeenFromAbove(Vector3 point) => new Vector2(point.x, point.z);
    }
}
