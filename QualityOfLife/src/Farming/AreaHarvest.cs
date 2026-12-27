using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Farming
{
    /// <summary>Shift while picking picks everything of the same type nearby.</summary>
    internal static class AreaHarvest
    {
        private const int MostAtOnce = 100;
        private static bool s_isHarvesting;

        private static bool IsOn => QualityOfLifePlugin.Options.HarvestArea.Value;

        private static void PickAround(Pickable first, Humanoid player)
        {
            Vector3 center = first.transform.position;
            Collider[] colliders = Physics.OverlapSphere(center, QualityOfLifePlugin.Options.HarvestRadius.Value);
            IEnumerable<Pickable> others = colliders.Select(collider => collider.GetComponentInParent<Pickable>())
                .Where(other => other != null && other != first && other.m_itemPrefab == first.m_itemPrefab && other.CanBePicked())
                .Distinct().OrderBy(other => Vector3.Distance(other.transform.position, center)).Take(MostAtOnce);
            foreach (Pickable other in others.ToList())
            {
                other.Interact(player, false, false);
            }
        }

        [HarmonyPatch(typeof(Pickable), nameof(Pickable.Interact))]
        internal static class PickPatch
        {
            private static void Postfix(Pickable __instance, Humanoid character, bool repeat, bool alt)
            {
                if (!IsOn || s_isHarvesting || repeat || !alt || character != Player.m_localPlayer)
                {
                    return;
                }

                s_isHarvesting = true;
                try
                {
                    PickAround(__instance, character);
                }
                finally
                {
                    s_isHarvesting = false;
                }
            }
        }

        [HarmonyPatch(typeof(Pickable), nameof(Pickable.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(ref string __result)
            {
                if (IsOn && __result.Length > 0)
                {
                    __result += Localization.instance.Localize("\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] $inventory_pickup (all nearby)");
                }
            }
        }
    }
}
