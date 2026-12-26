using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// The box or cylinder that chooses what to copy. Positions are relative to where it was put down: one corner of
    /// the box, or the middle of the cylinder.
    /// </summary>
    public sealed class SelectionVolume
    {
        private const int FirstSideLength = 2;
        private const float RadiusPerStep = 0.5f;
        private const float HeightPerStep = 0.5f;
        private const float SmallestHeight = 0.5f;
        private const float SmallestRadius = 1f;
        private const int CircleCorners = 32;
        private const int CirclePostInterval = 8;
        private const int SamplesPerSide = 8;
        private const int ShortestSide = 1;

        // The camera is behind the player and mostly looks down a bit, so down needs more than up.
        private const float DegreesUpForHeight = 20f;
        private const float DegreesDownForHeight = 40f;

        // The lower corners start this far below the ground, where the player cannot see them.
        private const float FirstDepth = 0.5f;

        private Vector2Int _from;
        private Vector2Int _to;
        private float _radius = SmallestRadius;

        /// <param name="look">The direction in which the box lies, seen from its first corner.</param>
        public SelectionVolume(bool isCircle, Vector2 look)
        {
            IsCircle = isCircle;
            _from = new Vector2Int(look.x < 0f ? -FirstSideLength : 0, look.y < 0f ? -FirstSideLength : 0);
            _to = _from + (Vector2Int.one * FirstSideLength);
            Corner = new Vector3Int(look.x < 0f ? 1 : -1, -1, look.y < 0f ? 1 : -1);
            ChosenSide = Vector3Int.up;
        }

        public bool IsCircle { get; }

        /// <summary>The chosen corner of the box: -1 or 1 along each axis. Only the three sides that meet there can be moved.</summary>
        public Vector3Int Corner { get; private set; }

        /// <summary>The side that the player moves, as the direction out of the box. All upright sides of a cylinder move together.</summary>
        public Vector3Int ChosenSide { get; private set; }

        public Vector3 CornerPosition => PositionOf(Corner);

        /// <summary>A bit below the start, because floors lie below the surface the player clicks on.</summary>
        public float Bottom { get; private set; } = -FirstDepth;

        public float Top { get; private set; } = 3f;

        public string SizeText => IsCircle
            ? $"{_radius * 2f:0.#} m across, {Top - Bottom:0.#} m high"
            : $"{_to.x - _from.x} x {_to.y - _from.y} m, {Top - Bottom:0.#} m high";

        public Vector3 Centre => (Lowest + Highest) * 0.5f;

        /// <summary>The distance from the centre to the corner that is furthest away.</summary>
        public float Reach
        {
            get
            {
                float across = IsCircle ? _radius : ((Vector2)(_to - _from)).magnitude * 0.5f;
                return new Vector2(across, (Top - Bottom) * 0.5f).magnitude;
            }
        }

        private Vector3 Lowest => IsCircle ? new Vector3(-_radius, Bottom, -_radius) : new Vector3(_from.x, Bottom, _from.y);

        private Vector3 Highest => IsCircle ? new Vector3(_radius, Top, _radius) : new Vector3(_to.x, Top, _to.y);

        /// <summary>Chooses the corner that is closest to the middle of the screen.</summary>
        public void ChooseCorner(Vector3 eye, Vector3 look)
        {
            Corner = AllCorners().OrderBy(corner => DegreesTo(corner, eye, look)).First();
        }

        /// <summary>Chooses the side to move only from the direction of the look, also when the player looks past the box.</summary>
        public void ChooseSide(Vector3 look)
        {
            float degreesUp = Mathf.Asin(look.normalized.y) * Mathf.Rad2Deg;
            if (degreesUp > DegreesUpForHeight || degreesUp < -DegreesDownForHeight)
            {
                int upOrDown = degreesUp > 0f ? 1 : -1;
                ChosenSide = new Vector3Int(0, IsCircle ? upOrDown : Corner.y, 0);
            }
            else
            {
                ChosenSide = Mathf.Abs(look.x) > Mathf.Abs(look.z) ? new Vector3Int(Corner.x, 0, 0) : new Vector3Int(0, 0, Corner.z);
            }
        }

        /// <summary>Out with positive steps, and back with negative ones.</summary>
        public void MoveChosenSide(int steps)
        {
            if (ChosenSide.y > 0)
            {
                MoveTop(steps);
            }
            else if (ChosenSide.y < 0)
            {
                MoveBottom(-steps);
            }
            else if (IsCircle)
            {
                _radius = Mathf.Max(SmallestRadius, _radius + (steps * RadiusPerStep));
            }
            else
            {
                MoveWall(new Vector2Int(ChosenSide.x, ChosenSide.z), steps);
            }
        }

        public void MoveTop(int steps) => Top = Mathf.Max(Bottom + SmallestHeight, Top + (steps * HeightPerStep));

        public void MoveBottom(int steps) => Bottom = Mathf.Min(Top - SmallestHeight, Bottom + (steps * HeightPerStep));

        /// <summary>Seen from above, counter-clockwise.</summary>
        public List<Vector2> Outline()
        {
            if (IsCircle)
            {
                return Enumerable.Range(0, CircleCorners)
                    .Select(i => i * 2f * Mathf.PI / CircleCorners)
                    .Select(angle => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _radius)
                    .ToList();
            }

            Vector2 from = _from;
            Vector2 to = _to;
            return new List<Vector2> { from, new Vector2(to.x, from.y), to, new Vector2(from.x, to.y) };
        }

        /// <summary>True for the corners of the outline that get an upright line.</summary>
        public bool HasPostAt(int corner) => !IsCircle || corner % CirclePostInterval == 0;

        public bool Contains(Vector3 point)
        {
            if (point.y < Bottom || point.y > Top)
            {
                return false;
            }

            return IsCircle
                ? (point.x * point.x) + (point.z * point.z) <= _radius * _radius
                : point.x >= _from.x && point.x <= _to.x && point.z >= _from.y && point.z <= _to.y;
        }

        /// <summary>How much of a piece is inside, from 0 to 1.</summary>
        /// <param name="min">The lowest corner of the box around the piece, in its own coordinates.</param>
        /// <param name="max">The highest corner of that box.</param>
        /// <param name="toVolume">Turns a position in the piece into one in this volume.</param>
        /// <param name="isSolid">False where a cut piece has been cut away.</param>
        public float ShareInside(Vector3 min, Vector3 max, Func<Vector3, Vector3> toVolume, Func<Vector3, bool> isSolid)
        {
            List<Vector3> corners = Enumerable.Range(0, 8)
                .Select(i => toVolume(new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z)))
                .ToList();
            if (corners.TrueForAll(Contains))
            {
                return 1f;
            }

            if (IsClearlyOutside(corners))
            {
                return 0f;
            }

            int solidCount = 0;
            int insideCount = 0;
            Vector3 cell = (max - min) / SamplesPerSide;
            for (int i = 0; i < SamplesPerSide * SamplesPerSide * SamplesPerSide; i++)
            {
                Vector3 index = new Vector3(i % SamplesPerSide, i / SamplesPerSide % SamplesPerSide, i / (SamplesPerSide * SamplesPerSide));
                Vector3 sample = min + Vector3.Scale(cell, index + (Vector3.one * 0.5f));
                if (isSolid(sample))
                {
                    solidCount++;
                    insideCount += Contains(toVolume(sample)) ? 1 : 0;
                }
            }

            return solidCount == 0 ? 0f : insideCount / (float)solidCount;
        }

        private bool IsClearlyOutside(List<Vector3> corners)
        {
            Vector3 lowest = Lowest;
            Vector3 highest = Highest;
            return Enumerable.Range(0, 3).Any(axis =>
                corners.TrueForAll(corner => corner[axis] < lowest[axis]) || corners.TrueForAll(corner => corner[axis] > highest[axis]));
        }

        private static IEnumerable<Vector3Int> AllCorners()
        {
            return Enumerable.Range(0, 8).Select(i => new Vector3Int((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        }

        private Vector3 PositionOf(Vector3Int corner)
        {
            return new Vector3(
                corner.x < 0 ? Lowest.x : Highest.x,
                corner.y < 0 ? Lowest.y : Highest.y,
                corner.z < 0 ? Lowest.z : Highest.z);
        }

        /// <summary>For a lower corner the point where its post comes out of the ground counts too.</summary>
        private float DegreesTo(Vector3Int corner, Vector3 eye, Vector3 look)
        {
            Vector3 toCorner = PositionOf(corner) - eye;
            float degrees = Vector3.Angle(toCorner, look);
            return corner.y > 0 ? degrees : Mathf.Min(degrees, Vector3.Angle(toCorner + (Vector3.up * FirstDepth), look));
        }

        private void MoveWall(Vector2Int direction, int steps)
        {
            Vector2Int change = direction * steps;
            if (direction.x + direction.y > 0)
            {
                _to = Vector2Int.Max(_to + change, _from + (Vector2Int.one * ShortestSide));
            }
            else
            {
                _from = Vector2Int.Min(_from + change, _to - (Vector2Int.one * ShortestSide));
            }
        }
    }
}
