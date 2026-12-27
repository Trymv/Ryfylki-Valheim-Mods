using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Animals
{
    /// <summary>Lets more animals of one kind live close together before they stop breeding.</summary>
    [HarmonyPatch(typeof(Procreation), "Awake")]
    internal static class PenSize
    {
        private static void Postfix(Procreation __instance)
        {
            if (QualityOfLifePlugin.Options.LargerPens.Value)
            {
                __instance.m_maxCreatures = Mathf.Max(__instance.m_maxCreatures, QualityOfLifePlugin.Options.AnimalsPerPen.Value);
            }
        }
    }
}
