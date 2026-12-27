using HarmonyLib;

namespace RyfylkiQualityOfLife.Animals
{
    /// <summary>An animal that has begun to be tamed does not care about players, until one of them hurts it.</summary>
    internal static class CalmTaming
    {
        private const float SecondsAngryAfterHit = 30f;

        private static bool IsCalm(BaseAI animal)
        {
            if (!QualityOfLifePlugin.Options.CalmTaming.Value || !(animal is MonsterAI) || GameAccess.TimeSinceHurt(animal) < SecondsAngryAfterHit)
            {
                return false;
            }

            Tameable taming = animal.GetComponent<Tameable>();
            return taming != null && !taming.IsTamed() && GameAccess.TamingTimeLeft(taming) < taming.m_tamingTime;
        }

        [HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
        internal static class ForgetPlayerPatch
        {
            private static void Prefix(MonsterAI __instance, ref Character ___m_targetCreature)
            {
                if (___m_targetCreature != null && ___m_targetCreature.IsPlayer() && IsCalm(__instance))
                {
                    ___m_targetCreature = null;
                }
            }
        }

        [HarmonyPatch(typeof(BaseAI), "FindEnemy")]
        internal static class IgnorePlayerPatch
        {
            private static void Postfix(BaseAI __instance, ref Character __result)
            {
                if (__result != null && __result.IsPlayer() && IsCalm(__instance))
                {
                    __result = null;
                }
            }
        }

        [HarmonyPatch(typeof(MonsterAI), "SetAlerted")]
        internal static class StayCalmPatch
        {
            private static void Prefix(MonsterAI __instance, ref bool alert) => alert = alert && !IsCalm(__instance);
        }
    }
}
