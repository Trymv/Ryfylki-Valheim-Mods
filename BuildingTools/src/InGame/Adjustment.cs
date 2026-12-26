using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>How far something is turned around all axes, and moved up or down.</summary>
    internal sealed class Adjustment
    {
        private const float HeightStep = 0.05f;
        private const float LargeHeightStep = 0.5f;
        private const float LargestHeight = 10f;

        public float Turn { get; private set; }

        public float Tilt { get; private set; }

        public float Roll { get; private set; }

        public float Height { get; private set; }

        public bool IsLevel => Tilt == 0f && Roll == 0f;

        /// <summary>Unity turns around z first, then x and then y, and gives the angles of a piece in the same way.</summary>
        public Quaternion Rotation => Quaternion.Euler(Tilt, Turn, Roll);

        /// <summary>Only the part around the upright axis.</summary>
        public Quaternion LevelRotation => Quaternion.Euler(0f, Turn, 0f);

        public void Reset()
        {
            SetAngles(Vector3.zero);
            Height = 0f;
        }

        public void SetAngles(Vector3 angles) => (Tilt, Turn, Roll) = (angles.x, Mathf.Repeat(angles.y, 360f), angles.z);

        /// <summary>The held keys choose what the wheel changes.</summary>
        public void Use(int steps, float degreesPerStep)
        {
            float degrees = steps * degreesPerStep;
            if (HeldKeys.IsBuildKeyHeld)
            {
                float change = steps * (HeldKeys.IsShiftHeld ? LargeHeightStep : HeightStep);
                Height = Mathf.Clamp(Height + change, -LargestHeight, LargestHeight);
            }
            else if (HeldKeys.IsShiftHeld)
            {
                Tilt = Mathf.Repeat(Tilt + degrees, 360f);
            }
            else if (HeldKeys.IsControlHeld)
            {
                Roll = Mathf.Repeat(Roll + degrees, 360f);
            }
            else
            {
                Turn = Mathf.Repeat(Turn + degrees, 360f);
            }
        }
    }
}
