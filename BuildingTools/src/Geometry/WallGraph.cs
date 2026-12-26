using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Joins wall lines into a network of corners and connections, without loose ends.</summary>
    public sealed class WallGraph
    {
        private readonly float _joinDistance;
        private readonly List<Vector2> _corners = new List<Vector2>();
        private readonly List<HashSet<int>> _neighbours = new List<HashSet<int>>();

        public WallGraph(IReadOnlyList<WallSegment> walls, float joinDistance)
        {
            _joinDistance = joinDistance;
            List<(int Start, int End)> wallEnds = WallEndExtender.Extend(walls, joinDistance)
                .Select(wall => (FindOrAddCorner(wall.Start), FindOrAddCorner(wall.End)))
                .Where(ends => ends.Item1 != ends.Item2)
                .Distinct()
                .ToList();
            AddCrossings(wallEnds);
            foreach ((int start, int end) in wallEnds)
            {
                ConnectCornersAlongWall(start, end);
            }

            RemoveLooseEnds();
        }

        public IReadOnlyList<Vector2> Corners => _corners;

        /// <summary>All closed loops. Rooms are counter-clockwise, outlines around a group of walls are clockwise.</summary>
        public List<List<int>> FindLoops()
        {
            List<List<int>> loops = new List<List<int>>();
            HashSet<(int From, int To)> visitedDirections = new HashSet<(int From, int To)>();
            List<int>[] sortedNeighbours = _neighbours.Select(SortByAngle).ToArray();
            for (int corner = 0; corner < _corners.Count; corner++)
            {
                foreach (int neighbour in sortedNeighbours[corner])
                {
                    if (!visitedDirections.Contains((corner, neighbour)))
                    {
                        loops.Add(FollowLoop(corner, neighbour, sortedNeighbours, visitedDirections));
                    }
                }
            }

            return loops;
        }

        private static List<int> FollowLoop(
            int firstCorner,
            int secondCorner,
            List<int>[] sortedNeighbours,
            HashSet<(int From, int To)> visitedDirections)
        {
            List<int> loop = new List<int>();
            int from = firstCorner;
            int to = secondCorner;
            while (visitedDirections.Add((from, to)))
            {
                loop.Add(from);
                List<int> choices = sortedNeighbours[to];
                int cameFromIndex = choices.IndexOf(from);
                int next = choices[(cameFromIndex + choices.Count - 1) % choices.Count];
                from = to;
                to = next;
            }

            return loop;
        }

        private List<int> SortByAngle(HashSet<int> neighbours, int corner)
        {
            return neighbours
                .OrderBy(neighbour =>
                {
                    Vector2 direction = _corners[neighbour] - _corners[corner];
                    return Mathf.Atan2(direction.y, direction.x);
                })
                .ToList();
        }

        private int FindOrAddCorner(Vector2 position)
        {
            int closest = -1;
            float closestDistance = _joinDistance;
            for (int i = 0; i < _corners.Count; i++)
            {
                float distance = Vector2.Distance(_corners[i], position);
                if (distance <= closestDistance)
                {
                    closest = i;
                    closestDistance = distance;
                }
            }

            if (closest >= 0)
            {
                return closest;
            }

            _corners.Add(position);
            _neighbours.Add(new HashSet<int>());
            return _corners.Count - 1;
        }

        private void AddCrossings(List<(int Start, int End)> wallEnds)
        {
            for (int first = 0; first < wallEnds.Count; first++)
            {
                for (int second = first + 1; second < wallEnds.Count; second++)
                {
                    if (TryFindCrossing(wallEnds[first], wallEnds[second], out Vector2 crossing))
                    {
                        FindOrAddCorner(crossing);
                    }
                }
            }
        }

        private bool TryFindCrossing((int Start, int End) first, (int Start, int End) second, out Vector2 crossing)
        {
            Vector2 firstStart = _corners[first.Start];
            Vector2 secondStart = _corners[second.Start];
            Vector2 firstDirection = _corners[first.End] - firstStart;
            Vector2 secondDirection = _corners[second.End] - secondStart;
            crossing = Vector2.zero;
            float divisor = PolygonMath.Cross(firstDirection, secondDirection);
            if (Mathf.Abs(divisor) < 1e-5f)
            {
                return false;
            }

            float firstShare = PolygonMath.Cross(secondStart - firstStart, secondDirection) / divisor;
            float secondShare = PolygonMath.Cross(secondStart - firstStart, firstDirection) / divisor;
            crossing = firstStart + (firstDirection * firstShare);
            return firstShare >= 0f && firstShare <= 1f && secondShare >= 0f && secondShare <= 1f;
        }

        private void ConnectCornersAlongWall(int wallStart, int wallEnd)
        {
            Vector2 start = _corners[wallStart];
            Vector2 end = _corners[wallEnd];
            List<int> cornersOnWall = Enumerable.Range(0, _corners.Count)
                .Where(corner => corner != wallStart && corner != wallEnd)
                .Where(corner => PolygonMath.DistanceToSegment(start, end, _corners[corner]) <= _joinDistance)
                .OrderBy(corner => PolygonMath.ClosestShareOnSegment(start, end, _corners[corner]))
                .ToList();
            int previous = wallStart;
            foreach (int corner in cornersOnWall.Append(wallEnd))
            {
                _neighbours[previous].Add(corner);
                _neighbours[corner].Add(previous);
                previous = corner;
            }
        }

        private void RemoveLooseEnds()
        {
            Stack<int> looseEnds = new Stack<int>(Enumerable.Range(0, _corners.Count).Where(IsLooseEnd));
            while (looseEnds.Count > 0)
            {
                int looseEnd = looseEnds.Pop();
                foreach (int neighbour in _neighbours[looseEnd])
                {
                    _neighbours[neighbour].Remove(looseEnd);
                    if (IsLooseEnd(neighbour))
                    {
                        looseEnds.Push(neighbour);
                    }
                }

                _neighbours[looseEnd].Clear();
            }
        }

        private bool IsLooseEnd(int corner) => _neighbours[corner].Count == 1;
    }
}
