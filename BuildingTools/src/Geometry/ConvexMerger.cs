using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Joins neighbouring polygons when the result is still convex, so fewer parts are needed.</summary>
    public static class ConvexMerger
    {
        private const float SamePointDistance = 2e-3f;
        private const float LargestInwardBend = 1e-3f;

        public static List<ConvexPolygon> Merge(IEnumerable<ConvexPolygon> polygons)
        {
            List<ConvexPolygon> remaining = new List<ConvexPolygon>(polygons);
            while (MergeOnePair(remaining))
            {
                // Every round removes one polygon, so this always ends.
            }

            return remaining;
        }

        private static bool MergeOnePair(List<ConvexPolygon> polygons)
        {
            for (int first = 0; first < polygons.Count; first++)
            {
                for (int second = first + 1; second < polygons.Count; second++)
                {
                    ConvexPolygon joined = Join(polygons[first], polygons[second]);
                    if (joined != null)
                    {
                        polygons[first] = joined;
                        polygons.RemoveAt(second);
                        return true;
                    }
                }
            }

            return false;
        }

        private static ConvexPolygon Join(ConvexPolygon first, ConvexPolygon second)
        {
            for (int i = 0; i < first.Points.Count; i++)
            {
                for (int j = 0; j < second.Points.Count; j++)
                {
                    bool isSharedEdge = Vector2.Distance(first.Points[i], second.PointAfter(j)) < SamePointDistance
                        && Vector2.Distance(first.PointAfter(i), second.Points[j]) < SamePointDistance;
                    if (isSharedEdge)
                    {
                        return JoinAt(first, i, second, j);
                    }
                }
            }

            return null;
        }

        private static ConvexPolygon JoinAt(ConvexPolygon first, int firstEdge, ConvexPolygon second, int secondEdge)
        {
            List<Vector2> points = new List<Vector2>();
            List<EdgeKind> edgeKinds = new List<EdgeKind>();
            AddAllEdgesExcept(first, firstEdge, points, edgeKinds);
            AddAllEdgesExcept(second, secondEdge, points, edgeKinds);
            RemoveStraightCorners(points, edgeKinds);
            bool isConvex = Enumerable.Range(0, points.Count).All(i => BendAt(points, i) > -LargestInwardBend);
            return isConvex ? new ConvexPolygon(points, edgeKinds) : null;
        }

        private static void AddAllEdgesExcept(ConvexPolygon source, int edge, List<Vector2> points, List<EdgeKind> edgeKinds)
        {
            for (int i = 1; i < source.Points.Count; i++)
            {
                int index = (edge + i) % source.Points.Count;
                points.Add(source.Points[index]);
                edgeKinds.Add(source.EdgeKinds[index]);
            }
        }

        private static void RemoveStraightCorners(List<Vector2> points, List<EdgeKind> edgeKinds)
        {
            for (int i = points.Count - 1; i >= 0; i--)
            {
                EdgeKind kindBefore = edgeKinds[(i + points.Count - 1) % points.Count];
                if (points.Count > 3 && kindBefore == edgeKinds[i] && Mathf.Abs(BendAt(points, i)) < LargestInwardBend)
                {
                    points.RemoveAt(i);
                    edgeKinds.RemoveAt(i);
                }
            }
        }

        private static float BendAt(List<Vector2> points, int corner)
        {
            Vector2 before = points[corner] - points[(corner + points.Count - 1) % points.Count];
            Vector2 after = points[(corner + 1) % points.Count] - points[corner];
            return PolygonMath.Cross(before.normalized, after.normalized);
        }
    }
}
