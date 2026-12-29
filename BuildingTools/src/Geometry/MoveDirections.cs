using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>The directions for precise moving: along the sides of what is moved, but named as the player sees them.</summary>
    public static class MoveDirections
    {
        private const float QuarterTurn = 90f;

        /// <summary>The quarter turns to add to the angle of a piece, so that its z axis points away from the player as well as it can.</summary>
        public static int QuartersToLook(float turnDegrees, Vector3 look)
        {
            float lookDegrees = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            return Mathf.RoundToInt(Mathf.Repeat(lookDegrees - turnDegrees, 360f) / QuarterTurn) % 4;
        }

        public static float DegreesOf(float turnDegrees, int quarters) => turnDegrees + (quarters * QuarterTurn);

        /// <summary>The next size in a list from small to large. The setting can be any number between them.</summary>
        public static float NextStep(float[] sizes, float current, bool isLarger)
        {
            const float SameSize = 0.0001f;
            return isLarger
                ? sizes.Where(size => size > current + SameSize).DefaultIfEmpty(sizes[sizes.Length - 1]).First()
                : sizes.Where(size => size < current - SameSize).DefaultIfEmpty(sizes[0]).Last();
        }
    }
}
