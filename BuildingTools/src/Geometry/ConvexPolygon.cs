using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    public enum EdgeKind : byte
    {
        /// <summary>A seam between two parts of the same floor. Never visible.</summary>
        Internal,

        /// <summary>The normal side of a floor tile, where the original model already has its own side.</summary>
        TileBorder,

        /// <summary>A line where the model is cut and needs a new side, such as along a wall.</summary>
        RoomBoundary,

        /// <summary>The line where two roof sides meet. The model is cut, but needs no new side.</summary>
        RoofSeam
    }

    /// <summary>A counter-clockwise convex polygon. Edge i goes from point i to point i + 1.</summary>
    public sealed class ConvexPolygon
    {
        private const float InsideTolerance = 1e-4f;
        private const float ShortestEdge = 1e-3f;

        private readonly Vector2 _min;
        private readonly Vector2 _max;

        public ConvexPolygon(IReadOnlyList<Vector2> points, IReadOnlyList<EdgeKind> edgeKinds)
        {
            Points = points;
            EdgeKinds = edgeKinds;
            Area = PolygonMath.SignedArea(points);
            _min = points[0];
            _max = points[0];
            foreach (Vector2 point in points)
            {
                _min = Vector2.Min(_min, point);
                _max = Vector2.Max(_max, point);
            }
        }

        public IReadOnlyList<Vector2> Points { get; }

        public IReadOnlyList<EdgeKind> EdgeKinds { get; }

        public float Area { get; }

        public static ConvexPolygon Rectangle(Vector2 min, Vector2 max, EdgeKind edgeKind)
        {
            Vector2[] points = new[] { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) };
            return new ConvexPolygon(points, new[] { edgeKind, edgeKind, edgeKind, edgeKind });
        }

        public Vector2 PointAfter(int index) => Points[(index + 1) % Points.Count];

        public Vector2 Centroid() => PolygonMath.Centroid(Points);

        /// <summary>Area divided by circumference: small for thin splinters, whatever their length.</summary>
        public float Thickness()
        {
            float circumference = 0f;
            for (int i = 0; i < Points.Count; i++)
            {
                circumference += Vector2.Distance(Points[i], PointAfter(i));
            }

            return circumference > 0f ? 2f * Area / circumference : 0f;
        }

        /// <summary>A mirrored polygon runs clockwise, so its points and edges are taken in the opposite order.</summary>
        /// <param name="mirror">Where each point goes.</param>
        public ConvexPolygon Mirrored(System.Func<Vector2, Vector2> mirror)
        {
            int count = Points.Count;
            return new ConvexPolygon(
                Enumerable.Range(0, count).Select(i => mirror(Points[count - 1 - i])).ToList(),
                Enumerable.Range(0, count).Select(i => EdgeKinds[((2 * count) - 2 - i) % count]).ToList());
        }

        public ConvexPolygon Moved(Vector2 offset)
        {
            Vector2[] movedPoints = new Vector2[Points.Count];
            for (int i = 0; i < movedPoints.Length; i++)
            {
                movedPoints[i] = Points[i] + offset;
            }

            return new ConvexPolygon(movedPoints, EdgeKinds);
        }

        /// <summary>Keeps what lies to the left of the line, or returns null when nothing is left.</summary>
        public ConvexPolygon ClippedToLeftOf(Vector2 lineStart, Vector2 lineEnd, EdgeKind newEdgeKind)
        {
            Vector2 direction = (lineEnd - lineStart).normalized;
            List<Vector2> points = new List<Vector2>(Points.Count + 1);
            List<EdgeKind> edgeKinds = new List<EdgeKind>(Points.Count + 1);
            for (int i = 0; i < Points.Count; i++)
            {
                Vector2 current = Points[i];
                Vector2 next = PointAfter(i);
                float currentDistance = PolygonMath.Cross(direction, current - lineStart);
                float nextDistance = PolygonMath.Cross(direction, next - lineStart);
                bool isCurrentInside = currentDistance >= -InsideTolerance;
                bool isNextInside = nextDistance >= -InsideTolerance;
                if (isCurrentInside)
                {
                    points.Add(current);
                    edgeKinds.Add(EdgeKinds[i]);
                }

                if (isCurrentInside != isNextInside)
                {
                    float share = Mathf.Clamp01(currentDistance / (currentDistance - nextDistance));
                    points.Add(Vector2.Lerp(current, next, share));
                    edgeKinds.Add(isCurrentInside ? newEdgeKind : EdgeKinds[i]);
                }
            }

            RemoveShortEdges(points, edgeKinds);
            return points.Count < 3 ? null : new ConvexPolygon(points, edgeKinds);
        }

        /// <summary>A quick check of the boxes around both polygons.</summary>
        public bool IsNear(ConvexPolygon other, float distance)
        {
            return _min.x <= other._max.x + distance
                && _min.y <= other._max.y + distance
                && other._min.x <= _max.x + distance
                && other._min.y <= _max.y + distance;
        }

        public ConvexPolygon IntersectedWith(ConvexPolygon other)
        {
            ConvexPolygon remaining = IsNear(other, ShortestEdge) ? this : null;
            for (int i = 0; i < other.Points.Count && remaining != null; i++)
            {
                remaining = remaining.ClippedToLeftOf(other.Points[i], other.PointAfter(i), other.EdgeKinds[i]);
            }

            return remaining;
        }

        /// <summary>The parts of this polygon that the other polygon does not cover.</summary>
        public IEnumerable<ConvexPolygon> Without(ConvexPolygon other, float smallestArea)
        {
            ConvexPolygon overlap = IntersectedWith(other);
            if (overlap == null || overlap.Area < smallestArea)
            {
                return new[] { this };
            }

            List<ConvexPolygon> outsideParts = new List<ConvexPolygon>();
            ConvexPolygon remaining = this;
            for (int i = 0; i < other.Points.Count && remaining != null; i++)
            {
                Vector2 edgeStart = other.Points[i];
                Vector2 edgeEnd = other.PointAfter(i);
                ConvexPolygon outsidePart = remaining.ClippedToLeftOf(edgeEnd, edgeStart, other.EdgeKinds[i]);
                if (outsidePart != null && outsidePart.Area > smallestArea)
                {
                    outsideParts.Add(outsidePart);
                }

                remaining = remaining.ClippedToLeftOf(edgeStart, edgeEnd, EdgeKind.Internal);
            }

            return outsideParts;
        }

        private static void RemoveShortEdges(List<Vector2> points, List<EdgeKind> edgeKinds)
        {
            for (int i = points.Count - 1; i >= 0 && points.Count > 0; i--)
            {
                Vector2 next = points[(i + 1) % points.Count];
                if (Vector2.Distance(points[i], next) < ShortestEdge)
                {
                    points.RemoveAt(i);
                    edgeKinds.RemoveAt(i);
                }
            }
        }
    }
}
