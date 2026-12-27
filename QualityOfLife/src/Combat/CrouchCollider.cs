using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>The game only changes the animation when the player crouches, not the space that they need.</summary>
    internal static class CrouchCollider
    {
        private const float Margin = 0.05f;
        private static CapsuleCollider s_capsule;
        private static float s_normalHeight;
        private static Vector3 s_normalCenter;
        private static bool s_isLow;

        public static void Update(Player player)
        {
            CapsuleCollider capsule = GameAccess.Capsule(player);
            if (capsule != s_capsule)
            {
                s_capsule = capsule;
                s_normalHeight = capsule.height;
                s_normalCenter = capsule.center;
                s_isLow = false;
            }

            bool isLowWanted = QualityOfLifePlugin.Options.LowCrouch.Value && player.IsCrouching();
            if (isLowWanted || (s_isLow && !HasRoomAbove(player)))
            {
                SetHeight(s_normalHeight * QualityOfLifePlugin.Options.CrouchHeight.Value);
                s_isLow = true;
            }
            else if (s_isLow)
            {
                SetHeight(s_normalHeight);
                s_isLow = false;
            }
        }

        /// <summary>The feet stay where they are.</summary>
        private static void SetHeight(float height)
        {
            s_capsule.height = height;
            s_capsule.center = s_normalCenter + (Vector3.down * ((s_normalHeight - height) * 0.5f));
        }

        /// <summary>Standing up inside a low ceiling would push the player through it.</summary>
        private static bool HasRoomAbove(Player player)
        {
            float radius = s_capsule.radius - Margin;
            Vector3 start = player.transform.position + (Vector3.up * (radius + Margin));
            float distance = s_normalHeight - (2f * radius) - Margin;
            return !Physics.SphereCast(start, radius, Vector3.up, out RaycastHit _, distance, LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain"));
        }
    }
}
