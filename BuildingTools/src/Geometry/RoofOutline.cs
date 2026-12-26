using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>The counter-clockwise lower edge of a roof, without corners in the middle of straight sides.</summary>
    public sealed class RoofOutline
    {
        private const float StraightCornerDegrees = 3f;

        private RoofOutline(IReadOnlyList<Vector2> corners)
        {
            Corners = corners;
        }

        public IReadOnlyList<Vector2> Corners { get; }

        public int Count => Corners.Count;

        public bool IsConvex => Enumerable.Range(0, Count).All(corner => TurnAt(Corners, corner) > 0f);

        public static RoofOutline FromRoom(IReadOnlyList<Vector2> boundary)
        {
            return new RoofOutline(boundary
                .Where((corner, i) => Mathf.Abs(TurnAt(boundary, i)) > StraightCornerDegrees)
                .ToList());
        }

        /// <summary>Degrees the boundary turns at a corner. Positive for corners that point outward.</summary>
        public static float TurnAt(IReadOnlyList<Vector2> boundary, int corner)
        {
            Vector2 before = boundary[corner] - boundary[(corner + boundary.Count - 1) % boundary.Count];
            Vector2 after = boundary[(corner + 1) % boundary.Count] - boundary[corner];
            return Mathf.Atan2(PolygonMath.Cross(before, after), Vector2.Dot(before, after)) * Mathf.Rad2Deg;
        }

        public Vector2 StartOf(int side) => Corners[side];

        public Vector2 EndOf(int side) => Corners[(side + 1) % Count];

        public int SideBefore(int side) => (side + Count - 1) % Count;

        public Vector2 InwardOf(int side)
        {
            Vector2 direction = (EndOf(side) - StartOf(side)).normalized;
            return new Vector2(-direction.y, direction.x);
        }

        /// <summary>How far a point is on the inner side of the line through a side.</summary>
        public float DistanceFrom(int side, Vector2 point) => Vector2.Dot(InwardOf(side), point - StartOf(side));

        /// <summary>How a corner moves when both of its sides move inward by one metre.</summary>
        public Vector2 InwardMoveOf(int corner)
        {
            Vector2 before = InwardOf(SideBefore(corner));
            Vector2 after = InwardOf(corner);
            return (before + after) / (1f + Vector2.Dot(before, after));
        }

        /// <summary>Moves every side outward. Returns null when a side would disappear.</summary>
        public RoofOutline MovedOutward(float distance)
        {
            RoofOutline moved = new RoofOutline(Corners.Select((corner, i) => corner - (InwardMoveOf(i) * distance)).ToList());
            bool isPossible = Enumerable.Range(0, Count).All(side =>
                Vector2.Dot(moved.EndOf(side) - moved.StartOf(side), EndOf(side) - StartOf(side)) > 0f);
            return isPossible ? moved : null;
        }
    }
}
