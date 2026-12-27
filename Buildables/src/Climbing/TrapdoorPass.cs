using System;
using System.Linq;
using HarmonyLib;
using RyfylkiBuildables.Common;
using RyfylkiBuildables.Pieces;
using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>
    /// Ctrl + E drops the player through a trapdoor. The player is wider than the opening, so the mod moves them until the head is
    /// below the frame, and the game takes over from there.
    /// </summary>
    internal static class TrapdoorPass
    {
        private const float LongestWait = 1.5f;
        private const float LongestPass = 4f;
        private const float SidewaysSpeed = 4f;
        private const float Gravity = 9.81f;
        private const float BodyHeight = 1.9f;
        private const float FrameDepth = 0.12f;
        private const float DeepestFloor = 50f;
        private const float SmallestRoom = 1.6f;
        private const float CloseEnough = 0.05f;

        /// <summary>The feet may be this much below the top of the trapdoor and still count as above it.</summary>
        private const float FeetBelowFloor = 0.4f;

        private const float LongestReach = 3f;

        private static TrapdoorLid s_trapdoor;
        private static float s_seconds;
        private static float s_fallSpeed;
        private static float? s_floor;
        private static bool s_isOverOpening;

        public static bool IsPassing { get; private set; }

        public static bool IsKeyHeld
        {
            get
            {
                try
                {
                    return ZInput.GetKey(BuildablesPlugin.Options.PassKey.Value, false);
                }
                catch (Exception)
                {
                    // The input system of the game does not know every key.
                    return false;
                }
            }
        }

        public static bool IsPassingBy(Character character) => IsPassing && character == Player.m_localPlayer;

        /// <summary>True when the player looks at a trapdoor and stands above it, close enough to go through.</summary>
        public static bool CanPassHovered(Player player) => CanPass(player, FindTrapdoor(GameAccess.Hovering(player)));

        public static void Stop()
        {
            if (IsPassing)
            {
                IsPassing = false;
                s_trapdoor = null;
                if (Player.m_localPlayer != null)
                {
                    BodyControl.Release(Player.m_localPlayer, Vector3.down * s_fallSpeed);
                }
            }
        }

        /// <summary>Called in every physics step instead of the game's own movement.</summary>
        public static void Move(Player player, float deltaTime)
        {
            s_seconds += deltaTime;
            bool isPossible = !player.IsDead() && !player.IsTeleporting() && !player.IsDebugFlying() && !GameAccess.IsAttached(player);
            if (s_trapdoor == null || !isPossible || s_seconds > LongestPass)
            {
                Stop();
                return;
            }

            BodyControl.StandStill(player);
            if (!s_isOverOpening)
            {
                MoveOverOpening(player, deltaTime);
            }
            else
            {
                Fall(player, deltaTime);
            }
        }

        private static TrapdoorLid FindTrapdoor(GameObject thing) => thing == null ? null : thing.GetComponentInParent<TrapdoorLid>();

        private static bool CanPass(Player player, TrapdoorLid trapdoor)
        {
            if (trapdoor == null || IsPassing || Climber.IsClimbing || player.IsAttached())
            {
                return false;
            }

            Vector3 distance = player.transform.position - TopOf(trapdoor);
            bool isAbove = distance.y > -FeetBelowFloor && distance.y < LongestReach;
            return isAbove && new Vector2(distance.x, distance.z).magnitude < LongestReach;
        }

        private static Vector3 TopOf(TrapdoorLid trapdoor) => trapdoor.transform.position + (Vector3.up * TrapdoorModel.FloorHeight);

        private static void Start(Player player, TrapdoorLid trapdoor)
        {
            s_floor = FindFloorBelow(trapdoor);
            if (s_floor != null && TopOf(trapdoor).y - s_floor.Value < SmallestRoom)
            {
                player.Message(MessageHud.MessageType.Center, "There is not enough room below");
                return;
            }

            if (!trapdoor.IsOpen)
            {
                trapdoor.GetComponent<Door>().Interact(player, false, false);
            }

            s_trapdoor = trapdoor;
            s_seconds = 0f;
            s_fallSpeed = 0f;
            s_isOverOpening = false;
            IsPassing = true;

            // Pressing Ctrl may have started crouching before the player looked at the trapdoor.
            GameAccess.IsCrouchToggled(player) = false;
            BodyControl.Take(player);
        }

        /// <returns>The height of the first solid thing under the opening, or null when it is very far down.</returns>
        private static float? FindFloorBelow(TrapdoorLid trapdoor)
        {
            RaycastHit[] hits = Physics.RaycastAll(TopOf(trapdoor), Vector3.down, DeepestFloor, ClimbSpace.SolidLayers, QueryTriggerInteraction.Ignore);
            return hits.Where(hit => FindTrapdoor(hit.collider.gameObject) != trapdoor).OrderBy(hit => hit.distance).Select(hit => (float?)hit.point.y).FirstOrDefault();
        }

        /// <summary>Waits beside the opening until the lid is out of the way.</summary>
        private static void MoveOverOpening(Player player, float deltaTime)
        {
            Vector3 position = GameAccess.Body(player).position;
            if (!s_trapdoor.IsRoomToPass)
            {
                BodyControl.MoveTowards(player, position, SidewaysSpeed, deltaTime);
                if (s_seconds > LongestWait)
                {
                    Stop();
                }

                return;
            }

            Vector3 top = TopOf(s_trapdoor);
            Vector3 above = new Vector3(top.x, Mathf.Max(position.y, top.y), top.z);
            s_isOverOpening = Vector3.Distance(position, above) < CloseEnough;
            BodyControl.MoveTowards(player, above, SidewaysSpeed, deltaTime);
        }

        private static void Fall(Player player, float deltaTime)
        {
            Vector3 position = GameAccess.Body(player).position;
            s_fallSpeed += Gravity * deltaTime;
            if (s_floor != null && position.y - (s_fallSpeed * deltaTime) <= s_floor.Value)
            {
                Vector3 floor = new Vector3(position.x, s_floor.Value, position.z);
                GameAccess.Body(player).position = floor;
                player.transform.position = floor;
                s_fallSpeed = 0f;
                Stop();
                return;
            }

            GameAccess.Body(player).linearVelocity = Vector3.down * s_fallSpeed;
            if (position.y < TopOf(s_trapdoor).y - FrameDepth - BodyHeight)
            {
                Stop();
            }
        }

        [HarmonyPatch(typeof(Player), "Interact")]
        private static class PassWithUseKeyPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Player __instance, GameObject go, bool hold)
            {
                TrapdoorLid trapdoor = __instance == Player.m_localPlayer ? FindTrapdoor(go) : null;
                if (trapdoor == null || !IsKeyHeld || !CanPass(__instance, trapdoor))
                {
                    return true;
                }

                // Without access the door itself tells the player, and nobody gets through.
                bool hasAccess = PrivateArea.CheckAccess(trapdoor.transform.position, 0f, false);
                if (hasAccess && !hold)
                {
                    Start(__instance, trapdoor);
                }

                return !hasAccess;
            }
        }

        [HarmonyPatch(typeof(Door), nameof(Door.GetHoverText))]
        private static class HoverTextPatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(Door __instance, ref string __result)
            {
                Player player = Player.m_localPlayer;
                if (__result.Length > 0 && player != null && CanPass(player, __instance.GetComponent<TrapdoorLid>()) && PrivateArea.CheckAccess(__instance.transform.position, 0f, false))
                {
                    __result += $"\n[<color=yellow><b>{KeyNames.Of(BuildablesPlugin.Options.PassKey.Value)} + {KeyNames.Of("Use")}</b></color>] Drop through";
                }
            }
        }
    }
}
