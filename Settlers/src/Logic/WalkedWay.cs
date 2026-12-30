using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>A way through several points, and where somebody is after some metres of it.</summary>
    public sealed class WalkedWay
    {
        private const float ShortestPart = 0.3f;

        private readonly List<Vector3> _points = new List<Vector3>();

        /// <param name="points">Points that are nearly the same count as one, or the walker would turn around for a moment.</param>
        public WalkedWay(IEnumerable<Vector3> points)
        {
            foreach (Vector3 point in points)
            {
                if (_points.Count == 0 || FlatDistance(_points[_points.Count - 1], point) >= ShortestPart)
                {
                    _points.Add(point);
                }
            }

            Length = Enumerable.Range(1, System.Math.Max(0, _points.Count - 1)).Sum(i => LengthOfPart(i));
        }

        public float Length { get; }

        public IReadOnlyList<Vector3> Points => _points;

        public bool IsEmpty => _points.Count < 2;

        /// <summary>Without the height. Only for a way that is not empty.</summary>
        public Vector3 FirstDirection => DirectionOfPart(1);

        public Vector3 LastDirection => DirectionOfPart(_points.Count - 1);

        /// <param name="metres">Goes on in the same direction before the start and after the end.</param>
        public Vector3 PointAt(float metres)
        {
            int part = 1;
            float left = metres;
            while (part < _points.Count - 1 && left > LengthOfPart(part))
            {
                left -= LengthOfPart(part);
                part++;
            }

            float share = left / LengthOfPart(part);
            Vector3 point = _points[part - 1] + (_points[part] - _points[part - 1]) * share;
            point.y = Mathf.Lerp(_points[part - 1].y, _points[part].y, share);
            return point;
        }

        private static float FlatDistance(Vector3 first, Vector3 second) => new Vector2(first.x - second.x, first.z - second.z).magnitude;

        private float LengthOfPart(int part) => FlatDistance(_points[part - 1], _points[part]);

        private Vector3 DirectionOfPart(int part)
        {
            Vector3 direction = _points[part] - _points[part - 1];
            direction.y = 0f;
            return direction.normalized;
        }
    }
}
