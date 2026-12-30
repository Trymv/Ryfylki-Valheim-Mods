using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>Leads a climber through an opening of 1 x 1 m, also when the ladder does not stand exactly at the middle of a side.</summary>
    internal static class HatchGap
    {
        /// <summary>Farther from the middle than this, the ladder stands beside the trapdoor and not at it.</summary>
        public const float Reach = 0.7f;

        /// <summary>A body with a radius of 0.3 m then stays inside the 0.5 m to the floors around the trapdoor.</summary>
        public const float LargestOffset = 0.17f;

        /// <summary>The climber moves sideways little by little over this distance, above and below the trapdoor.</summary>
        private const float WayToFull = 0.8f;

        /// <param name="offset">Where the body is, counted from the middle of the trapdoor along its sides.</param>
        /// <returns>How far the body must move to fit, or zero when it is not at the trapdoor.</returns>
        public static Vector2 FindMove(Vector2 offset)
        {
            bool isAtTrapdoor = Mathf.Abs(offset.x) <= Reach && Mathf.Abs(offset.y) <= Reach;
            Vector2 inside = new Vector2(Mathf.Clamp(offset.x, -LargestOffset, LargestOffset), Mathf.Clamp(offset.y, -LargestOffset, LargestOffset));
            return isAtTrapdoor ? inside - offset : Vector2.zero;
        }

        /// <param name="trapdoor">Its height above the feet.</param>
        /// <returns>1 while the body is in the opening, and less and less down to 0 away from it.</returns>
        public static float ShareOfMove(float trapdoor, float bodyHeight)
        {
            float distance = Mathf.Max(0f, Mathf.Max(-trapdoor, trapdoor - bodyHeight));
            return Mathf.Clamp01(1f - (distance / WayToFull));
        }
    }
}
