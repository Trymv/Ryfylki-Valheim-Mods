using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>Small changes to buildings, buffs and mist.</summary>
    internal static class WorldPatches
    {
        [HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
        internal static class SmallIconsPatch
        {
            private static void Postfix(Hud __instance)
            {
                float size = QualityOfLifePlugin.Options.SmallIcons.Value ? QualityOfLifePlugin.Options.IconSize.Value : 1f;
                __instance.m_statusEffectListRoot.localScale = new Vector3(size, size, 1f);
            }
        }

        /// <summary>Damage comes when this timer has run for a minute. Wet buildings still look wet.</summary>
        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.UpdateWear))]
        internal static class NoWeatherDamagePatch
        {
            private static void Prefix(float time, ref float ___m_rainTimer)
            {
                if (QualityOfLifePlugin.Options.NoWeatherDamage.Value)
                {
                    ___m_rainTimer = time;
                }
            }
        }

        [HarmonyPatch(typeof(Location), nameof(Location.IsInside))]
        internal static class BuildAtSpawnPatch
        {
            private const string SpawnLocation = "StartTemple";

            private static void Postfix(Location __instance, bool buildCheck, ref bool __result)
            {
                if (__result && buildCheck && QualityOfLifePlugin.Options.BuildAtSpawn.Value && __instance.name.StartsWith(SpawnLocation))
                {
                    __result = false;
                }
            }
        }

        [HarmonyPatch(typeof(Piece), nameof(Piece.GetAllComfortPiecesInRadius))]
        internal static class ComfortRangePatch
        {
            private static void Prefix(ref float radius)
            {
                if (QualityOfLifePlugin.Options.ComfortRange.Value)
                {
                    radius *= QualityOfLifePlugin.Options.ComfortRangeFactor.Value;
                }
            }
        }

        [HarmonyPatch(typeof(Demister), "Awake")]
        internal static class MistRangePatch
        {
            private static void Postfix(Demister __instance)
            {
                if (QualityOfLifePlugin.Options.MistRange.Value && __instance.m_forceField != null)
                {
                    __instance.m_forceField.endRange *= QualityOfLifePlugin.Options.MistRangeFactor.Value;
                }
            }
        }

        /// <summary>By a fire and dry is enough. The game also asks for a roof or a seat, and takes longer.</summary>
        [HarmonyPatch(typeof(Player), "UpdateEnvStatusEffects")]
        internal static class QuickRestPatch
        {
            private static float s_restingSeconds;

            private static void Postfix(Player __instance, float dt)
            {
                if (__instance != Player.m_localPlayer || !QualityOfLifePlugin.Options.QuickRest.Value)
                {
                    return;
                }

                SEMan effects = __instance.GetSEMan();
                bool canRest = effects.HaveStatusEffect(SEMan.s_statusEffectCampFire) && !effects.HaveStatusEffect(SEMan.s_statusEffectWet)
                    && !effects.HaveStatusEffect(SEMan.s_statusEffectBurning) && !__instance.IsSensed();
                s_restingSeconds = canRest ? s_restingSeconds + dt : 0f;
                if (s_restingSeconds >= QualityOfLifePlugin.Options.RestDelay.Value)
                {
                    effects.AddStatusEffect(SEMan.s_statusEffectRested, true);
                }
            }
        }
    }
}
