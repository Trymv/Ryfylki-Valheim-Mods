using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>How much support a piece loses sideways, so that a chosen number of them can hang in a row.</summary>
    internal static class ReachInAir
    {
        /// <summary>From 100 to 10, or from 20 to 2: the same number of pieces also hangs from something weaker.</summary>
        private const float ShareLeftAtEnd = 0.1f;

        /// <summary>The game adds this to every distance.</summary>
        private const float ExtraDistance = 0.1f;

        /// <param name="length">From the middle of one piece to the middle of the next.</param>
        /// <returns>The share that is lost for each metre.</returns>
        public static float LossPerMetre(int piecesInRow, float length)
        {
            // Half a piece more, so that rounding never takes the last one.
            float keptByEach = Mathf.Pow(ShareLeftAtEnd, 1f / (piecesInRow + 0.5f));
            return (1f - keptByEach) / (length + ExtraDistance);
        }
    }
}
