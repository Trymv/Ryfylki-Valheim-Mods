using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>
    /// Axes and pickaxes hit the spot below the mark on the screen, when it is within reach and not a creature. The game
    /// swings them in an arc in front of the player and takes what the arc meets first.
    /// </summary>
    [HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
    internal static class ToolAim
    {
        private const float ExtraReach = 1f;
        private const float Overshoot = 0.2f;
        private const float EnemyDistance = 5f;
        private static Vector3? s_spot;

        internal struct Swing
        {
            public float Angle;
            public float Range;
        }

        public static bool TryFindDirection(Attack attack, Transform originJoint, out Vector3 direction)
        {
            direction = s_spot.HasValue ? (s_spot.Value - StartOf(attack, originJoint.position)).normalized : Vector3.zero;
            return s_spot.HasValue;
        }

        private static Vector3 StartOf(Attack attack, Vector3 origin)
        {
            return origin + (Vector3.up * attack.m_attackHeight) + (GameAccess.Attacker(attack).transform.right * attack.m_attackOffset);
        }

        private static bool IsTool(ItemDrop.ItemData weapon) => weapon != null && (weapon.m_shared.m_damages.m_chop > 0f || weapon.m_shared.m_damages.m_pickaxe > 0f);

        /// <summary>One exact hit would be a bad exchange for the wide swing of an axe in a fight.</summary>
        private static bool IsFighting(Player player)
        {
            return Character.GetAllCharacters().Exists(other => other != player && Vector3.Distance(other.transform.position, player.transform.position) < EnemyDistance && BaseAI.IsEnemy(player, other));
        }

        private static bool IsInFront(Player player, Vector3 spot) => Vector3.Dot(spot - player.transform.position, player.transform.forward) > 0f;

        private static void Prefix(Attack __instance, ItemDrop.ItemData ___m_weapon, out Swing __state)
        {
            __state = new Swing { Angle = __instance.m_attackAngle, Range = __instance.m_attackRange };
            s_spot = null;
            Player player = GameAccess.Attacker(__instance) as Player;
            bool canAim = QualityOfLifePlugin.Options.ToolAim.Value && player != null && player == Player.m_localPlayer && IsTool(___m_weapon) && !IsFighting(player);
            if (!canAim || !Aim.TryFindHit(player, out RaycastHit hit) || hit.collider.GetComponentInParent<Character>() != null || !IsInFront(player, hit.point))
            {
                return;
            }

            float distance = Vector3.Distance(StartOf(__instance, GameAccess.AttackOrigin(__instance).position), hit.point);
            if (distance <= __instance.m_attackRange + ExtraReach)
            {
                s_spot = hit.point;
                __instance.m_attackAngle = 0f;
                __instance.m_attackRange = Mathf.Max(__instance.m_attackRange, distance + Overshoot);
            }
        }

        private static void Finalizer(Attack __instance, Swing __state)
        {
            s_spot = null;
            __instance.m_attackAngle = __state.Angle;
            __instance.m_attackRange = __state.Range;
        }
    }
}
