using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// A stretch of roof above a wall. Distances are measured along the wall, heights from the top of the wall.
    /// </summary>
    public readonly struct RoofStretch
    {
        public RoofStretch(int line, Vector2 start, Vector2 end)
        {
            Line = line;
            Start = start.x <= end.x ? start : end;
            End = start.x <= end.x ? end : start;
        }

        /// <summary>A thick wall is measured along several lines: both of its sides and the middle.</summary>
        public int Line { get; }

        public Vector2 Start { get; }

        public Vector2 End { get; }

        public float HeightAt(float distance)
        {
            return Mathf.LerpUnclamped(Start.y, End.y, (distance - Start.x) / (End.x - Start.x));
        }
    }

    /// <summary>Finds the open space between the level top of a wall and the roof above it.</summary>
    public static class GableProfile
    {
        private const float ShortestStretch = 0.002f;
        private const float SmallestArea = 0.0005f;

        /// <summary>The space as polygons that do not overlap, with the height as y.</summary>
        public static List<ConvexPolygon> FindOpenAreas(IReadOnlyCollection<RoofStretch> roof, float from, float to)
        {
            List<ConvexPolygon> areas = new List<ConvexPolygon>();
            foreach ((float start, float end) in StretchesBetween(roof, from, to))
            {
                List<RoofStretch> lowest = LowestPerLine(roof, (start + end) * 0.5f);
                if (lowest.Count > 0)
                {
                    Vector2 left = new Vector2(start, lowest.Min(stretch => stretch.HeightAt(start)));
                    Vector2 right = new Vector2(end, lowest.Min(stretch => stretch.HeightAt(end)));
                    areas.Add(AreaBelow(left, right, start <= from + ShortestStretch, end >= to - ShortestStretch));
                }
            }

            return areas.FindAll(area => area != null && area.Area > SmallestArea);
        }

        /// <summary>How much of the wall has a roof above it, from 0 to 1.</summary>
        public static float CoveredShare(IReadOnlyCollection<RoofStretch> roof, float from, float to)
        {
            return StretchesBetween(roof, from, to)
                .Where(stretch => LowestPerLine(roof, (stretch.From + stretch.To) * 0.5f).Count > 0)
                .Sum(stretch => stretch.To - stretch.From) / (to - from);
        }

        private static IEnumerable<(float From, float To)> StretchesBetween(IReadOnlyCollection<RoofStretch> roof, float from, float to)
        {
            List<float> stops = roof
                .SelectMany(stretch => new[] { stretch.Start.x, stretch.End.x })
                .Where(stop => stop > from && stop < to)
                .Append(from)
                .Append(to)
                .OrderBy(stop => stop)
                .ToList();
            return Enumerable.Range(1, stops.Count - 1)
                .Select(i => (stops[i - 1], stops[i]))
                .Where(stretch => stretch.Item2 - stretch.Item1 > ShortestStretch);
        }

        private static List<RoofStretch> LowestPerLine(IEnumerable<RoofStretch> roof, float distance)
        {
            return roof
                .Where(stretch => stretch.Start.x < distance && stretch.End.x > distance)
                .GroupBy(stretch => stretch.Line)
                .Select(line => line.OrderBy(stretch => stretch.HeightAt(distance)).First())
                .ToList();
        }

        private static ConvexPolygon AreaBelow(Vector2 left, Vector2 right, bool isFirst, bool isLast)
        {
            Vector2[] corners = new[] { new Vector2(left.x, 0f), new Vector2(right.x, 0f), right, left };
            if (left.y <= 0f && right.y <= 0f)
            {
                return null;
            }

            // Where the roof dips below the wall, the space begins at the crossing.
            float crossing = Mathf.Lerp(left.x, right.x, left.y / (left.y - right.y));
            if (left.y < 0f)
            {
                corners = new[] { new Vector2(crossing, 0f), new Vector2(right.x, 0f), right, new Vector2(crossing, 0f) };
            }
            else if (right.y < 0f)
            {
                corners = new[] { new Vector2(left.x, 0f), new Vector2(crossing, 0f), new Vector2(crossing, 0f), left };
            }

            EdgeKind[] edgeKinds = new[]
            {
                EdgeKind.TileBorder,
                isLast ? EdgeKind.RoomBoundary : EdgeKind.Internal,
                EdgeKind.RoomBoundary,
                isFirst ? EdgeKind.RoomBoundary : EdgeKind.Internal
            };
            List<int> used = Enumerable.Range(0, corners.Length)
                .Where(i => Vector2.Distance(corners[i], corners[(i + 1) % corners.Length]) > ShortestStretch)
                .ToList();
            return used.Count < 3 ? null : new ConvexPolygon(used.ConvertAll(i => corners[i]), used.ConvertAll(i => edgeKinds[i]));
        }
    }
}
