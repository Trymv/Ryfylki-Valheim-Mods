using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.People
{
    internal enum GearPlace
    {
        Head,
        Chest,
        Legs,
        Cape,
        Weapon,
        Shield,
    }

    /// <summary>The weapons and armour of a settler, kept in the record. The body only wears copies.</summary>
    internal static class GearBox
    {
        private const int Width = 8;
        private const int Height = 2;

        /// <returns>Where a settler can wear the item, or null. Weapons that need ammunition or eitr do not work for settlers yet.</returns>
        public static GearPlace? PlaceOf(ItemDrop.ItemData item)
        {
            switch (item.m_shared.m_itemType)
            {
                case ItemDrop.ItemData.ItemType.Helmet:
                    return GearPlace.Head;
                case ItemDrop.ItemData.ItemType.Chest:
                    return GearPlace.Chest;
                case ItemDrop.ItemData.ItemType.Legs:
                    return GearPlace.Legs;
                case ItemDrop.ItemData.ItemType.Shoulder:
                    return GearPlace.Cape;
                case ItemDrop.ItemData.ItemType.Shield:
                    return GearPlace.Shield;
                case ItemDrop.ItemData.ItemType.OneHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
                    return IsUsableWeapon(item.m_shared) ? GearPlace.Weapon : (GearPlace?)null;
                default:
                    return null;
            }
        }

        public static IReadOnlyList<ItemDrop.ItemData> ItemsOf(SettlerRecord settler) => ItemBox.Look(settler.Gear, Width, Height);

        public static ItemDrop.ItemData ItemAt(SettlerRecord settler, GearPlace place) => ItemsOf(settler).FirstOrDefault(item => PlaceOf(item) == place);

        /// <summary>Gives the settler an item, and returns those that had to make room for it.</summary>
        public static List<ItemDrop.ItemData> Give(SettlerRecord settler, ItemDrop.ItemData item)
        {
            Inventory gear = ItemBox.Load(settler.Gear, Width, Height);
            List<ItemDrop.ItemData> replaced = gear.GetAllItems().Where(other => IsInTheWay(other, item)).ToList();
            replaced.ForEach(other => gear.RemoveItem(other));
            gear.AddItem(ItemBox.CopyOne(item));
            settler.Gear = ItemBox.Save(gear);
            return replaced;
        }

        public static void Remove(SettlerRecord settler, GearPlace place)
        {
            Inventory gear = ItemBox.Load(settler.Gear, Width, Height);
            gear.GetAllItems().Where(item => PlaceOf(item) == place).ToList().ForEach(item => gear.RemoveItem(item));
            settler.Gear = ItemBox.Save(gear);
        }

        private static bool IsUsableWeapon(ItemDrop.ItemData.SharedData shared)
        {
            return string.IsNullOrEmpty(shared.m_ammoType) && shared.m_attack.m_attackEitr <= 0f && shared.m_attack.m_attackType != Attack.AttackType.Projectile;
        }

        private static bool IsInTheWay(ItemDrop.ItemData worn, ItemDrop.ItemData added)
        {
            return PlaceOf(worn) == PlaceOf(added)
                || (NeedsBothHands(worn) && PlaceOf(added) == GearPlace.Shield)
                || (PlaceOf(worn) == GearPlace.Shield && NeedsBothHands(added));
        }

        private static bool NeedsBothHands(ItemDrop.ItemData item)
        {
            return item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft;
        }
    }
}
