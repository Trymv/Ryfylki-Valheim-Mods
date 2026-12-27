using HarmonyLib;
using RyfylkiQualityOfLife.Chests;

namespace RyfylkiQualityOfLife.Combat
{
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
    internal static class AutoShield
    {
        private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, bool __result)
        {
            bool isOneHanded = item != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon;
            if (!__result || !isOneHanded || __instance != Player.m_localPlayer || !QualityOfLifePlugin.Options.AutoShield.Value || GameAccess.LeftItem(__instance) != null)
            {
                return;
            }

            ItemDrop.ItemData shield = __instance.GetInventory().GetAllItems().Find(ItemMarks.IsAutoShield);
            if (shield != null)
            {
                __instance.EquipItem(shield);
            }
        }
    }
}
