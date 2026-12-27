using ItemType = ItemDrop.ItemData.ItemType;

namespace RyfylkiQualityOfLife.Chests
{
    internal static class ItemKinds
    {
        public static bool IsArrow(ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemType.Ammo || item.m_shared.m_itemType == ItemType.AmmoNonEquipable;

        public static bool IsFood(ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemType.Consumable && HasFoodValue(item.m_shared);

        public static bool IsPotion(ItemDrop.ItemData item)
        {
            return item.m_shared.m_itemType == ItemType.Consumable && !HasFoodValue(item.m_shared) && item.m_shared.m_consumeStatusEffect != null;
        }

        private static bool HasFoodValue(ItemDrop.ItemData.SharedData shared) => shared.m_food > 0f || shared.m_foodStamina > 0f || shared.m_foodEitr > 0f;
    }
}
