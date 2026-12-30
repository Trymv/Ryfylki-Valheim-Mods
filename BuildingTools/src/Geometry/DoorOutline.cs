using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// How high a door reaches along its width, seen from the front. Openings in the door count as closed, and so does
    /// everything below it.
    /// </summary>
    public sealed class DoorOutline
    {
        private const float SampleDistance = 0.02f;
        private const float LargestError = 0.008f;

        // Without this, a thin wedge along the highest part of an arch would join the corners on both sides.
        private const float LevelTopTolerance = 0.03f;

        private readonly List<Vector2> _top;

        /// <param name="top">From left to right.</param>
        private DoorOutline(List<Vector2> top, float bottom)
        {
            _top = top;
            Bottom = bottom;
            Highest = top.Max(point => point.y);
        }

        public float Left => _top[0].x;

        public float Right => _top[_top.Count - 1].x;

        public float Bottom { get; }

        public float Highest { get; }

        /// <summary>Where the top bends, from left to right.</summary>
        public IReadOnlyList<Vector2> Top => _top;

        public static DoorOutline Rectangle(Rect area)
        {
            return new DoorOutline(new List<Vector2> { new Vector2(area.xMin, area.yMax), area.max }, area.yMin);
        }

        /// <param name="corners">Three for each triangle of the model.</param>
        public static DoorOutline Trace(IReadOnlyList<Vector2> corners)
        {
            const float InsideEdge = 0.001f;
            float left = corners.Min(corner => corner.x) + InsideEdge;
            float right = corners.Max(corner => corner.x) - InsideEdge;
            int stepCount = Mathf.Max(1, Mathf.CeilToInt((right - left) / SampleDistance));
            float step = (right - left) / stepCount;
            float[] heights = Enumerable.Repeat(float.NegativeInfinity, stepCount + 1).ToArray();
            for (int i = 0; i + 2 < corners.Count; i += 3)
            {
                for (int side = 0; side < 3; side++)
                {
                    RaiseTo(heights, corners[i + side], corners[i + ((side + 1) % 3)], left, step);
                }
            }

            float highest = heights.Max();
            List<Vector2> top = Enumerable.Range(0, heights.Length)
                .Where(i => !float.IsNegativeInfinity(heights[i]))
                .Select(i => new Vector2(left + (i * step), heights[i] > highest - LevelTopTolerance ? highest : heights[i]))
                .ToList();
            return new DoorOutline(Simplified(top), corners.Min(corner => corner.y));
        }

        /// <summary>The same outline somewhere else, for a door that is seen from its other side when it is mirrored.</summary>
        public DoorOutline Placed(Vector2 position, bool isMirrored)
        {
            List<Vector2> top = _top.ConvertAll(point => position + new Vector2(isMirrored ? -point.x : point.x, point.y));
            if (isMirrored)
            {
                top.Reverse();
            }

            return new DoorOutline(top, Bottom + position.y);
        }

        /// <summary>Where the door begins and ends at a height. It can be narrower higher up.</summary>
        public (float Left, float Right)? WidthAt(float height)
        {
            List<float> crossings = Enumerable.Range(1, _top.Count - 1)
                .Where(i => (_top[i - 1].y >= height) != (_top[i].y >= height))
                .Select(i => Mathf.Lerp(_top[i - 1].x, _top[i].x, (height - _top[i - 1].y) / (_top[i].y - _top[i - 1].y)))
                .ToList();
            if (height > Highest || height < Bottom)
            {
                return null;
            }

            float left = _top[0].y >= height ? Left : crossings.Min();
            float right = _top[_top.Count - 1].y >= height ? Right : crossings.Max();
            return (left, right);
        }

        /// <summary>Everything the door covers.</summary>
        public List<ConvexPolygon> Areas()
        {
            return Enumerable.Range(1, _top.Count - 1)
                .Select(i => new[] { new Vector2(_top[i - 1].x, Bottom), new Vector2(_top[i].x, Bottom), _top[i], _top[i - 1] })
                .Where(points => points[1].x - points[0].x > 1e-4f && Mathf.Min(points[2].y, points[3].y) - Bottom > 1e-3f)
                .Select(points => new ConvexPolygon(points, points.Select(_ => EdgeKind.RoomBoundary).ToArray()))
                .ToList();
        }

        /// <summary>The highest point of a triangle is always on one of its sides, so only the sides are followed.</summary>
        private static void RaiseTo(float[] heights, Vector2 start, Vector2 end, float left, float step)
        {
            Vector2 from = start.x <= end.x ? start : end;
            Vector2 to = start.x <= end.x ? end : start;
            int first = Mathf.Max(0, Mathf.CeilToInt((from.x - left) / step));
            int last = Mathf.Min(heights.Length - 1, Mathf.FloorToInt((to.x - left) / step));
            for (int i = first; i <= last; i++)
            {
                float share = to.x > from.x ? ((left + (i * step)) - from.x) / (to.x - from.x) : 0f;
                float height = to.x > from.x ? Mathf.Lerp(from.y, to.y, share) : Mathf.Max(from.y, to.y);
                heights[i] = Mathf.Max(heights[i], height);
            }
        }

        /// <summary>Keeps only the points that are needed to follow the line (Douglas-Peucker).</summary>
        private static List<Vector2> Simplified(List<Vector2> line)
        {
            if (line.Count < 3)
            {
                return line;
            }

            int farthest = Enumerable.Range(1, line.Count - 2)
                .OrderByDescending(i => PolygonMath.DistanceToSegment(line[0], line[line.Count - 1], line[i]))
                .First();
            if (PolygonMath.DistanceToSegment(line[0], line[line.Count - 1], line[farthest]) < LargestError)
            {
                return new List<Vector2> { line[0], line[line.Count - 1] };
            }

            return Simplified(line.GetRange(0, farthest + 1))
                .Concat(Simplified(line.GetRange(farthest, line.Count - farthest)).Skip(1))
                .ToList();
        }
    }
}
