using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>
    /// Which rung a hand or foot holds at a height on the ladder. It holds one rung while the body passes, and then moves two
    /// rungs on, as the other side holds the rung between.
    /// </summary>
    internal readonly struct GripPlan
    {
        private const float HoldingShare = 0.55f;

        private GripPlan(float height, float lift)
        {
            Height = height;
            Lift = lift;
        }

        /// <summary>Above the bottom of the ladder.</summary>
        public float Height { get; }

        /// <summary>From 0 to 1: how far the hand or foot is on its way through the air.</summary>
        public float Lift { get; }

        /// <param name="bodyHeight">Of the soles, above the bottom of the ladder.</param>
        /// <param name="reach">How far above the soles this hand or foot takes hold.</param>
        /// <param name="isOtherSide">True for the pair that moves while the first pair holds.</param>
        public static GripPlan For(float bodyHeight, float rungSpacing, float reach, bool isOtherSide)
        {
            float stride = rungSpacing * 2f;
            float offset = isOtherSide ? 0.5f : 0f;
            float strides = (bodyHeight / stride) + offset;
            float whole = Mathf.Floor(strides);
            float moving = Mathf.Clamp01((strides - whole - HoldingShare) / (1f - HoldingShare));
            float eased = moving * moving * (3f - (2f * moving));
            float reachInRungs = Mathf.Round(reach / rungSpacing) * rungSpacing;
            return new GripPlan(((whole + eased - offset) * stride) + reachInRungs, Mathf.Sin(moving * Mathf.PI));
        }
    }
}
