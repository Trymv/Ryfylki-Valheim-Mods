using UnityEngine;

namespace RyfylkiCreative.InGame
{
    internal sealed class CatalogItem
    {
        public CatalogItem(GameObject prefab, ItemDrop.ItemData item)
        {
            Prefab = prefab;
            Item = item;
            Name = GameText.TranslateName(item.m_shared.m_name, prefab.name);
            SearchText = (Name + " " + prefab.name).ToLowerInvariant();
            Group = FindGroup(item.m_shared.m_itemType);
        }

        public GameObject Prefab { get; }

        public ItemDrop.ItemData Item { get; }

        public string Id => Prefab.name;

        public string Name { get; }

        public string SearchText { get; }

        public ItemGroup Group { get; }

        public Sprite Icon => Item.m_shared.m_icons[0];

        public int HighestQuality => Mathf.Max(1, Item.m_shared.m_maxQuality);

        private static ItemGroup FindGroup(ItemDrop.ItemData.ItemType type)
        {
            switch (type)
            {
                case ItemDrop.ItemData.ItemType.OneHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
                case ItemDrop.ItemData.ItemType.Bow:
                case ItemDrop.ItemData.ItemType.Attach_Atgeir:
                case ItemDrop.ItemData.ItemType.Ammo:
                case ItemDrop.ItemData.ItemType.AmmoNonEquipable:
                    return ItemGroup.Weapons;
                case ItemDrop.ItemData.ItemType.Shield:
                case ItemDrop.ItemData.ItemType.Helmet:
                case ItemDrop.ItemData.ItemType.Chest:
                case ItemDrop.ItemData.ItemType.Legs:
                case ItemDrop.ItemData.ItemType.Hands:
                case ItemDrop.ItemData.ItemType.Shoulder:
                case ItemDrop.ItemData.ItemType.Utility:
                case ItemDrop.ItemData.ItemType.Trinket:
                    return ItemGroup.Armour;
                case ItemDrop.ItemData.ItemType.Tool:
                case ItemDrop.ItemData.ItemType.Torch:
                    return ItemGroup.Tools;
                case ItemDrop.ItemData.ItemType.Consumable:
                    return ItemGroup.Food;
                case ItemDrop.ItemData.ItemType.Material:
                case ItemDrop.ItemData.ItemType.Fish:
                    return ItemGroup.Materials;
                case ItemDrop.ItemData.ItemType.Trophy:
                    return ItemGroup.Trophies;
                default:
                    return ItemGroup.Other;
            }
        }
    }
}
