using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>One sloping side of a roof, rising from one straight side of the outline.</summary>
    public sealed class RoofSide
    {
        public RoofSide(Vector2 start, Vector2 end, List<ConvexPolygon> areas)
        {
            Start = start;
            End = end;
            Areas = areas;
        }

        public Vector2 Start { get; }

        public Vector2 End { get; }

        /// <summary>The areas this side covers, seen from above. They do not overlap.</summary>
        public List<ConvexPolygon> Areas { get; }

        public Vector2 Direction => (End - Start).normalized;

        public Vector2 Inward => new Vector2(-Direction.y, Direction.x);

        public float Length => Vector2.Distance(Start, End);

        public float Area => Areas.Sum(area => area.Area);
    }

    /// <summary>
    /// Divides an outline into sloping sides. All sides have the same slope, so where two sides are equally
    /// high they meet exactly, and the lowest side at a point is the visible one.
    /// </summary>
    public static class RoofPlanner
    {
        private const float SmallestArea = 1e-4f;
        private const float LargestMissingShare = 0.005f;

        /// <summary>Returns null when the shape is too complicated.</summary>
        public static List<RoofSide> CreateSides(RoofOutline outline, IReadOnlyList<int> slopingSides)
        {
            List<RoofSide> sides;
            if (slopingSides.Count == 1)
            {
                sides = new List<RoofSide> { CreateOnlySide(outline, slopingSides[0]) };
            }
            else
            {
                sides = outline.IsConvex
                    ? slopingSides.Select(side => CreateConvexSide(outline, side, slopingSides)).ToList()
                    : CreateSidesWithValleys(outline, slopingSides);
            }

            float outlineArea = PolygonMath.SignedArea(outline.Corners);
            bool isComplete = Mathf.Abs(sides.Sum(side => side.Area) - outlineArea) <= outlineArea * LargestMissingShare;
            return isComplete ? sides.Where(side => side.Areas.Count > 0).ToList() : null;
        }

        private static RoofSide CreateSide(RoofOutline outline, int side, IEnumerable<ConvexPolygon> areas)
        {
            return new RoofSide(outline.StartOf(side), outline.EndOf(side), ConvexMerger.Merge(areas));
        }

        private static RoofSide CreateOnlySide(RoofOutline outline, int side)
        {
            float size = SizeOf(outline);
            Vector2 start = outline.StartOf(side);
            Vector2 end = outline.EndOf(side);
            Vector2 along = (end - start).normalized * size;
            Vector2 inward = outline.InwardOf(side) * size;

            // Only the low edge itself keeps the overhang of the model. All other edges are cut.
            EdgeKind[] lowEdge = new[] { EdgeKind.TileBorder, EdgeKind.Internal, EdgeKind.Internal, EdgeKind.Internal };
            ConvexPolygon[] areas = new[]
            {
                new ConvexPolygon(new[] { start, end, end + inward, start + inward }, lowEdge),
                new ConvexPolygon(new[] { start - along, start, start + inward, start - along + inward }, new EdgeKind[4]),
                new ConvexPolygon(new[] { end, end + along, end + along + inward, end + inward }, new EdgeKind[4])
            };
            return CreateSide(outline, side, ConvexPartsOf(outline).SelectMany(part => Intersections(part, areas)));
        }

        private static IEnumerable<ConvexPolygon> Intersections(ConvexPolygon part, IEnumerable<ConvexPolygon> areas)
        {
            return areas
                .Select(area => area.IntersectedWith(part))
                .Where(area => area != null && area.Area > SmallestArea);
        }

        private static RoofSide CreateConvexSide(RoofOutline outline, int side, IReadOnlyList<int> slopingSides)
        {
            List<EdgeKind> edgeKinds = Enumerable.Range(0, outline.Count)
                .Select(edge => slopingSides.Contains(edge) ? EdgeKind.TileBorder : EdgeKind.RoomBoundary)
                .ToList();
            ConvexPolygon area = new ConvexPolygon(outline.Corners, edgeKinds);
            foreach (int other in slopingSides.Where(other => other != side))
            {
                area = area == null ? null : PartWhereLower(outline, area, side, other);
            }

            return CreateSide(outline, side, area == null ? new ConvexPolygon[0] : new[] { area });
        }

        private static List<RoofSide> CreateSidesWithValleys(RoofOutline outline, IReadOnlyList<int> slopingSides)
        {
            Dictionary<int, Vector2> valleyEnds = ValleyTracer.FindValleyEnds(outline);
            List<ConvexPolygon> roomParts = ConvexPartsOf(outline);
            Dictionary<int, ConvexPolygon> areasAbove = slopingSides
                .ToDictionary(side => side, side => AreaAbove(outline, side, valleyEnds, slopingSides));
            return slopingSides
                .Select(side => CreateSide(
                    outline, side, VisibleParts(outline, side, areasAbove, roomParts)))
                .ToList();
        }

        private static IEnumerable<ConvexPolygon> VisibleParts(
            RoofOutline outline,
            int side,
            Dictionary<int, ConvexPolygon> areasAbove,
            List<ConvexPolygon> roomParts)
        {
            List<ConvexPolygon> visible = roomParts
                .SelectMany(part => Intersections(part, new[] { areasAbove[side] }))
                .ToList();
            foreach (int other in areasAbove.Keys.Where(other => other != side))
            {
                ConvexPolygon hiding = PartWhereLower(outline, WithInternalEdges(areasAbove[other]), other, side);
                if (hiding != null)
                {
                    visible = visible.SelectMany(part => part.Without(hiding, SmallestArea)).ToList();
                }
            }

            return visible;
        }

        /// <summary>The part of the area where one side is lower than the other.</summary>
        private static ConvexPolygon PartWhereLower(RoofOutline outline, ConvexPolygon area, int side, int other)
        {
            Vector2 towardsSide = outline.InwardOf(other) - outline.InwardOf(side);
            float limit = Vector2.Dot(outline.InwardOf(other), outline.StartOf(other))
                - Vector2.Dot(outline.InwardOf(side), outline.StartOf(side));
            if (towardsSide.magnitude < 1e-4f)
            {
                // Parallel slopes. When they are the same slope, the first side wins.
                bool isSameSlope = Mathf.Abs(limit) < 1e-3f;
                bool isLower = isSameSlope ? side < other : limit < 0f;
                return isLower ? area : null;
            }

            Vector2 pointOnLine = towardsSide * (limit / towardsSide.sqrMagnitude);
            Vector2 lineDirection = new Vector2(towardsSide.y, -towardsSide.x);
            return area.ClippedToLeftOf(pointOnLine, pointOnLine + lineDirection, EdgeKind.RoofSeam);
        }

        /// <summary>
        /// Everything that can belong to a side: straight inward from its wall, and from the valleys and
        /// open ends next to it.
        /// </summary>
        private static ConvexPolygon AreaAbove(
            RoofOutline outline,
            int side,
            Dictionary<int, Vector2> valleyEnds,
            IReadOnlyList<int> slopingSides)
        {
            Vector2 start = outline.StartOf(side);
            Vector2 end = outline.EndOf(side);
            Vector2 along = (end - start).normalized;
            Vector2 far = outline.InwardOf(side) * SizeOf(outline);
            int nextSide = (side + 1) % outline.Count;
            int previousSide = outline.SideBefore(side);
            List<Vector2> points = new List<Vector2>();
            List<EdgeKind> edgeKinds = new List<EdgeKind>();
            (Vector2 Point, EdgeKind Kind)? before = Extension(
                side, slopingSides.Contains(previousSide), outline.StartOf(previousSide), valleyEnds);
            (Vector2 Point, EdgeKind Kind)? after = Extension(
                nextSide, slopingSides.Contains(nextSide), outline.EndOf(nextSide), valleyEnds);
            if (before.HasValue && Vector2.Dot(start - before.Value.Point, along) > 1e-3f)
            {
                points.Add(before.Value.Point);
                edgeKinds.Add(before.Value.Kind);
            }

            points.Add(start);
            edgeKinds.Add(EdgeKind.TileBorder);
            points.Add(end);
            if (after.HasValue && Vector2.Dot(after.Value.Point - end, along) > 1e-3f)
            {
                edgeKinds.Add(after.Value.Kind);
                points.Add(after.Value.Point);
            }

            edgeKinds.AddRange(new[] { EdgeKind.Internal, EdgeKind.Internal, EdgeKind.Internal });
            Vector2 lastPoint = points[points.Count - 1];
            points.Add(lastPoint + far);
            points.Add(points[0] + far);
            return new ConvexPolygon(points, edgeKinds);
        }

        private static (Vector2 Point, EdgeKind Kind)? Extension(
            int corner,
            bool isNeighbourSloping,
            Vector2 farEndOfNeighbour,
            Dictionary<int, Vector2> valleyEnds)
        {
            if (!isNeighbourSloping)
            {
                return (farEndOfNeighbour, EdgeKind.RoomBoundary);
            }

            return valleyEnds.TryGetValue(corner, out Vector2 valleyEnd)
                ? (valleyEnd, EdgeKind.RoofSeam)
                : ((Vector2 Point, EdgeKind Kind)?)null;
        }

        private static List<ConvexPolygon> ConvexPartsOf(RoofOutline outline)
        {
            return ConvexMerger.Merge(PolygonTriangulator.Triangulate(outline.Corners, EdgeKind.RoomBoundary));
        }

        private static ConvexPolygon WithInternalEdges(ConvexPolygon polygon)
        {
            return new ConvexPolygon(polygon.Points, new EdgeKind[polygon.Points.Count]);
        }

        private static float SizeOf(RoofOutline outline)
        {
            return 2f * outline.Corners.Max(corner => Vector2.Distance(corner, outline.Corners[0]));
        }
    }
}
