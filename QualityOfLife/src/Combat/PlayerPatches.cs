using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>Food and skills.</summary>
    internal static class PlayerPatches
    {
        /// <summary>The game makes food weaker with time through this one calculation.</summary>
        [HarmonyPatch(typeof(Player), "UpdateFood")]
        internal static class FreshFoodPatch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                MethodInfo normal = AccessTools.Method(typeof(Mathf), nameof(Mathf.Pow));
                MethodInfo replacement = AccessTools.Method(typeof(FreshFoodPatch), nameof(FoodStrength));
                return Transpilers.MethodReplacer(instructions, normal, replacement);
            }

            private static float FoodStrength(float timeLeft, float power)
            {
                return QualityOfLifePlugin.Options.FreshFood.Value && timeLeft > 0f ? 1f : Mathf.Pow(timeLeft, power);
            }
        }

        [HarmonyPatch(typeof(Skills), nameof(Skills.LowerAllSkills))]
        internal static class KeepLevelsPatch
        {
            private static bool Prefix(Skills __instance)
            {
                if (!QualityOfLifePlugin.Options.KeepLevels.Value)
                {
                    return true;
                }

                foreach (Skills.Skill skill in __instance.GetSkillList())
                {
                    skill.m_accumulator = 0f;
                }

                Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, "You kept your skill levels, but lost the progress to the next ones");
                return false;
            }
        }

        [HarmonyPatch(typeof(Skills), nameof(Skills.RaiseSkill))]
        internal static class SkillGainPatch
        {
            private static void Prefix(Skills.SkillType skillType, ref float factor)
            {
                QualityOptions options = QualityOfLifePlugin.Options;
                if (options.SkillGain.Value)
                {
                    factor *= GainOf(skillType, options);
                }
            }

            private static float GainOf(Skills.SkillType skill, QualityOptions options)
            {
                switch (skill)
                {
                    case Skills.SkillType.Swim:
                        return options.SwimGain.Value;
                    case Skills.SkillType.Sneak:
                        return options.SneakGain.Value;
                    default:
                        return 1f;
                }
            }
        }
    }
}
