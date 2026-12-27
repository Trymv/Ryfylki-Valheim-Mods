using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>
    /// A key takes a swimming player a little under water. From there they swim where they look and stay at the same depth
    /// when they do nothing. The dive ends when they come up to the surface.
    /// </summary>
    internal static class Diving
    {
        private const float StartDepth = 1.3f;
        private const float StartSpeed = 2.5f;
        private const float LongestStart = 1.2f;
        private const float SurfaceDepth = 0.25f;
        private const float BreathDepth = 0.4f;
        private const float RiseSpeed = 2.5f;
        private const float SpeedChange = 20f;
        private const float LevelAngle = 8f;
        private const float LeastForwardPart = 0.15f;
        private const string JumpButton = "Jump";

        private static float s_startEnd;

        /// <summary>True from the press of the key until the player is back at the surface.</summary>
        public static bool IsActive { get; private set; }

        public static bool IsUnder { get; private set; }

        /// <summary>How steep the player swims, in degrees. Up is positive.</summary>
        public static float Pitch { get; private set; }

        public static bool IsOn => QualityOfLifePlugin.Options.Diving.Value;

        private static bool IsStarting => Time.time < s_startEnd;

        public static bool IsDiver(Character character) => IsActive && character == Player.m_localPlayer;

        public static void Update(Player player)
        {
            if (!IsOn || !player.IsSwimming())
            {
                Stop();
                return;
            }

            if (!IsActive && Keys.IsPressed(QualityOfLifePlugin.Options.DiveKey) && Keys.CanPlay(player))
            {
                IsActive = true;
                s_startEnd = Time.time + LongestStart;
            }

            float depth = DepthBelowSurface(player);
            s_startEnd = depth >= StartDepth ? 0f : s_startEnd;
            if (IsActive && !IsStarting && depth < SurfaceDepth)
            {
                Stop();
            }

            IsUnder = IsActive && depth > BreathDepth;
        }

        public static void Stop()
        {
            IsActive = false;
            IsUnder = false;
            Pitch = 0f;
            s_startEnd = 0f;
        }

        /// <summary>Zero for a player who swims at the surface.</summary>
        private static float DepthBelowSurface(Player player) => player.GetLiquidLevel() - player.m_swimDepth - player.transform.position.y;

        /// <summary>Players normally look a little down, so small angles count as level.</summary>
        private static float FindLookPitch(Vector3 look)
        {
            float angle = Mathf.Asin(Mathf.Clamp(look.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            return Mathf.Sign(angle) * Mathf.Max(0f, Mathf.Abs(angle) - LevelAngle);
        }

        private static float FindVerticalSpeed(Player player, float forward)
        {
            if (IsStarting)
            {
                return -StartSpeed;
            }

            bool isRising = ZInput.GetButton(JumpButton) && Keys.CanPlay(player);
            return isRising ? RiseSpeed : forward * Mathf.Sin(Pitch * Mathf.Deg2Rad) * player.m_swimSpeed;
        }

        [HarmonyPatch(typeof(Character), "UpdateSwimming")]
        internal static class MovePatch
        {
            internal struct Before
            {
                public bool IsDiver;
                public Vector3 MoveDirection;
                public float Forward;
                public float VerticalSpeed;
            }

            /// <summary>The game only swims level, so the part that goes up or down is taken from the forward speed.</summary>
            private static void Prefix(Character __instance, out Before __state)
            {
                __state = new Before { IsDiver = IsDiver(__instance) };
                if (!__state.IsDiver)
                {
                    return;
                }

                Vector3 look = __instance.GetLookDir();
                Vector3 levelLook = new Vector3(look.x, 0f, look.z).normalized;
                Vector3 move = GameAccess.MoveDirection(__instance);
                float forward = Vector3.Dot(move, levelLook);
                Pitch = Mathf.Abs(forward) > 0.1f ? FindLookPitch(look) : 0f;
                __state.MoveDirection = move;
                __state.Forward = forward;
                __state.VerticalSpeed = GameAccess.Body(__instance).linearVelocity.y;
                float levelPart = Mathf.Max(LeastForwardPart, Mathf.Cos(Pitch * Mathf.Deg2Rad));
                GameAccess.MoveDirection(__instance) = move - (levelLook * forward * (1f - levelPart));
            }

            private static void Postfix(Character __instance, float dt, Before __state)
            {
                if (!__state.IsDiver)
                {
                    return;
                }

                GameAccess.MoveDirection(__instance) = __state.MoveDirection;
                Rigidbody body = GameAccess.Body(__instance);
                Vector3 velocity = body.linearVelocity;
                velocity.y = Mathf.MoveTowards(__state.VerticalSpeed, FindVerticalSpeed((Player)__instance, __state.Forward), SpeedChange * dt);
                body.linearVelocity = velocity;

                // The game turns gravity on again as soon as the player moves in any other way.
                body.useGravity = false;
            }
        }

        /// <summary>Without this the player stands up and walks on the bottom, and can jump and roll there.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.IsOnGround))]
        internal static class NoGroundPatch
        {
            private static void Postfix(Character __instance, ref bool __result) => __result &= !IsDiver(__instance);
        }

        [HarmonyPatch(typeof(Character), nameof(Character.Jump))]
        internal static class NoJumpPatch
        {
            private static bool Prefix(Character __instance) => !IsDiver(__instance);
        }

        [HarmonyPatch(typeof(Player), "Dodge")]
        internal static class NoRollPatch
        {
            private static bool Prefix(Player __instance) => !__instance.IsSwimming();
        }

        /// <summary>The dive key is also the key for crouching.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
        internal static class NoCrouchPatch
        {
            private static void Prefix(Player __instance, ref bool crouch) => crouch &= !IsOn || !__instance.IsSwimming();
        }
    }
}
