using HarmonyLib;

namespace RyfylkiQualityOfLife.Stations
{
    internal static class StationPatches
    {
        /// <summary>The game repairs one item per click. The limit is only there so it can never run forever.</summary>
        [HarmonyPatch(typeof(InventoryGui), "OnRepairPressed")]
        internal static class RepairAllPatch
        {
            private const int MostRepairs = 200;

            private static void Prefix(InventoryGui __instance, out bool __state)
            {
                __state = QualityOfLifePlugin.Options.RepairAll.Value && GameAccess.HasRepairableItems(__instance);
                for (int i = 0; i < MostRepairs && __state && GameAccess.HasRepairableItems(__instance); i++)
                {
                    GameAccess.RepairOneItem(__instance);
                }
            }

            /// <summary>The game has just said that there is nothing left to repair.</summary>
            private static void Postfix(bool __state)
            {
                if (__state)
                {
                    Player.m_localPlayer.Message(MessageHud.MessageType.Center, "Everything is repaired");
                }
            }
        }

        [HarmonyPatch(typeof(CraftingStation), "Start")]
        internal static class RangePatch
        {
            private static void Prefix(CraftingStation __instance)
            {
                if (QualityOfLifePlugin.Options.StationRange.Value)
                {
                    float factor = QualityOfLifePlugin.Options.StationRangeFactor.Value;
                    __instance.m_rangeBuild *= factor;
                    __instance.m_extraRangePerLevel *= factor;
                }
            }
        }

        /// <summary>Also runs for the upgrade in the player's hand, which decides whether it may be placed.</summary>
        [HarmonyPatch(typeof(StationExtension), "Awake")]
        internal static class UpgradeDistancePatch
        {
            private static void Prefix(StationExtension __instance)
            {
                if (QualityOfLifePlugin.Options.UpgradeDistance.Value)
                {
                    __instance.m_maxStationDistance *= QualityOfLifePlugin.Options.UpgradeDistanceFactor.Value;
                }
            }
        }
    }
}
