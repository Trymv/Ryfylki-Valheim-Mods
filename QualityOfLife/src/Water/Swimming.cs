using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>Equipment and stamina while swimming.</summary>
    internal static class Swimming
    {
        private const float DrainAtFullSkill = 0.8f;
        private const float LongAgo = 999f;

        /// <summary>
        /// The game hides and refuses equipment while the player swims. In these methods it sees a player who left the water
        /// long ago. The timer is changed and not the method IsSwimming, which is so short that the game may have built it
        /// into the methods that use it.
        /// </summary>
        [HarmonyPatch]
        internal static class EquipmentPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Humanoid), "UpdateEquipment");
                yield return AccessTools.Method(typeof(Humanoid), nameof(Humanoid.EquipItem));
                yield return AccessTools.Method(typeof(Player), "Update");
            }

            private static void Prefix(Humanoid __instance, out float? __state)
            {
                bool isUsed = __instance == Player.m_localPlayer && QualityOfLifePlugin.Options.SwimWithTools.Value;
                __state = isUsed ? GameAccess.TimeSinceSwimming(__instance) : (float?)null;
                if (isUsed)
                {
                    GameAccess.TimeSinceSwimming(__instance) = LongAgo;
                }
            }

            private static void Finalizer(Humanoid __instance, float? __state)
            {
                if (__state.HasValue)
                {
                    GameAccess.TimeSinceSwimming(__instance) = __state.Value;
                }
            }
        }

        [HarmonyPatch(typeof(Humanoid), "UpdateEquipment")]
        internal static class EquipAgainPatch
        {
            private static bool s_isPutAwayBySwimming;

            private static void Postfix(Humanoid __instance)
            {
                if (__instance != Player.m_localPlayer || !QualityOfLifePlugin.Options.EquipAfterSwim.Value || QualityOfLifePlugin.Options.SwimWithTools.Value)
                {
                    return;
                }

                bool isInWater = __instance.IsSwimming() && !__instance.IsOnGround();
                bool hasHiddenItems = GameAccess.HiddenLeftItem(__instance) != null || GameAccess.HiddenRightItem(__instance) != null;
                if (isInWater)
                {
                    s_isPutAwayBySwimming = hasHiddenItems;
                }
                else if (s_isPutAwayBySwimming && !__instance.IsSwimming())
                {
                    s_isPutAwayBySwimming = false;
                    GameAccess.ShowHandItems(__instance, false, true);
                }
            }
        }

        private static bool IsFast(Character swimmer)
        {
            return QualityOfLifePlugin.Options.FastSwimming.Value && swimmer == Player.m_localPlayer && GameAccess.IsRunKeyUsed(swimmer) && swimmer.HaveStamina();
        }

        [HarmonyPatch(typeof(Character), "UpdateSwimming")]
        internal static class SpeedPatch
        {
            private static void Prefix(Character __instance, out float __state)
            {
                __state = __instance.m_swimSpeed;
                __instance.m_swimSpeed *= IsFast(__instance) ? QualityOfLifePlugin.Options.FastSwimmingSpeed.Value : 1f;
            }

            private static void Finalizer(Character __instance, float __state) => __instance.m_swimSpeed = __state;
        }

        [HarmonyPatch(typeof(Player), "OnSwimming")]
        internal static class StaminaPatch
        {
            internal struct Drain
            {
                public float AtLeastSkill;
                public float AtFullSkill;
            }

            private static void Prefix(Player __instance, out Drain __state)
            {
                __state = new Drain { AtLeastSkill = __instance.m_swimStaminaDrainMinSkill, AtFullSkill = __instance.m_swimStaminaDrainMaxSkill };
                float factor = IsFast(__instance) ? QualityOfLifePlugin.Options.FastSwimmingStamina.Value : 1f;
                __instance.m_swimStaminaDrainMinSkill *= factor;
                __instance.m_swimStaminaDrainMaxSkill = factor * (QualityOfLifePlugin.Options.SwimStamina.Value ? DrainAtFullSkill : __state.AtFullSkill);
            }

            private static void Finalizer(Player __instance, Drain __state)
            {
                __instance.m_swimStaminaDrainMinSkill = __state.AtLeastSkill;
                __instance.m_swimStaminaDrainMaxSkill = __state.AtFullSkill;
            }
        }
    }
}
