using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>Moves the player through solid things, while the game's own walking and falling waits.</summary>
    internal static class BodyControl
    {
        public static void Take(Player player) => GameAccess.Capsule(player).excludeLayers = ClimbSpace.SolidLayers;

        public static void Release(Player player, Vector3 velocity)
        {
            GameAccess.Capsule(player).excludeLayers = 0;
            GameAccess.Body(player).linearVelocity = velocity;
            GameAccess.CurrentVelocity(player) = velocity;
            StandUpright(player);
        }

        /// <summary>The game only turns players around the upright axis, so it would keep the lean of a ladder.</summary>
        private static void StandUpright(Player player)
        {
            Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.001f)
            {
                player.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            }
        }

        public static void MoveTowards(Player player, Vector3 place, float speed, float deltaTime)
        {
            Rigidbody body = GameAccess.Body(player);
            body.linearVelocity = Vector3.ClampMagnitude((place - body.position) / deltaTime, speed);
            body.angularVelocity = Vector3.zero;
        }

        /// <summary>The game would otherwise show falling, and count the height for damage.</summary>
        public static void StandStill(Player player)
        {
            GameAccess.TimeSinceGround(player) = 0f;
            GameAccess.HighestAltitude(player) = player.transform.position.y;
            GameAccess.CurrentVelocity(player) = Vector3.zero;
            GameAccess.UpdateEyeRotation(player);
            ZSyncAnimation animation = player.GetZAnim();
            animation.SetFloat("forward_speed", 0f);
            animation.SetFloat("sideway_speed", 0f);
            animation.SetFloat("turn_speed", 0f);
            animation.SetBool("falling", false);
            animation.SetBool("inWater", false);
            animation.SetBool("onGround", true);
        }
    }
}
