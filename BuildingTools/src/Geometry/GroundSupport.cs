using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>The box in which the game looks for the ground that carries a piece.</summary>
    public sealed class SupportBox
    {
        private readonly Vector3 _centre;
        private readonly Vector3[] _axes;
        private readonly float[] _halfSizes;

        /// <param name="axes">The directions of the three sides, each with length 1.</param>
        public SupportBox(Vector3 centre, Vector3[] axes, Vector3 halfSize)
        {
            _centre = centre;
            _axes = axes;
            _halfSizes = new[] { halfSize.x, halfSize.y, halfSize.z };
            Reach = new Vector2(ReachAlong(axis => axis.x), ReachAlong(axis => axis.z));
        }

        public Vector2 Centre => new Vector2(_centre.x, _centre.z);

        /// <summary>How far the box goes to each side of its centre, seen from above.</summary>
        public Vector2 Reach { get; }

        public bool Contains(Vector3 place)
        {
            Vector3 offset = place - _centre;
            return Enumerable.Range(0, _axes.Length).All(side => Mathf.Abs(Vector3.Dot(offset, _axes[side])) <= _halfSizes[side]);
        }

        private float ReachAlong(Func<Vector3, float> lengthOf)
        {
            return Enumerable.Range(0, _axes.Length).Sum(side => Mathf.Abs(lengthOf(_axes[side])) * _halfSizes[side]);
        }
    }

    /// <summary>Makes sure that no piece standing on the ground is left hanging in the air when Fill digs below a floor.</summary>
    public static class GroundSupport
    {
        private const int LargestAttemptCount = 4;
        private const int SpotsPerMetre = 8;
        private const float SmallestDepth = 0.002f;

        /// <summary>As GroundFill.Plan, but every box that touches the ground still touches it afterwards.</summary>
        public static Dictionary<(int X, int Y), float> PlanFill(
            IReadOnlyDictionary<(int X, int Y), float> before,
            IReadOnlyDictionary<(int X, int Y), float> wanted,
            FillArea area,
            (int X, int Y) firstSpot,
            IReadOnlyList<SupportBox> boxes)
        {
            HashSet<(int X, int Y)> kept = new HashSet<(int X, int Y)>();
            Dictionary<(int X, int Y), float> plan = GroundFill.Plan(before, wanted, area, firstSpot, kept);
            List<(int X, int Y)> missed = FindMissedPoints(before, plan, boxes);
            for (int attempt = 1; attempt <= LargestAttemptCount && missed.Count > 0; attempt++)
            {
                // The last attempt digs nothing at all.
                kept.UnionWith(attempt == LargestAttemptCount ? before.Keys : missed);
                plan = GroundFill.Plan(before, wanted, area, firstSpot, kept);
                missed = FindMissedPoints(before, plan, boxes);
            }

            return plan;
        }

        /// <summary>The lowered points that carried a box which no longer touches the ground.</summary>
        private static List<(int X, int Y)> FindMissedPoints(
            IReadOnlyDictionary<(int X, int Y), float> before, IReadOnlyDictionary<(int X, int Y), float> plan, IReadOnlyList<SupportBox> boxes)
        {
            HashSet<(int X, int Y)> lowered = new HashSet<(int X, int Y)>(plan.Where(entry => entry.Value < before[entry.Key] - SmallestDepth).Select(entry => entry.Key));
            if (lowered.Count == 0)
            {
                return new List<(int X, int Y)>();
            }

            Dictionary<(int X, int Y), float> after = before.ToDictionary(entry => entry.Key, entry => plan.TryGetValue(entry.Key, out float height) ? height : entry.Value);
            return boxes.SelectMany(box => FindCarriers(box, before, after)).Where(lowered.Contains).Distinct().ToList();
        }

        /// <summary>The points that carried the box before. None when it is still carried.</summary>
        private static IEnumerable<(int X, int Y)> FindCarriers(
            SupportBox box, IReadOnlyDictionary<(int X, int Y), float> before, IReadOnlyDictionary<(int X, int Y), float> after)
        {
            List<(int X, int Y)> spots = SpotsBelow(box)
                .Where(spot => GroundFill.PointsAround(spot.X, spot.Y, SpotsPerMetre).TrueForAll(before.ContainsKey))
                .ToList();
            return spots.Exists(spot => IsTouching(box, spot, after))
                ? Enumerable.Empty<(int X, int Y)>()
                : spots.Where(spot => IsTouching(box, spot, before)).SelectMany(spot => GroundFill.PointsAround(spot.X, spot.Y, SpotsPerMetre));
        }

        private static IEnumerable<(int X, int Y)> SpotsBelow(SupportBox box)
        {
            Vector2 first = (box.Centre - box.Reach) * SpotsPerMetre;
            Vector2 last = (box.Centre + box.Reach) * SpotsPerMetre;
            for (int x = Mathf.CeilToInt(first.x); x <= Mathf.FloorToInt(last.x); x++)
            {
                for (int y = Mathf.CeilToInt(first.y); y <= Mathf.FloorToInt(last.y); y++)
                {
                    yield return (x, y);
                }
            }
        }

        private static bool IsTouching(SupportBox box, (int X, int Y) spot, IReadOnlyDictionary<(int X, int Y), float> heights)
        {
            float height = GroundFill.HeightAt(heights, spot.X, spot.Y, SpotsPerMetre);
            return box.Contains(new Vector3(spot.X / (float)SpotsPerMetre, height, spot.Y / (float)SpotsPerMetre));
        }
    }
}
