using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>
    /// The game swings most weapons level with the ground. Here they go to the enemy that the player looks at, or up and
    /// down with the look. Players normally look a little down, so small angles count as level.
    /// </summary>
    [HarmonyPatch(typeof(Attack), "GetMeleeAttackDir")]
    internal static class SlopeCombat
    {
        private const float LevelAngle = 15f;
        private const float SteepestAngle = 60f;
        private const float AlreadyFreeAngle = 45f;
        private const float ExtraReach = 2f;

        private static void Postfix(Attack __instance, Transform originJoint, ref Vector3 attackDir)
        {
            Player player = GameAccess.Attacker(__instance) as Player;
            if (player == null || player != Player.m_localPlayer)
            {
                return;
            }

            if (ToolAim.TryFindDirection(__instance, originJoint, out Vector3 toolDirection))
            {
                attackDir = toolDirection;
                return;
            }

            if (!QualityOfLifePlugin.Options.SlopeCombat.Value || __instance.m_maxYAngle >= AlreadyFreeAngle)
            {
                return;
            }

            Vector3 origin = originJoint.position + (Vector3.up * __instance.m_attackHeight);
            float angle = TryFindTarget(player, out Vector3 target) && Vector3.Distance(target, origin) < __instance.m_attackRange + ExtraReach
                ? AngleUp(target - origin)
                : WithoutLevelPart(AngleUp(player.GetLookDir()));
            Vector3 forward = player.transform.forward;
            float radians = Mathf.Clamp(angle, -SteepestAngle, SteepestAngle) * Mathf.Deg2Rad;
            attackDir = (forward * Mathf.Cos(radians)) + (Vector3.up * Mathf.Sin(radians));
        }

        private static float AngleUp(Vector3 direction) => Mathf.Asin(Mathf.Clamp(direction.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;

        private static float WithoutLevelPart(float angle) => Mathf.Sign(angle) * Mathf.Max(0f, Mathf.Abs(angle) - LevelAngle);

        private static bool TryFindTarget(Player player, out Vector3 target)
        {
            bool isFound = Aim.TryFindHit(player, out RaycastHit hit);
            target = isFound ? hit.point : Vector3.zero;
            return isFound && hit.collider.GetComponentInParent<Character>() != null;
        }
    }
}
