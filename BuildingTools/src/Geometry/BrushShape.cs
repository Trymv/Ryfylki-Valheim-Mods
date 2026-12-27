using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>The area on the ground that a tool changes, seen from above.</summary>
    public readonly struct BrushShape
    {
        private const int CirclePoints = 48;
        private const int PointsPerSide = 10;

        private readonly Vector2 _right;
        private readonly float _risePerMetre;

        /// <param name="radius">For a square: the distance from the middle to the middle of a side.</param>
        /// <param name="tiltDegrees">How steeply the ground should rise in the direction of the angle. 0 for level ground.</param>
        public BrushShape(Vector2 centre, float radius, bool isSquare, float angleDegrees, float tiltDegrees = 0f)
        {
            Centre = centre;
            Radius = radius;
            IsSquare = isSquare;
            float angle = angleDegrees * Mathf.Deg2Rad;
            _risePerMetre = Mathf.Tan(tiltDegrees * Mathf.Deg2Rad);
            _right = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
        }

        public Vector2 Centre { get; }

        public float Radius { get; }

        public bool IsSquare { get; }

        public bool IsTilted => _risePerMetre != 0f;

        /// <summary>Distance from the middle to the furthest point.</summary>
        public float Reach => IsSquare ? Radius * Mathf.Sqrt(2f) : Radius;

        public float Area => IsSquare ? 4f * Radius * Radius : Mathf.PI * Radius * Radius;

        private Vector2 Forward => new Vector2(-_right.y, _right.x);

        /// <summary>True for the same shape at almost the same place.</summary>
        public bool IsAlmost(BrushShape other, float largestDistance)
        {
            return IsSquare == other.IsSquare && Mathf.Approximately(Radius, other.Radius) && Mathf.Approximately(_risePerMetre, other._risePerMetre)
                && Vector2.Dot(_right, other._right) > 0.9999f && Vector2.Distance(Centre, other.Centre) <= largestDistance;
        }

        /// <summary>0 in the middle, 1 at the edge of a shape with this radius, and more outside.</summary>
        public float ShareAt(Vector2 point, float radius)
        {
            Vector2 offset = point - Centre;
            float distance = IsSquare
                ? Mathf.Max(Mathf.Abs(Vector2.Dot(offset, _right)), Mathf.Abs(Vector2.Dot(offset, Forward)))
                : offset.magnitude;
            return distance / radius;
        }

        /// <summary>How much higher the ground should be here than in the middle. Negative when it is lower.</summary>
        public float RiseAt(Vector2 point) => Vector2.Dot(point - Centre, Forward) * _risePerMetre;

        /// <summary>Points close together, so that a line through them can follow the ground.</summary>
        public List<Vector2> Outline()
        {
            Vector2 centre = Centre;
            Vector2 right = _right * Radius;
            Vector2 forward = Forward * Radius;
            if (!IsSquare)
            {
                return Enumerable.Range(0, CirclePoints)
                    .Select(i => i * 2f * Mathf.PI / CirclePoints)
                    .Select(angle => centre + (right * Mathf.Cos(angle)) + (forward * Mathf.Sin(angle)))
                    .ToList();
            }

            Vector2[] corners = { centre - right - forward, centre + right - forward, centre + right + forward, centre - right + forward };
            return Enumerable.Range(0, 4 * PointsPerSide)
                .Select(i => Vector2.Lerp(corners[i / PointsPerSide], corners[((i / PointsPerSide) + 1) % 4], (i % PointsPerSide) / (float)PointsPerSide))
                .ToList();
        }
    }
}
