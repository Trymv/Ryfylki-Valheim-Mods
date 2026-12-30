using HarmonyLib;
using RyfylkiUI.Slots;

namespace RyfylkiUI.Sheet
{
    /// <summary>Keeps the bar above the items and the character window beside them up to date while the inventory is open.</summary>
    internal static class InventoryPatches
    {
        [HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
        internal static class GridPatch
        {
            private static void Postfix(InventoryGrid __instance)
            {
                if (Player.m_localPlayer == null || __instance.GetInventory() != Player.m_localPlayer.GetInventory() || OldQualityOfLife.IsInstalled)
                {
                    return;
                }

                EquipmentPanel.Show(__instance);
                AttributePanel.Show(InventoryGui.instance, Player.m_localPlayer);
                PanelPlaces.Arrange(InventoryGui.instance);
                InventoryBar.Show(InventoryGui.instance);
                SearchField.ShowMatches(__instance);
            }
        }

        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.SetInventorySize))]
        internal static class SizePatch
        {
            private static void Postfix(InventoryGui __instance) => InventoryBar.AfterResize(__instance);
        }

        /// <summary>The game shows the hammer and the plates behind it again in every frame.</summary>
        [HarmonyPatch(typeof(InventoryGui), "UpdateRepair")]
        internal static class RepairPatch
        {
            private static void Postfix(InventoryGui __instance) => RepairPlace.Update(__instance);
        }

        /// <summary>A forgotten search must not dim items the next time.</summary>
        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
        internal static class ShowPatch
        {
            private static void Prefix() => SearchField.Forget();
        }
    }
}
