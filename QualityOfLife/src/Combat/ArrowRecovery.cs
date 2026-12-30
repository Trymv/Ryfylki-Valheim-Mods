using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>Some of the arrows and bolts that the player shoots can be picked up again where they hit.</summary>
    [HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
    internal static class ArrowRecovery
    {
        private const float DistanceFromHit = 0.3f;

        private static void Prefix(bool ___m_didHit, out bool __state) => __state = ___m_didHit;

        private static void Postfix(Projectile __instance, Vector3 hitPoint, bool water, bool ___m_didHit, Character ___m_owner, ItemDrop.ItemData ___m_ammo, ItemDrop.ItemData ___m_weapon, bool __state)
        {
            bool isFirstHit = ___m_didHit && !__state;
            if (!isFirstHit || water || !QualityOfLifePlugin.Options.ArrowRecovery.Value || ___m_owner != Player.m_localPlayer || !IsArrow(___m_ammo))
            {
                return;
            }

            if (Random.value < ChanceFor(___m_weapon))
            {
                // Changed before the drop, because the game saves the arrow at once.
                ItemDrop.ItemData arrow = ___m_ammo.Clone();
                arrow.m_equipped = false;
                ItemDrop.DropItem(arrow, 1, hitPoint - (__instance.transform.forward * DistanceFromHit), __instance.transform.rotation);
            }
        }

        private static bool IsArrow(ItemDrop.ItemData ammo) => ammo != null && ammo.m_dropPrefab != null && ammo.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo;

        /// <summary>A weapon that makes several arrows out of one must not give more back than it used.</summary>
        private static float ChanceFor(ItemDrop.ItemData weapon)
        {
            int arrowsPerShot = weapon == null ? 1 : Mathf.Max(1, weapon.m_shared.m_attack.m_projectiles * weapon.m_shared.m_attack.m_projectileBursts);
            return QualityOfLifePlugin.Options.ArrowRecoveryChance.Value / 100f / arrowsPerShot;
        }
    }
}
