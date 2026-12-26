using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Turns the footprints of old floor pieces into one area for new pieces: without overlaps, and with a
    /// visible side only where the whole floor ends.
    /// </summary>
    public static class FootprintJoiner
    {
        private const float SmallestArea = 0.0005f;
        private const float LargestGap = 0.03f;

        // Two distances, because a neighbour can be thinner than the largest gap.
        private static readonly float[] DistancesOutside = { 0.002f, LargestGap };

        private const float OnLineTolerance = 0.01f;

        public static List<ConvexPolygon> Join(IEnumerable<ConvexPolygon> footprints)
        {
            List<ConvexPolygon> separate = new List<ConvexPolygon>();
            foreach (ConvexPolygon footprint in footprints)
            {
                separate.AddRange(separate.Aggregate(
                    new List<ConvexPolygon> { footprint },
                    (parts, earlier) => parts.SelectMany(part => part.Without(earlier, SmallestArea)).ToList()));
            }

            return separate.ConvertAll(polygon => WithEdgeKinds(polygon, separate));
        }

        private static ConvexPolygon WithEdgeKinds(ConvexPolygon polygon, List<ConvexPolygon> all)
        {
            List<ConvexPolygon> neighbours = all.FindAll(other => other != polygon && other.IsNear(polygon, LargestGap * 2f));
            List<Vector2> points = new List<Vector2>();
            List<EdgeKind> edgeKinds = new List<EdgeKind>();
            for (int i = 0; i < polygon.Points.Count; i++)
            {
                AddEdge(polygon.Points[i], polygon.PointAfter(i), neighbours, points, edgeKinds);
            }

            return new ConvexPolygon(points, edgeKinds);
        }

        /// <summary>Splits the edge where a neighbour begins or ends, because only one part may be an outer side.</summary>
        private static void AddEdge(
            Vector2 start, Vector2 end, List<ConvexPolygon> neighbours, List<Vector2> points, List<EdgeKind> edgeKinds)
        {
            Vector2 direction = (end - start).normalized;
            float length = Vector2.Distance(start, end);
            List<float> stops = neighbours
                .SelectMany(neighbour => neighbour.Points)
                .Where(point => Mathf.Abs(PolygonMath.Cross(direction, point - start)) < LargestGap)
                .Select(point => Vector2.Dot(point - start, direction))
                .Where(distance => distance > OnLineTolerance && distance < length - OnLineTolerance)
                .Append(length)
                .OrderBy(distance => distance)
                .ToList();
            Vector2 outward = new Vector2(direction.y, -direction.x);
            EdgeKind? previousKind = null;
            float from = 0f;
            foreach (float to in stops)
            {
                Vector2 middle = start + (direction * ((from + to) * 0.5f));
                bool hasNeighbour = DistancesOutside.Any(distance => neighbours.Exists(neighbour =>
                    PolygonMath.Contains(neighbour.Points, middle + (outward * distance))));
                EdgeKind kind = hasNeighbour
                    ? EdgeKind.Internal
                    : EdgeKind.RoomBoundary;
                if (kind != previousKind)
                {
                    points.Add(start + (direction * from));
                    edgeKinds.Add(kind);
                }

                previousKind = kind;
                from = to;
            }
        }
    }
}
