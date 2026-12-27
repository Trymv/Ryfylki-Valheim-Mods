using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>One scaffolding in a stack that grows downwards.</summary>
    internal readonly struct StackedPart
    {
        public StackedPart(float bottom, float height)
        {
            Bottom = bottom;
            Height = height;
        }

        /// <summary>Counted from the bottom of the part that the stack hangs under, so it is never above zero.</summary>
        public float Bottom { get; }

        public float Height { get; }
    }

    internal static class ScaffoldStack
    {
        /// <summary>A smaller gap is hidden by the uneven ground.</summary>
        private const float SmallestGap = 0.05f;

        /// <summary>Whole parts from the top down. The last one gets the height that is left, and may stand a bit in the ground.</summary>
        public static List<StackedPart> FillDown(float gap, float height, float smallestHeight)
        {
            List<StackedPart> parts = new List<StackedPart>();
            float bottom = 0f;
            while (gap + bottom > SmallestGap)
            {
                float left = gap + bottom;
                float partHeight = left >= height ? height : Mathf.Max(smallestHeight, left);
                bottom -= partHeight;
                parts.Add(new StackedPart(bottom, partHeight));
            }

            return parts;
        }
    }
}
