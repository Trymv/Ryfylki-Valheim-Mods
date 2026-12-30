using HarmonyLib;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// The game turns the held piece when the wheel moves. While a wall or roof is being planned the turn is
    /// used for the plan instead, and the held piece stays as it was.
    /// </summary>
    internal sealed class ScrollWheel
    {
        private static readonly AccessTools.FieldRef<Player, int> RotationField =
            AccessTools.FieldRefAccess<Player, int>("m_placeRotation");

        private int? _rotationBefore;

        private static readonly AccessTools.FieldRef<Player, float> DegreesPerStepField =
            AccessTools.FieldRefAccess<Player, float>("m_placeRotationDegrees");

        public static float TurnDegreesOf(Player player) => RotationField(player) * DegreesPerStepField(player);

        /// <summary>Turns the held piece to the closest of the angles that the game can use.</summary>
        public static void TurnTo(Player player, float degrees) => RotationField(player) = UnityEngine.Mathf.RoundToInt(degrees / DegreesPerStepField(player));

        /// <summary>The game only turns pieces within reach of the hammer. This does it for tools that reach further.</summary>
        public static void TurnHiddenPiece(Player player)
        {
            float wheel = ZInput.GetMouseScrollWheel();
            RotationField(player) += wheel == 0f ? 0 : System.Math.Sign(wheel);
        }

        /// <summary>Call when the wheel turns the held piece as normal again.</summary>
        public void Release() => _rotationBefore = null;

        public int ReadSteps(Player player)
        {
            ref int rotation = ref RotationField(player);
            int steps = rotation - (_rotationBefore ?? rotation);
            rotation -= steps;
            _rotationBefore = rotation;
            return steps;
        }
    }

    /// <summary>Reads the wheel itself, for when the game has no piece in hand that it turns.</summary>
    internal sealed class WheelReader
    {
        // The same as in the game, so a touchpad does not scroll many steps at once.
        private const float Threshold = 0.1f;

        private float _wheel;

        public void Forget() => _wheel = 0f;

        public int ReadSteps()
        {
            _wheel += ZInput.GetMouseScrollWheel();
            if (UnityEngine.Mathf.Abs(_wheel) <= Threshold)
            {
                return 0;
            }

            int step = System.Math.Sign(_wheel);
            _wheel = 0f;
            return step;
        }
    }
}
