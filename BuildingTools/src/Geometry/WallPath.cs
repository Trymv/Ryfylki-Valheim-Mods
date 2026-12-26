using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>A line through several points, measured in metres from its first point.</summary>
    public sealed class WallPath
    {
        private readonly IReadOnlyList<Vector2> _points;
        private readonly List<float> _distances = new List<float> { 0f };

        public WallPath(IReadOnlyList<Vector2> points)
        {
            _points = points;
            for (int i = 1; i < points.Count; i++)
            {
                _distances.Add(_distances[i - 1] + Vector2.Distance(points[i - 1], points[i]));
            }
        }

        public float Length => _distances[_distances.Count - 1];

        /// <summary>Where the first wall on this path ends.</summary>
        public float FirstJoint => _distances[1];

        /// <summary>The position after some metres. The path continues straight past both of its ends.</summary>
        public Vector2 PointAt(float distance)
        {
            int segment = Mathf.Max(0, _distances.FindLastIndex(start => start <= distance));
            segment = Mathf.Min(segment, _points.Count - 2);
            Vector2 direction = (_points[segment + 1] - _points[segment]).normalized;
            return _points[segment] + (direction * (distance - _distances[segment]));
        }

        /// <summary>
        /// The average position of a stretch. A straight wall placed here stands half inside and half outside
        /// a bend, which on a circle is the same as turning the whole circle.
        /// </summary>
        public Vector2 CentreOf(float from, float to)
        {
            List<float> stops = _distances.Where(distance => distance > from && distance < to)
                .Prepend(from)
                .Append(to)
                .ToList();
            Vector2 weightedSum = Vector2.zero;
            for (int i = 1; i < stops.Count; i++)
            {
                weightedSum += (PointAt(stops[i - 1]) + PointAt(stops[i])) * (0.5f * (stops[i] - stops[i - 1]));
            }

            return weightedSum / (to - from);
        }
    }
}
