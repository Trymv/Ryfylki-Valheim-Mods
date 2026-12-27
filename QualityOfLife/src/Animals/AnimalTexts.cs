using System;
using System.Text;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Animals
{
    /// <summary>Taming, food and breeding of the animal that the player looks at.</summary>
    [HarmonyPatch(typeof(Tameable), nameof(Tameable.GetHoverText))]
    internal static class AnimalTexts
    {
        private static void Postfix(Tameable __instance, ref string __result)
        {
            ZDO data = GameAccess.SavedData(__instance);
            if (!QualityOfLifePlugin.Options.AnimalStatus.Value || data == null || __result.Length == 0)
            {
                return;
            }

            StringBuilder text = new StringBuilder(__result);
            if (!__instance.IsTamed())
            {
                AppendTaming(text, __instance);
            }

            double fedFor = __instance.m_fedDuration - SecondsSince(data.GetLong(ZDOVars.s_tameLastFeeding, 0L));
            text.Append(fedFor > 0 ? $"\nHungry again in {TimeText.Format(fedFor)}" : "\n<color=orange>Hungry</color>");
            Procreation breeding = __instance.GetComponent<Procreation>();
            if (breeding != null && __instance.IsTamed())
            {
                AppendBreeding(text, breeding, data);
            }

            __result = text.ToString();
        }

        private static void AppendTaming(StringBuilder text, Tameable animal)
        {
            float timeLeft = GameAccess.TamingTimeLeft(animal);
            if (timeLeft < animal.m_tamingTime)
            {
                text.Append($"\nTame in {TimeText.Format(timeLeft)} while fed and calm");
            }
        }

        private static void AppendBreeding(StringBuilder text, Procreation breeding, ZDO data)
        {
            long pregnantSince = data.GetLong(ZDOVars.s_pregnant, 0L);
            text.Append(pregnantSince != 0L
                ? $"\nPregnant, {TimeText.Format(breeding.m_pregnancyDuration - SecondsSince(pregnantSince))} left"
                : $"\nLove: {breeding.GetLovePoints()} of {breeding.m_requiredLovePoints}");
            int nearby = PenSpace.CountNearby(breeding);
            string full = nearby >= breeding.m_maxCreatures ? " <color=orange>(full, no more young)</color>" : string.Empty;
            text.Append($"\nAnimals within {breeding.m_totalCheckRange:0} m: {nearby} of {breeding.m_maxCreatures}{full}");
        }

        private static double SecondsSince(long ticks) => (ZNet.instance.GetTime() - new DateTime(ticks)).TotalSeconds;
    }
}
