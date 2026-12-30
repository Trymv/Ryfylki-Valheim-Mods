using HarmonyLib;
using RyfylkiSettlers.City;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Writes a line in the log for everything that hurts a settler, to find out whether they take too little damage.</summary>
    [HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
    internal static class DamageLog
    {
        private static HitData s_hit;
        private static float s_beforeArmor;
        private static float s_afterArmor;
        private static string s_kinds;

        /// <summary>Changes the hit, and remembers what it was before.</summary>
        public static void ApplyArmor(SettlerBody settler, HitData hit)
        {
            s_hit = hit;
            s_kinds = Describe(hit.m_damage);
            s_beforeArmor = AmountOf(hit.m_damage);
            hit.ApplyArmor(settler.GetBodyArmor());
            s_afterArmor = AmountOf(hit.m_damage);
        }

        private static void Prefix(Character __instance, out float __state) => __state = __instance.GetHealth();

        private static void Postfix(Character __instance, HitData hit, float __state)
        {
            if (!(__instance is SettlerBody settler) || !SettlersPlugin.Options.DamageLog.Value)
            {
                return;
            }

            float lost = __state - settler.GetHealth();
            string health = $"lost {lost:0.0}, health {settler.GetHealth():0}/{settler.GetMaxHealth():0}";
            string who = $"{settler.m_name} ({Cities.FindTown(settler.TableId)?.Record.Find(settler.SettlerId)?.Job})";
            if (hit != s_hit)
            {
                // Fire and poison come in small parts, some time after the hit.
                SettlersPlugin.Log.LogInfo($"Damage: {who} from an effect or the surroundings: {health}, {Describe(hit.m_damage)}");
                return;
            }

            s_hit = null;
            Character attacker = hit.GetAttacker();
            string from = attacker == null ? "nobody" : $"{Utils.GetPrefabName(attacker.gameObject)} level {attacker.GetLevel()}{WeaponOf(attacker)}";
            SettlersPlugin.Log.LogInfo($"Damage: {who} from {from}: {s_beforeArmor:0.0} ({s_kinds}), armour {settler.GetBodyArmor():0.0} leaves {s_afterArmor:0.0}, {health}{(settler.IsStaggering() ? ", staggering" : string.Empty)}. Wears {GearOf(settler)}");
        }

        private static string WeaponOf(Character attacker)
        {
            ItemDrop.ItemData weapon = (attacker as Humanoid)?.GetCurrentWeapon();
            return weapon?.m_dropPrefab == null ? string.Empty : $" with {weapon.m_dropPrefab.name}";
        }

        private static string GearOf(SettlerBody settler)
        {
            string gear = string.Empty;
            foreach (ItemDrop.ItemData item in settler.GetInventory().GetEquippedItems())
            {
                gear += $"{(gear.Length == 0 ? string.Empty : ", ")}{(item.m_dropPrefab == null ? item.m_shared.m_name : item.m_dropPrefab.name)} {item.m_quality}";
            }

            return gear.Length == 0 ? "nothing" : gear;
        }

        /// <summary>Damage to trees and rocks does not hurt anybody.</summary>
        private static float AmountOf(HitData.DamageTypes damage) => damage.GetTotalDamage() - damage.m_chop - damage.m_pickaxe;

        private static string Describe(HitData.DamageTypes damage)
        {
            float hits = damage.m_blunt + damage.m_slash + damage.m_pierce + damage.m_damage;
            float others = Mathf.Max(0f, AmountOf(damage) - hits - damage.m_fire - damage.m_poison);
            return $"hit {hits:0.0}, fire {damage.m_fire:0.0}, poison {damage.m_poison:0.0}, other {others:0.0}";
        }
    }
}
