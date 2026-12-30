using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>Whom the player of this computer hit, and who hit the player, a moment ago.</summary>
    internal static class LeaderFights
    {
        private const float SecondsToRemember = 30f;

        private static readonly Dictionary<Character, float> s_enemies = new Dictionary<Character, float>();

        public static void Remember(Character enemy)
        {
            if (Companions.All.Count > 0 && enemy != null && !enemy.IsPlayer() && !(enemy is SettlerBody) && enemy.GetFaction() != Character.Faction.TrainingDummy)
            {
                s_enemies[enemy] = Time.time;
            }
        }

        /// <returns>The nearest to the thrall of those within the distance around a place, or null.</returns>
        public static Character FindFor(SettlerMind mind, Vector3 center, float distance)
        {
            foreach (Character gone in s_enemies.Where(known => known.Key == null || known.Key.IsDead() || Time.time - known.Value > SecondsToRemember).Select(known => known.Key).ToList())
            {
                s_enemies.Remove(gone);
            }

            return s_enemies.Keys
                .Where(enemy => BaseAI.IsEnemy(mind.Body, enemy) && Vector3.Distance(enemy.transform.position, center) < distance && mind.Combat.CanReach(enemy))
                .OrderBy(enemy => Vector3.Distance(enemy.transform.position, mind.transform.position))
                .FirstOrDefault();
        }
    }

    /// <summary>Runs on the computer of whoever hits, also for arrows.</summary>
    [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
    internal static class LeaderHitsPatch
    {
        private static void Prefix(Character __instance, HitData hit)
        {
            if (Player.m_localPlayer != null && hit.GetAttacker() == Player.m_localPlayer)
            {
                LeaderFights.Remember(__instance);
            }
        }
    }
}
