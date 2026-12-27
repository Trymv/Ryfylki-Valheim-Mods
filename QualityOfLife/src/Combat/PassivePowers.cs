using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>The chosen boss power always works, as an own effect without an icon. Only for the powers in the list below.</summary>
    internal static class PassivePowers
    {
        private const string Prefix = "RyfylkiPassive_";
        private const string Eikthyr = "GP_Eikthyr";
        private const string Elder = "GP_TheElder";
        private const string Moder = "GP_Moder";
        private const float SecondsBetweenChecks = 0.5f;

        private static readonly string[] s_powers = { Eikthyr, Elder, Moder };
        private static readonly Dictionary<string, StatusEffect> s_effects = new Dictionary<string, StatusEffect>();
        private static Vector3 s_strengths = -Vector3.one;
        private static float s_nextCheck;

        public static void Update(Player player)
        {
            if (Time.time < s_nextCheck)
            {
                return;
            }

            s_nextCheck = Time.time + SecondsBetweenChecks;
            QualityOptions options = QualityOfLifePlugin.Options;
            Vector3 strengths = new Vector3(options.EikthyrStamina.Value, options.ElderDamage.Value, options.ElderHealing.Value);
            if (s_strengths != strengths)
            {
                s_strengths = strengths;
                RemoveAll(player);
            }

            foreach (string power in s_powers)
            {
                bool isWanted = IsChosenPassive(player) && player.GetGuardianPowerName() == power;
                SetActive(player.GetSEMan(), power, isWanted);
            }
        }

        public static bool IsChosenPassive(Player player)
        {
            return player != null && QualityOfLifePlugin.Options.PassivePowers.Value && s_powers.Contains(player.GetGuardianPowerName());
        }

        /// <summary>The passive effect that works now, or null.</summary>
        public static StatusEffect FindActive(SEMan effects)
        {
            return s_powers.Select(power => effects.GetStatusEffect((Prefix + power).GetStableHashCode())).FirstOrDefault(effect => effect != null);
        }

        private static void SetActive(SEMan effects, string power, bool isWanted)
        {
            bool isActive = effects.HaveStatusEffect((Prefix + power).GetStableHashCode());
            if (isActive && !isWanted)
            {
                effects.RemoveStatusEffect((Prefix + power).GetStableHashCode(), true);
            }
            else if (!isActive && isWanted && FindOrMake(power) != null)
            {
                effects.AddStatusEffect(s_effects[power]);
            }
        }

        private static void RemoveAll(Player player)
        {
            foreach (string power in s_powers)
            {
                player.GetSEMan().RemoveStatusEffect((Prefix + power).GetStableHashCode(), true);
            }

            s_effects.Clear();
        }

        private static StatusEffect FindOrMake(string power)
        {
            if (s_effects.TryGetValue(power, out StatusEffect known) && known != null)
            {
                return known;
            }

            SE_Stats original = ObjectDB.instance.GetStatusEffect(power.GetStableHashCode()) as SE_Stats;
            if (original == null)
            {
                return null;
            }

            SE_Stats passive = Object.Instantiate(original);
            passive.name = Prefix + power;
            passive.m_ttl = 0f;
            passive.m_name = original.m_name + " (passive)";
            passive.m_icon = null;
            passive.m_startMessage = string.Empty;
            passive.m_stopMessage = string.Empty;
            passive.m_startEffects = new EffectList();
            passive.m_stopEffects = new EffectList();
            Weaken(power, passive);
            s_effects[power] = passive;
            return passive;
        }

        /// <summary>Moder keeps its full strength.</summary>
        private static void Weaken(string power, SE_Stats effect)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            if (power == Eikthyr)
            {
                SetStamina(effect, options.EikthyrStamina.Value);
            }
            else if (power == Elder)
            {
                SetElder(effect, options.ElderDamage.Value, options.ElderHealing.Value);
            }
        }

        private static void SetStamina(SE_Stats effect, float saved)
        {
            effect.m_runStaminaDrainModifier = Resize(effect.m_runStaminaDrainModifier, saved);
            effect.m_runStaminaUseModifier = Resize(effect.m_runStaminaUseModifier, saved);
            effect.m_jumpStaminaUseModifier = Resize(effect.m_jumpStaminaUseModifier, saved);
            effect.m_swimStaminaUseModifier = Resize(effect.m_swimStaminaUseModifier, saved);
        }

        private static void SetElder(SE_Stats effect, float damage, float healing)
        {
            effect.m_percentigeDamageModifiers.m_chop = Resize(effect.m_percentigeDamageModifiers.m_chop, damage);
            effect.m_percentigeDamageModifiers.m_pickaxe = Resize(effect.m_percentigeDamageModifiers.m_pickaxe, damage);
            effect.m_healthRegenMultiplier = 1f + healing;
        }

        /// <summary>What the power does not change in the game stays unchanged.</summary>
        private static float Resize(float original, float size) => Mathf.Approximately(original, 0f) ? original : Mathf.Sign(original) * size;
    }
}
