using System;
using System.Collections.Generic;

namespace RyfylkiUI.Display
{
    /// <summary>Which effects are good for you and which are bad. The game itself does not tell.</summary>
    internal static class EffectKinds
    {
        private const string BossPowerPrefix = "GP_";

        private static readonly HashSet<string> s_badEffects = new HashSet<string>
        {
            "Lightning", "Smoked", "Frost", "Freezing", "Burning", "Harpooned", "Slimed", "Tared", "Encumbered", "Puke", "Wet", "Cold", "Poison", "Spirit",
            "Immobilized", "ImmobilizedLong", "ImmobilizedAshlands"
        };

        private static readonly Dictionary<int, bool> s_known = new Dictionary<int, bool>();

        public static bool IsBad(StatusEffect effect)
        {
            int hash = effect.NameHash();
            if (!s_known.TryGetValue(hash, out bool isBad))
            {
                string name = effect.name.Replace("(Clone)", string.Empty).Trim();
                isBad = s_badEffects.Contains(name) || (!name.StartsWith(BossPowerPrefix, StringComparison.Ordinal) && effect is SE_Stats stats && CountGoodSides(stats) < 0);
                s_known[hash] = isBad;
            }

            return isBad;
        }

        /// <summary>For effects from other mods: one point for each side that helps, and one less for each that does not.</summary>
        private static int CountGoodSides(SE_Stats stats)
        {
            float[] sides =
            {
                stats.m_healthPerTick, stats.m_healthOverTime, stats.m_healthUpFront, stats.m_staminaOverTime, stats.m_staminaUpFront, stats.m_eitrOverTime, stats.m_eitrUpFront,
                stats.m_healthRegenMultiplier - 1f, stats.m_staminaRegenMultiplier - 1f, stats.m_eitrRegenMultiplier - 1f, stats.m_speedModifier, stats.m_swimSpeedModifier,
                stats.m_addArmor, stats.m_armorMultiplier, stats.m_addMaxCarryWeight, stats.m_damageModifier - 1f, stats.m_skillLevelModifier, stats.m_raiseSkillModifier,
                -stats.m_staminaDrainPerSec, -stats.m_runStaminaDrainModifier, -stats.m_jumpStaminaUseModifier, -stats.m_attackStaminaUseModifier
            };
            int points = 0;
            foreach (float side in sides)
            {
                points += side > 0f ? 1 : 0;
                points -= side < 0f ? 1 : 0;
            }

            return points;
        }
    }
}
