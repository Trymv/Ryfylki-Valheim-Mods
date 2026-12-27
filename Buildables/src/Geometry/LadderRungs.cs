using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>Where the rungs of a ladder are. The top one is always level with the top, so stacked ladders continue evenly.</summary>
    internal static class LadderRungs
    {
        private const float WantedSpacing = 0.3f;

        public static int Count(float height) => Mathf.Max(1, Mathf.RoundToInt(height / WantedSpacing));

        public static float Spacing(float height) => height / Count(height);
    }
}
