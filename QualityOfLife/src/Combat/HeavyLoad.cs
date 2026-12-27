using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>
    /// With too much weight the player walks only a little slower and uses no stamina for it. The game itself still stops running,
    /// jumping, rolling and getting stamina back.
    /// </summary>
    internal static class HeavyLoad
    {
        private static bool s_isIgnored;

        private static bool IsUsedFor(Character character)
        {
            return character == Player.m_localPlayer && character != null && QualityOfLifePlugin.Options.WalkOverweight.Value && character.IsEncumbered();
        }

        [HarmonyPatch(typeof(Player), nameof(Player.IsEncumbered))]
        internal static class IgnorePatch
        {
            private static void Postfix(Player __instance, ref bool __result) => __result &= !s_isIgnored || __instance != Player.m_localPlayer;
        }

        /// <summary>These methods make the player slow, or stop them completely without stamina.</summary>
        [HarmonyPatch]
        internal static class WalkPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Character), "UpdateWalking");
                yield return AccessTools.Method(typeof(Player), nameof(Player.CanMove));
            }

            internal struct Before
            {
                public bool IsUsed;
                public bool IsRunning;
                public float Speed;
                public float WalkSpeed;
                public float CrouchSpeed;
            }

            private static void Prefix(Character __instance, ref bool ___m_run, out Before __state)
            {
                __state = new Before { IsUsed = !s_isIgnored && IsUsedFor(__instance) };
                if (!__state.IsUsed)
                {
                    return;
                }

                __state.IsRunning = ___m_run;
                __state.Speed = __instance.m_speed;
                __state.WalkSpeed = __instance.m_walkSpeed;
                __state.CrouchSpeed = __instance.m_crouchSpeed;
                float factor = QualityOfLifePlugin.Options.OverweightSpeed.Value;
                __instance.m_speed *= factor;
                __instance.m_walkSpeed *= factor;
                __instance.m_crouchSpeed *= factor;
                ___m_run = false;
                s_isIgnored = true;
            }

            private static void Finalizer(Character __instance, ref bool ___m_run, Before __state)
            {
                if (__state.IsUsed)
                {
                    ___m_run = __state.IsRunning;
                    __instance.m_speed = __state.Speed;
                    __instance.m_walkSpeed = __state.WalkSpeed;
                    __instance.m_crouchSpeed = __state.CrouchSpeed;
                    s_isIgnored = false;
                }
            }
        }

        [HarmonyPatch(typeof(Player), "UpdateStats", typeof(float))]
        internal static class StaminaPatch
        {
            private static void Prefix(Player __instance, out float __state)
            {
                __state = __instance.m_encumberedStaminaDrain;
                __instance.m_encumberedStaminaDrain = IsUsedFor(__instance) ? 0f : __state;
            }

            private static void Postfix(Player __instance)
            {
                // The icon stays, but the effect behind it may also make the player slower.
                if (IsUsedFor(__instance) && __instance.GetSEMan().GetStatusEffect(SEMan.s_statusEffectEncumbered) is SE_Stats effect && effect.m_speedModifier < 0f)
                {
                    effect.m_speedModifier = 0f;
                }
            }

            private static void Finalizer(Player __instance, float __state) => __instance.m_encumberedStaminaDrain = __state;
        }
    }
}
