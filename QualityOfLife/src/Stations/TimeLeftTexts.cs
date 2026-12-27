using System.Linq;
using System.Text;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>Adds contents and time left to the texts of things that work by themselves.</summary>
    internal static class TimeLeftTexts
    {
        private static bool IsOn => QualityOfLifePlugin.Options.TimeLeft.Value;

        [HarmonyPatch(typeof(Smelter), "OnHoverAddOre")]
        internal static class SmelterPatch
        {
            private static void Postfix(Smelter __instance, ref string __result)
            {
                int count = GameAccess.GetQueueSize(__instance);
                ZDO data = GameAccess.SavedData(__instance);
                if (!IsOn || count == 0 || data == null)
                {
                    return;
                }

                StringBuilder text = new StringBuilder();
                foreach (IGrouping<string, string> ores in Enumerable.Range(0, count).Select(i => data.GetString("item" + i)).GroupBy(name => name))
                {
                    text.Append($"\n{ores.Count()} x {NameOf(ores.Key)}");
                }

                float secondsLeft = (count * __instance.m_secPerProduct) - GameAccess.GetBakeTimer(__instance);
                __result += Localization.instance.Localize(text.ToString()) + $"\nDone in {TimeText.Format(secondsLeft)}";
            }
        }

        [HarmonyPatch(typeof(Fermenter), nameof(Fermenter.GetHoverText))]
        internal static class FermenterPatch
        {
            private static void Postfix(Fermenter __instance, ref string __result)
            {
                double age = IsOn && GameAccess.SavedData(__instance) != null ? GameAccess.FermentingTime(__instance) : -1;
                if (age >= 0 && age < __instance.m_fermentationDuration)
                {
                    __result += $"\nReady in {TimeText.Format(__instance.m_fermentationDuration - age)}";
                }
            }
        }

        [HarmonyPatch(typeof(Beehive), nameof(Beehive.GetHoverText))]
        internal static class BeehivePatch
        {
            private static void Postfix(Beehive __instance, ref string __result)
            {
                ZDO data = GameAccess.SavedData(__instance);
                if (IsOn && data != null)
                {
                    int honey = data.GetInt(ZDOVars.s_level);
                    double secondsLeft = __instance.m_secPerUnit - data.GetFloat(ZDOVars.s_product);
                    __result += honey >= __instance.m_maxHoney ? $"\nFull ({honey}/{__instance.m_maxHoney})" : $"\n{honey}/{__instance.m_maxHoney}, next in {TimeText.Format(secondsLeft)}";
                }
            }
        }

        [HarmonyPatch(typeof(Plant), nameof(Plant.GetHoverText))]
        internal static class PlantPatch
        {
            private static void Postfix(Plant __instance, ref string __result)
            {
                if (IsOn && GameAccess.SavedData(__instance) != null)
                {
                    __result += $"\nGrown in {TimeText.Format(GameAccess.GrowTime(__instance) - GameAccess.PlantAge(__instance))}";
                }
            }
        }

        [HarmonyPatch(typeof(CookingStation), "HoverText")]
        internal static class CookingPatch
        {
            private static void Postfix(CookingStation __instance, ref string __result)
            {
                ZDO data = GameAccess.SavedData(__instance);
                if (!IsOn || data == null)
                {
                    return;
                }

                foreach (int slot in Enumerable.Range(0, __instance.m_slots.Length))
                {
                    string name = data.GetString("slot" + slot);
                    CookingStation.ItemConversion conversion = __instance.m_conversion.Find(candidate => candidate.m_from.name == name);
                    if (name.Length > 0)
                    {
                        __result += $"\n{NameOf(name)}" + (conversion == null ? string.Empty : $": {TimeText.Format(conversion.m_cookTime - data.GetFloat("slot" + slot))}");
                    }
                }
            }
        }

        private static string NameOf(string prefabName)
        {
            ItemDrop item = ObjectDB.instance.GetItemPrefab(prefabName)?.GetComponent<ItemDrop>();
            return item == null ? prefabName : item.m_itemData.m_shared.m_name;
        }
    }
}
