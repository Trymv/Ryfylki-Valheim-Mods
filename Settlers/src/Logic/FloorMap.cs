using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>All places that somebody can walk to on one floor, found in small steps from where they stand.</summary>
    public sealed class FloorMap
    {
        public const float StepLength = 0.5f;

        private static readonly Vector2Int[] s_sides = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1) };

        private readonly List<Vector3> _places = new List<Vector3>();

        /// <summary>For each place the one before it, on the way from the start.</summary>
        private readonly List<int> _previous = new List<int>();

        /// <param name="tryStep">Gets a place and the point beside it. Returns the floor there, or null when there is none or something is in the way.</param>
        public FloorMap(Vector3 start, float radius, Func<Vector3, Vector3, Vector3?> tryStep)
        {
            HashSet<Vector2Int> known = new HashSet<Vector2Int> { Vector2Int.zero };
            List<Vector2Int> cells = new List<Vector2Int> { Vector2Int.zero };
            _places.Add(start);
            _previous.Add(-1);
            for (int i = 0; i < _places.Count; i++)
            {
                foreach (Vector2Int cell in s_sides.Select(side => cells[i] + side).Where(cell => !known.Contains(cell) && cell.magnitude * StepLength <= radius).ToList())
                {
                    Vector3 point = new Vector3(start.x + cell.x * StepLength, _places[i].y, start.z + cell.y * StepLength);
                    Vector3? floor = tryStep(_places[i], point);
                    if (floor.HasValue)
                    {
                        known.Add(cell);
                        cells.Add(cell);
                        _places.Add(floor.Value);
                        _previous.Add(i);
                    }
                }
            }
        }

        public bool Contains(Vector3 place) => FindNearest(place) >= 0;

        /// <returns>The steps after the start, with the goal as the last one. Empty when no way leads there.</returns>
        public List<Vector3> WayTo(Vector3 goal)
        {
            List<Vector3> way = new List<Vector3>();
            for (int i = FindNearest(goal); i > 0; i = _previous[i])
            {
                way.Add(_places[i]);
            }

            way.Reverse();
            if (Contains(goal))
            {
                way.Add(goal);
            }

            return way;
        }

        /// <summary>Leaves out the steps between two places when somebody can walk straight from one to the other.</summary>
        public static List<Vector3> Shorten(Vector3 start, IReadOnlyList<Vector3> way, Func<Vector3, Vector3, bool> canWalkStraight)
        {
            List<Vector3> corners = new List<Vector3>();
            Vector3 place = start;
            int next = 0;
            while (next < way.Count)
            {
                Vector3 from = place;
                int first = next;
                int farthest = Enumerable.Range(first, way.Count - first).LastOrDefault(i => i == first || canWalkStraight(from, way[i]));
                place = way[farthest];
                corners.Add(place);
                next = farthest + 1;
            }

            return corners;
        }

        /// <returns>-1 when all places are too far away.</returns>
        private int FindNearest(Vector3 goal)
        {
            // Half of the way between two places that lie diagonally.
            const float near = 0.36f;
            const float sameHeight = 0.5f;
            return Enumerable.Range(0, _places.Count)
                .Where(i => Mathf.Abs(_places[i].y - goal.y) < sameHeight && Distance(_places[i], goal) <= near)
                .OrderBy(i => Distance(_places[i], goal))
                .DefaultIfEmpty(-1)
                .First();
        }

        private static float Distance(Vector3 first, Vector3 second) => new Vector2(first.x - second.x, first.z - second.z).magnitude;
    }
}
