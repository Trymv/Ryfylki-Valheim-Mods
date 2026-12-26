using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>The centre line of a wall, seen from above.</summary>
    public readonly struct WallSegment
    {
        public WallSegment(Vector2 start, Vector2 end, float halfThickness = 0f)
        {
            HalfThickness = halfThickness;
            Start = start;
            End = end;
        }

        public Vector2 Start { get; }

        public Vector2 End { get; }

        public float HalfThickness { get; }
    }
}
