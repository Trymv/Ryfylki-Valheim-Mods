using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Finds the open space between a door and the walls beside and above it. Everything is seen from the front, with x
    /// along the wall and y upwards.
    /// </summary>
    public sealed class DoorGaps
    {
        private const float LargestGap = 1.05f;
        private const float LargestOverlap = 0.3f;
        private const float NoGap = 0.04f;
        private const float NarrowestStrip = 0.05f;
        private const float SmallestArea = 0.0005f;
        private const float SmallestThickness = 0.004f;
        private const float SmallestGapArea = 0.01f;
        private const float SmallestGapThickness = 0.035f;
        private const float ShortestSharedSide = 0.01f;

        private readonly DoorOutline _door;
        private readonly IReadOnlyList<ConvexPolygon> _walls;
        private readonly List<Rect> _boxes;

        private DoorGaps(DoorOutline door, IReadOnlyList<ConvexPolygon> walls)
        {
            _door = door;
            _walls = walls;
            _boxes = walls.Select(BoxAround).ToList();
        }

        /// <param name="walls">The walls in line with the door, and other doors. They may overlap each other.</param>
        public static List<ConvexPolygon> Find(DoorOutline door, IReadOnlyList<ConvexPolygon> walls)
        {
            return new DoorGaps(door, walls).Find();
        }

        /// <summary>Parts that only meet in a corner are not connected.</summary>
        public static List<List<ConvexPolygon>> ConnectedParts(IEnumerable<ConvexPolygon> parts)
        {
            List<List<ConvexPolygon>> groups = new List<List<ConvexPolygon>>();
            foreach (ConvexPolygon part in parts)
            {
                List<List<ConvexPolygon>> touching = groups.FindAll(group =>
                    group.Exists(other => FloorPlanner.SharedSideLength(part, other) > ShortestSharedSide));
                groups.RemoveAll(touching.Contains);
                groups.Add(touching.SelectMany(group => group).Append(part).ToList());
            }

            return groups;
        }

        private List<ConvexPolygon> Find()
        {
            float top = Mathf.Max(_door.Highest, ColumnsBetween(_door.Left, _door.Right).Max(column => UndersideAbove(Middle(column)) ?? _door.Highest));
            IEnumerable<ConvexPolygon> open = SpaceBesideAndAbove(top);
            foreach (ConvexPolygon blocked in BlockedAbove(top).Concat(CracksBeside()).Concat(_walls).Concat(_door.Areas()))
            {
                open = open.SelectMany(area => area.Without(blocked, SmallestArea)).ToList();
            }

            List<ConvexPolygon> usable = open.Where(area => area.Area > SmallestArea && area.Thickness() > SmallestThickness)
                .Select(area => new ConvexPolygon(area.Points, area.Points.Select(_ => EdgeKind.RoomBoundary).ToArray()))
                .ToList();
            return ConnectedParts(ConvexMerger.Merge(usable)).Where(IsWorthFilling).SelectMany(WithSeams).ToList();
        }

        /// <summary>One rectangle for every height where the walls beside the door end somewhere else.</summary>
        private List<ConvexPolygon> SpaceBesideAndAbove(float top)
        {
            return Bands(_boxes.SelectMany(box => new[] { box.yMin, box.yMax }).Append(_door.Highest), _door.Bottom, top)
                .Select(band => ConvexPolygon.Rectangle(
                    new Vector2(WallEndLeft(Middle(band)) ?? _door.Left, band.From),
                    new Vector2(WallEndRight(Middle(band)) ?? _door.Right, band.To),
                    EdgeKind.RoomBoundary))
                .ToList();
        }

        /// <summary>
        /// The space ends at the wall above. Without one it ends level with the top of the door, but only when the wall
        /// beside it is that high. The pointed top of a gate in a low fence stays free.
        /// </summary>
        private IEnumerable<ConvexPolygon> BlockedAbove(float top)
        {
            const float BelowTop = 0.05f;
            float height = _door.Highest - BelowTop;
            float end = WallEndLeft(height).HasValue || WallEndRight(height).HasValue ? _door.Highest : _door.Bottom;
            return ColumnsBetween(_door.Left - LargestGap, _door.Right + LargestGap)
                .Select(column => (Column: column, End: UndersideAbove(Middle(column)) ?? end))
                .Where(space => space.End < top - SmallestThickness)
                .Select(space => ConvexPolygon.Rectangle(
                    new Vector2(space.Column.From, space.End), new Vector2(space.Column.To, top + 1f), EdgeKind.RoomBoundary));
        }

        /// <summary>A strip of a few centimetres along the side of the door is not worth a piece, also when it leads up to a larger gap.</summary>
        private List<ConvexPolygon> CracksBeside()
        {
            const float Step = 0.05f;
            const float Margin = 0.002f;
            int count = Mathf.CeilToInt((_door.Highest - _door.Bottom) / Step);
            List<ConvexPolygon> cracks = new List<ConvexPolygon>();
            for (int i = 0; i < count; i++)
            {
                float from = _door.Bottom + (i * Step);
                float height = from + (Step * 0.5f);
                (float Left, float Right)? width = _door.WidthAt(height);
                float left = WallEndLeft(height) ?? _door.Left;
                float right = WallEndRight(height) ?? _door.Right;
                if (width.HasValue && width.Value.Left - left < NarrowestStrip)
                {
                    cracks.Add(ConvexPolygon.Rectangle(new Vector2(left - Margin, from), new Vector2(Mathf.Max(left, width.Value.Left) + Margin, from + Step), EdgeKind.RoomBoundary));
                }

                if (width.HasValue && right - width.Value.Right < NarrowestStrip)
                {
                    cracks.Add(ConvexPolygon.Rectangle(new Vector2(Mathf.Min(right, width.Value.Right) - Margin, from), new Vector2(right + Margin, from + Step), EdgeKind.RoomBoundary));
                }
            }

            return cracks;
        }

        private List<(float From, float To)> ColumnsBetween(float left, float right)
        {
            return Bands(_boxes.SelectMany(box => new[] { box.xMin, box.xMax }).Append(_door.Left).Append(_door.Right), left, right);
        }

        private static List<(float From, float To)> Bands(IEnumerable<float> stops, float from, float to)
        {
            List<float> used = stops.Where(stop => stop > from && stop < to).Append(from).Append(to).OrderBy(stop => stop).ToList();
            return Enumerable.Range(1, used.Count - 1)
                .Select(i => (From: used[i - 1], To: used[i]))
                .Where(band => band.To - band.From > SmallestThickness)
                .ToList();
        }

        private static float Middle((float From, float To) band) => (band.From + band.To) * 0.5f;

        private float? WallEndLeft(float height)
        {
            float? end = _boxes.Where(box => box.yMin < height && box.yMax > height)
                .Where(box => box.xMax > _door.Left - LargestGap && box.xMax < _door.Left + LargestOverlap)
                .Max(box => (float?)box.xMax);
            return end > _door.Left - NoGap ? _door.Left : end;
        }

        private float? WallEndRight(float height)
        {
            float? end = _boxes.Where(box => box.yMin < height && box.yMax > height)
                .Where(box => box.xMin < _door.Right + LargestGap && box.xMin > _door.Right - LargestOverlap)
                .Min(box => (float?)box.xMin);
            return end < _door.Right + NoGap ? _door.Right : end;
        }

        private float? UndersideAbove(float position)
        {
            float? underside = _boxes.Where(box => box.xMin < position && box.xMax > position)
                .Where(box => box.yMin > _door.Highest - LargestOverlap && box.yMin < _door.Highest + LargestGap)
                .Min(box => (float?)box.yMin);
            return Mathf.Abs((underside ?? float.MaxValue) - _door.Highest) < NoGap ? _door.Highest : underside;
        }

        private static Rect BoxAround(ConvexPolygon polygon)
        {
            return Rect.MinMaxRect(
                polygon.Points.Min(point => point.x),
                polygon.Points.Min(point => point.y),
                polygon.Points.Max(point => point.x),
                polygon.Points.Max(point => point.y));
        }

        /// <summary>Every part costs a whole wall piece, so a crack that is hardly visible is left alone.</summary>
        private static bool IsWorthFilling(List<ConvexPolygon> gap)
        {
            float area = gap.Sum(part => part.Area);
            float allSides = gap.Sum(part => Enumerable.Range(0, part.Points.Count).Sum(i => Vector2.Distance(part.Points[i], part.PointAfter(i))));
            float sharedSides = gap.Sum(part => gap.Where(other => other != part).Sum(other => FloorPlanner.SharedSideLength(part, other)));
            return area > SmallestGapArea && 2f * area / Mathf.Max(0.01f, allSides - sharedSides) > SmallestGapThickness;
        }

        /// <summary>Only the outside of a gap needs a new side on the model.</summary>
        private static IEnumerable<ConvexPolygon> WithSeams(List<ConvexPolygon> gap)
        {
            return gap.Select(part => new ConvexPolygon(part.Points, part.Points
                .Select((start, i) => IsSeam(part, i, gap) ? EdgeKind.Internal : EdgeKind.RoomBoundary)
                .ToArray()));
        }

        private static bool IsSeam(ConvexPolygon part, int edge, List<ConvexPolygon> gap)
        {
            const float Tolerance = 0.003f;
            Vector2 start = part.Points[edge];
            Vector2 end = part.PointAfter(edge);
            ConvexPolygon side = new ConvexPolygon(new[] { start, end }, new[] { EdgeKind.Internal, EdgeKind.Internal });

            // A line of two points has its side twice.
            float shared = gap.Where(other => other != part).Sum(other => FloorPlanner.SharedSideLength(side, other)) * 0.5f;
            return shared > Vector2.Distance(start, end) - Tolerance;
        }
    }
}
