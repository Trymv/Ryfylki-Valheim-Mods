using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Joins walls that stand in one straight line, for rows that do not form a closed loop.</summary>
    public static class WallRuns
    {
        private const float LargestBendDegrees = 3f;

        public static List<WallSegment> Join(IEnumerable<WallSegment> walls, float joinDistance)
        {
            List<WallSegment> remaining = new List<WallSegment>(walls);
            List<WallSegment> runs = new List<WallSegment>();
            while (remaining.Count > 0)
            {
                WallSegment run = remaining[0];
                remaining.RemoveAt(0);
                int next = FindContinuation(run, remaining, joinDistance);
                while (next >= 0)
                {
                    run = Joined(run, remaining[next]);
                    remaining.RemoveAt(next);
                    next = FindContinuation(run, remaining, joinDistance);
                }

                runs.Add(run);
            }

            return runs;
        }

        /// <summary>
        /// Gives the runs the direction they would have around a room, so the outside of an L shape is the same side of
        /// both walls. A single straight run has no outside and stays as it is.
        /// </summary>
        public static List<WallSegment> FacingOut(List<WallSegment> runs)
        {
            const float SmallestDistance = 0.05f;
            Vector2 sum = runs.Aggregate(Vector2.zero, (total, run) => total + run.Start + run.End);
            Vector2 middle = sum / (runs.Count * 2f);
            return runs.ConvertAll(run => PolygonMath.Cross((run.End - run.Start).normalized, middle - run.Start) < -SmallestDistance
                ? new WallSegment(run.End, run.Start, run.HalfThickness)
                : run);
        }

        /// <summary>All walls that are connected to the first one, also around corners.</summary>
        public static List<int> FindConnected(IReadOnlyList<WallSegment> walls, int first, float joinDistance)
        {
            List<int> found = new List<int> { first };
            for (int i = 0; i < found.Count; i++)
            {
                WallSegment current = walls[found[i]];
                found.AddRange(Enumerable.Range(0, walls.Count)
                    .Where(other => !found.Contains(other) && AreTouching(current, walls[other], joinDistance))
                    .ToList());
            }

            return found;
        }

        private static bool AreTouching(WallSegment first, WallSegment second, float joinDistance)
        {
            // Thick walls rest against the side of each other, half a thickness from the centre line.
            float reach = joinDistance + Mathf.Max(first.HalfThickness, second.HalfThickness);
            return new[] { second.Start, second.End }.Any(end => PolygonMath.DistanceToSegment(first.Start, first.End, end) < reach)
                || new[] { first.Start, first.End }.Any(end => PolygonMath.DistanceToSegment(second.Start, second.End, end) < reach);
        }

        private static int FindContinuation(WallSegment run, List<WallSegment> walls, float joinDistance)
        {
            return walls.FindIndex(wall => IsParallel(run, wall)
                && new[] { wall.Start, wall.End }.Any(end =>
                    Vector2.Distance(end, run.Start) < joinDistance || Vector2.Distance(end, run.End) < joinDistance));
        }

        private static bool IsParallel(WallSegment first, WallSegment second)
        {
            float angle = Vector2.Angle(first.End - first.Start, second.End - second.Start);
            return angle < LargestBendDegrees || angle > 180f - LargestBendDegrees;
        }

        private static WallSegment Joined(WallSegment run, WallSegment wall)
        {
            Vector2 direction = (run.End - run.Start).normalized;
            List<Vector2> ends = new[] { run.Start, run.End, wall.Start, wall.End }
                .OrderBy(point => Vector2.Dot(point - run.Start, direction))
                .ToList();
            return new WallSegment(ends[0], ends[3], run.HalfThickness);
        }
    }
}
