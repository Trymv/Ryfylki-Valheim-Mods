using System;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// Lets the player walk evenly up and down stairs and ladder stairs. In the game they push against each step, and
    /// slide down what is steeper than 38 degrees.
    /// </summary>
    internal static class StairWalking
    {
        private const float ProbeHeight = 1.3f;
        private const float ProbeDepth = 1f;
        private const float SmallestStep = 0.04f;
        private const float FastestVertical = 6f;
        private const float JumpSpeed = 6.5f;
        private const float FastestRiseInGame = 3f;
        private const float SpeedAfterClimb = 0.5f;
        private static readonly float[] s_probeDistances = { 0.35f, 0.6f };

        private static int s_mask;
        private static bool s_wasClimbing;

        private static int Mask => s_mask != 0 ? s_mask : s_mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");

        private static bool IsUsedBy(Character character) => character == Player.m_localPlayer && QualityOfLifePlugin.Options.EasyStairs.Value;

        /// <summary>Null when the collider is not part of stairs or a ladder.</summary>
        public static Piece StairsOf(Collider collider)
        {
            Piece piece = collider == null ? null : collider.GetComponentInParent<Piece>();
            return piece != null && (HasWord(piece.name, "stair") || HasWord(piece.name, "ladder")) ? piece : null;
        }

        private static bool IsStairs(Collider collider) => StairsOf(collider) != null;

        /// <summary>Spiral stairs and similar. <see cref="RampWalking"/> takes care of all others.</summary>
        private static bool IsUnevenStairs(Collider collider) => IsStairs(collider) && RampWalking.RampOf(collider) == null;

        private static bool HasWord(string name, string word) => name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>How much the stairs rise or fall for each metre ahead. False when there are none.</summary>
        private static bool TryFindSlope(Player player, Vector3 direction, out float slope)
        {
            slope = 0f;
            Vector3 feet = player.transform.position;
            bool isFound = false;
            foreach (float distance in s_probeDistances)
            {
                Vector3 start = feet + (direction * distance) + (Vector3.up * ProbeHeight);
                if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, ProbeHeight + ProbeDepth, Mask, QueryTriggerInteraction.Ignore) && IsUnevenStairs(hit.collider))
                {
                    float rise = hit.point.y - feet.y;
                    slope = !isFound || rise / distance > slope ? rise / distance : slope;
                    isFound = true;
                }
            }

            return isFound;
        }

        private static void Follow(Player player, float slope)
        {
            Rigidbody body = GameAccess.Body(player);
            Vector3 velocity = body.linearVelocity;
            Vector3 wanted = GameAccess.CurrentVelocity(player);
            float speed = new Vector2(wanted.x, wanted.z).magnitude;
            float vertical = Mathf.Clamp(speed * slope, -FastestVertical, FastestVertical);
            velocity.y = slope > 0f ? Mathf.Max(velocity.y, vertical) : Mathf.Min(velocity.y, vertical);

            // The game never lets the player rise faster than 3 and has already ordered the difference.
            velocity.y += Mathf.Max(0f, body.linearVelocity.y - FastestRiseInGame);
            body.linearVelocity = velocity;

            // Lifted from step to step, the player would count as falling and could not steer.
            GameAccess.TimeSinceGround(player) = 0f;
            GameAccess.GroundNormal(player) = Vector3.up;
            GameAccess.HighestAltitude(player) = player.transform.position.y;
        }

        /// <summary>Otherwise the speed of the last step would throw the player into the air.</summary>
        private static void EndClimb(Player player)
        {
            Rigidbody body = GameAccess.Body(player);
            Vector3 velocity = body.linearVelocity;
            velocity.y = Mathf.Min(velocity.y, SpeedAfterClimb);
            body.linearVelocity = velocity;
        }

        [HarmonyPatch(typeof(Character), "UpdateWalking")]
        internal static class WalkPatch
        {
            private static void Prefix(Character __instance)
            {
                if (IsUsedBy(__instance))
                {
                    RampWalking.Prepare((Player)__instance);
                }
            }

            private static void Postfix(Character __instance, float dt)
            {
                if (!IsUsedBy(__instance))
                {
                    return;
                }

                Player player = (Player)__instance;
                if (RampWalking.TryWalk(player, dt))
                {
                    s_wasClimbing = false;
                    return;
                }

                Vector3 direction = player.GetMoveDir();
                direction.y = 0f;
                bool isJumping = GameAccess.Body(player).linearVelocity.y > JumpSpeed;
                bool canFollow = direction.magnitude > 0.1f && player.IsOnGround() && !player.IsAttached() && !player.InDodge() && !isJumping;
                float slope = 0f;
                bool isOnStairs = canFollow && TryFindSlope(player, direction.normalized, out slope) && Mathf.Abs(slope) > SmallestStep;
                if (isOnStairs)
                {
                    Follow(player, slope);
                }
                else if (s_wasClimbing && !isJumping)
                {
                    EndClimb(player);
                }

                s_wasClimbing = isOnStairs && slope > 0f;
            }
        }

        /// <summary>Many stairs have hidden places that make the player jump up to the next step, which stops an even walk.</summary>
        [HarmonyPatch(typeof(AutoJumpLedge), "OnTriggerStay")]
        internal static class NoJumpPatch
        {
            private static bool Prefix(AutoJumpLedge __instance, Collider collider)
            {
                Player player = Player.m_localPlayer;
                bool isPlayer = player != null && collider == GameAccess.Capsule(player);
                return !isPlayer || !IsUsedBy(player) || !IsStairs(__instance.GetComponent<Collider>());
            }
        }

        [HarmonyPatch(typeof(Character), "ApplySlide")]
        internal static class NoSlidePatch
        {
            private static bool Prefix(Character __instance, ref float ___m_slippage)
            {
                if (!IsUsedBy(__instance) || !IsStairs(__instance.GetLastGroundCollider()))
                {
                    return true;
                }

                ___m_slippage = 0f;
                return false;
            }
        }
    }
}
