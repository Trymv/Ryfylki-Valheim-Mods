using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>Where the elbow or knee goes when the hand or foot must reach a point.</summary>
    internal static class LimbBend
    {
        /// <summary>A completely straight arm looks stiff and flips over easily.</summary>
        private const float LongestShare = 0.98f;

        public static Vector3 ReachablePoint(Vector3 root, Vector3 target, float upperLength, float lowerLength)
        {
            float shortest = Mathf.Abs(upperLength - lowerLength) * 1.02f;
            float distance = Mathf.Clamp((target - root).magnitude, shortest, (upperLength + lowerLength) * LongestShare);
            return root + ((target - root).normalized * distance);
        }

        /// <param name="end">Must be reachable.</param>
        /// <param name="bendDirection">The side to which the joint should point.</param>
        public static Vector3 FindJoint(Vector3 root, Vector3 end, float upperLength, float lowerLength, Vector3 bendDirection)
        {
            Vector3 line = end - root;
            float distance = line.magnitude;
            Vector3 direction = line / distance;
            float along = ((upperLength * upperLength) - (lowerLength * lowerLength) + (distance * distance)) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, (upperLength * upperLength) - (along * along)));
            Vector3 side = (bendDirection - (direction * Vector3.Dot(bendDirection, direction))).normalized;
            return root + (direction * along) + (side * aside);
        }
    }
}
