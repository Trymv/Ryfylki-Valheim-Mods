using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>The bends in a way. The shortest way touches the corner of every house that it goes around.</summary>
    public static class WayCorner
    {
        /// <summary>Smaller bends do not lead around anything.</summary>
        private const float SmallestBend = 8f;

        /// <returns>Away from what the way bends around, seen from above, with length 1. Zero for a straight way.</returns>
        public static Vector3 Outwards(Vector3 before, Vector3 corner, Vector3 after)
        {
            Vector3 arriving = Flat(corner - before);
            Vector3 leaving = Flat(after - corner);
            bool isStraight = arriving == Vector3.zero || leaving == Vector3.zero || Vector3.Angle(arriving, leaving) < SmallestBend;
            return isStraight ? Vector3.zero : Flat(arriving - leaving);
        }

        private static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z).normalized;
    }
}
