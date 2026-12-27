using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Raises the points of the ground as far as possible without passing the limits between them. The points are one
    /// metre apart, so a point outside a wall also lifts the ground on the other side of it. Where a floor hides the
    /// ground on that side, it is lowered instead, and the slope goes below the floor.
    /// </summary>
    public sealed class GroundFill
    {
        private const int LargestSettlingCount = 1500;
        private const int LargestLoweringCount = 60;
        private const float Tolerance = 0.002f;
        private const float SettledTolerance = 0.01f;
        private const float DeepestBelowFloor = 3f;

        // How much more a point under a floor moves than one that can be seen.
        private const float EaseOfDigging = 25f;

        private readonly Dictionary<(int X, int Y), GroundPoint> _points;
        private readonly List<GroundPoint> _raised = new List<GroundPoint>();
        private readonly List<GroundPoint> _dug = new List<GroundPoint>();
        private readonly List<Limit> _limits = new List<Limit>();

        /// <summary>Spots that can be seen, where the ground must not become lower than it was.</summary>
        private readonly List<Limit> _visibleSpots = new List<Limit>();

        private GroundFill(IReadOnlyDictionary<(int X, int Y), float> before)
        {
            _points = before.ToDictionary(entry => entry.Key, entry => new GroundPoint(entry.Value));
        }

        /// <param name="before">The height of every point around, by its place in whole metres.</param>
        /// <param name="wanted">The height to fill up to, for the points that may be raised.</param>
        /// <param name="area">From FillBoundary.</param>
        /// <param name="firstSpot">The place of the first spot of the area, counted in spots.</param>
        /// <param name="kept">Points that must not be lowered.</param>
        /// <returns>The new heights of the points that change. Those under a floor can become lower.</returns>
        public static Dictionary<(int X, int Y), float> Plan(
            IReadOnlyDictionary<(int X, int Y), float> before, IReadOnlyDictionary<(int X, int Y), float> wanted, FillArea area, (int X, int Y) firstSpot,
            ICollection<(int X, int Y)> kept)
        {
            GroundFill fill = new GroundFill(before);
            fill.SetRanges(wanted, area, firstSpot, kept);
            fill.FindLimits(area, firstSpot);
            if (!fill.SettleTogether())
            {
                fill.StartAgainWithoutDigging();
                fill.LowerUntilAllowed();
                fill.UndoWhatIsStillTooHigh();
            }

            fill.RaiseWhereThereIsRoom();
            return fill._points.Where(entry => Math.Abs(entry.Value.Height - entry.Value.Before) > Tolerance)
                .ToDictionary(entry => entry.Key, entry => entry.Value.Height);
        }

        /// <summary>The height of the ground at a spot. The game splits every square metre into the same two triangles.</summary>
        public static float HeightAt(IReadOnlyDictionary<(int X, int Y), float> heights, int spotX, int spotY, int spotsPerMetre)
        {
            return CornersOf(spotX, spotY, spotsPerMetre).Sum(corner => heights[corner.Point] * corner.Weight);
        }

        public static List<(int X, int Y)> PointsAround(int spotX, int spotY, int spotsPerMetre)
        {
            return CornersOf(spotX, spotY, spotsPerMetre).ConvertAll(corner => corner.Point);
        }

        private static List<((int X, int Y) Point, float Weight)> CornersOf(int spotX, int spotY, int spotsPerMetre)
        {
            int x = (int)Math.Floor(spotX / (double)spotsPerMetre);
            int y = (int)Math.Floor(spotY / (double)spotsPerMetre);
            float right = (spotX - (x * spotsPerMetre)) / (float)spotsPerMetre;
            float up = (spotY - (y * spotsPerMetre)) / (float)spotsPerMetre;
            List<((int X, int Y) Point, float Weight)> corners = right + up <= 1f
                ? new List<((int X, int Y) Point, float Weight)> { ((x, y), 1f - right - up), ((x + 1, y), right), ((x, y + 1), up) }
                : new List<((int X, int Y) Point, float Weight)> { ((x + 1, y + 1), right + up - 1f), ((x, y + 1), 1f - right), ((x + 1, y), 1f - up) };
            corners.RemoveAll(corner => corner.Weight <= 0f);
            return corners;
        }

        /// <summary>
        /// Points under floors are never raised. Nobody would see it, and it would make it harder to come close to the wall.
        /// </summary>
        private void SetRanges(IReadOnlyDictionary<(int X, int Y), float> wanted, FillArea area, (int X, int Y) firstSpot, ICollection<(int X, int Y)> kept)
        {
            foreach (KeyValuePair<(int X, int Y), GroundPoint> entry in _points)
            {
                GroundPoint point = entry.Value;
                FillSpot spot = area.SpotAt((entry.Key.X * area.SpotsPerMetre) - firstSpot.X, (entry.Key.Y * area.SpotsPerMetre) - firstSpot.Y);
                float deepest = spot.Ceiling - DeepestBelowFloor;
                if (spot.IsUnderFloor && spot.CanDigBelow && deepest < point.Before && !kept.Contains(entry.Key))
                {
                    point.SetRange(deepest, point.Before, EaseOfDigging);
                    _dug.Add(point);
                }
                else if (!spot.IsUnderFloor && wanted.TryGetValue(entry.Key, out float height) && height > point.Before)
                {
                    point.SetRange(point.Before, height, 1f);
                    point.Height = height;
                    _raised.Add(point);
                }
            }
        }

        private void FindLimits(FillArea area, (int X, int Y) firstSpot)
        {
            for (int x = 0; x < area.Limits.GetLength(0); x++)
            {
                for (int y = 0; y < area.Limits.GetLength(1); y++)
                {
                    List<((int X, int Y) Point, float Weight)> corners = CornersOf(firstSpot.X + x, firstSpot.Y + y, area.SpotsPerMetre);
                    if (corners.TrueForAll(corner => _points.ContainsKey(corner.Point)))
                    {
                        AddLimits(corners.Select(corner => new Corner(_points[corner.Point], corner.Weight)).ToArray(), area.Limits[x, y], area.IsVisible(x, y));
                    }
                }
            }
        }

        private void AddLimits(Corner[] corners, float height, bool isVisible)
        {
            float now = corners.Sum(corner => corner.Point.Before * corner.Weight);
            // Most limits can never be passed, and looking at them again and again is what takes time.
            if (Array.Exists(corners, corner => corner.Point.CanMove) && corners.Sum(corner => corner.Point.Highest * corner.Weight) > Math.Max(now, height))
            {
                _limits.Add(new Limit(corners, Math.Max(now, height)));
            }

            if (isVisible && Array.Exists(corners, corner => corner.Point.Lowest < corner.Point.Before))
            {
                _visibleSpots.Add(new Limit(corners, now));
            }
        }

        /// <summary>
        /// Moves the points a little at a time until no limit is passed and no hole can be seen. The ground under
        /// floors moves the most, so that the ground outside can stay high.
        /// </summary>
        /// <returns>False when there is nothing to dig, or when it did not work out.</returns>
        private bool SettleTogether()
        {
            float largestProblem = float.PositiveInfinity;
            for (int round = 0; round < LargestSettlingCount && _dug.Count > 0 && largestProblem > SettledTolerance; round++)
            {
                largestProblem = 0f;
                foreach (Limit limit in _limits)
                {
                    largestProblem = Math.Max(largestProblem, limit.Correct(Math.Max(0f, limit.Excess)));
                }

                foreach (Limit spot in _visibleSpots)
                {
                    largestProblem = Math.Max(largestProblem, spot.Correct(Math.Min(0f, spot.Excess)));
                }
            }

            return largestProblem <= SettledTolerance;
        }

        private void StartAgainWithoutDigging()
        {
            _raised.ForEach(point => point.Height = point.Highest);
            _dug.ForEach(point => point.SetRange(point.Before, point.Before, 1f));
            _dug.ForEach(point => point.Height = point.Before);
        }

        private void LowerUntilAllowed()
        {
            bool hasExcess = true;
            for (int round = 0; round < LargestLoweringCount && hasExcess; round++)
            {
                hasExcess = false;
                foreach (Limit limit in _limits)
                {
                    hasExcess |= limit.Correct(Math.Max(0f, limit.Excess)) > Tolerance;
                }
            }
        }

        /// <summary>The rounds may end too early. Nothing can come through a wall where the ground is as before.</summary>
        private void UndoWhatIsStillTooHigh()
        {
            foreach (Limit limit in _limits.Where(limit => limit.Excess > Tolerance))
            {
                Array.ForEach(limit.Corners, corner => corner.Point.Height = corner.Point.Before);
            }
        }

        /// <summary>Those that can be seen come first. After that, no more is dug than necessary.</summary>
        private void RaiseWhereThereIsRoom()
        {
            ILookup<GroundPoint, Limit> limitsByPoint = _limits
                .SelectMany(limit => limit.Corners, (limit, corner) => (corner.Point, limit))
                .ToLookup(pair => pair.Point, pair => pair.limit);
            foreach (GroundPoint point in _raised.Concat(_dug))
            {
                float room = point.Highest - point.Height;
                foreach (Limit limit in limitsByPoint[point])
                {
                    room = Math.Min(room, -limit.Excess / Array.Find(limit.Corners, corner => corner.Point == point).Weight);
                }

                point.Height += Math.Max(0f, room);
            }
        }

        /// <summary>One of the points, one metre apart, that the ground is made of.</summary>
        private sealed class GroundPoint
        {
            public GroundPoint(float before)
            {
                Before = before;
                Height = before;
                SetRange(before, before, 1f);
            }

            public float Before { get; }

            public float Height { get; set; }

            public float Lowest { get; private set; }

            public float Highest { get; private set; }

            public float Ease { get; private set; }

            public bool CanMove => Lowest < Highest;

            public void SetRange(float lowest, float highest, float ease)
            {
                Lowest = lowest;
                Highest = highest;
                Ease = ease;
            }

            public bool HasRoom(bool isGoingDown) => isGoingDown ? Height > Lowest : Height < Highest;
        }

        private readonly struct Corner
        {
            public Corner(GroundPoint point, float weight)
            {
                Point = point;
                Weight = weight;
            }

            public GroundPoint Point { get; }

            public float Weight { get; }
        }

        /// <summary>A height for the ground at one spot, between up to three points.</summary>
        private sealed class Limit
        {
            private readonly float _height;

            public Limit(Corner[] corners, float height)
            {
                Corners = corners;
                _height = height;
            }

            public Corner[] Corners { get; }

            // This and Correct run millions of times, so they use no lists.
            public float Excess
            {
                get
                {
                    float height = 0f;
                    foreach (Corner corner in Corners)
                    {
                        height += corner.Point.Height * corner.Weight;
                    }

                    return height - _height;
                }
            }

            /// <summary>Moves the points closest to the spot the most, so that those further away can stay.</summary>
            /// <returns>How large the problem was.</returns>
            public float Correct(float excess)
            {
                float total = excess == 0f ? 0f : TotalEase(excess > 0f);
                if (total > 0f)
                {
                    MovePoints(excess, total);
                }

                return Math.Abs(excess);
            }

            private float TotalEase(bool isGoingDown)
            {
                float total = 0f;
                foreach (Corner corner in Corners)
                {
                    total += corner.Point.HasRoom(isGoingDown) ? corner.Weight * corner.Weight * corner.Point.Ease : 0f;
                }

                return total;
            }

            private void MovePoints(float excess, float totalEase)
            {
                foreach (Corner corner in Corners)
                {
                    GroundPoint point = corner.Point;
                    float moved = point.Height - (excess * corner.Weight * point.Ease / totalEase);
                    point.Height = Math.Min(point.Highest, Math.Max(point.Lowest, moved));
                }
            }
        }
    }
}
