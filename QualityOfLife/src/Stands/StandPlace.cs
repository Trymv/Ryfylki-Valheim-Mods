using System;
using System.Linq;
using RyfylkiQualityOfLife.Slots;
using ItemType = ItemDrop.ItemData.ItemType;

namespace RyfylkiQualityOfLife.Stands
{
    internal enum PlaceKind
    {
        Head,
        Chest,
        Legs,
        Belt,
        Cape,
        Utility,
        Trinket,
        MainHand,
        OffHand
    }

    /// <summary>One piece of gear that both a player and an armour stand can have.</summary>
    internal sealed class StandPlace
    {
        private readonly Func<ItemDrop.ItemData, bool> _accepts;

        private StandPlace(PlaceKind kind, string name, VisSlot storage, int storageNumber, Func<ItemDrop.ItemData, bool> accepts)
        {
            Kind = kind;
            Name = name;
            Storage = storage;
            StorageNumber = storageNumber;
            _accepts = accepts;
        }

        /// <summary>The main hand comes before the off hand, because the game puts a torch in the off hand only when a weapon is there.</summary>
        public static StandPlace[] All { get; } =
        {
            new StandPlace(PlaceKind.Head, "Head", VisSlot.Helmet, 0, item => IsType(item, ItemType.Helmet)),
            new StandPlace(PlaceKind.Chest, "Chest", VisSlot.Chest, 0, item => IsType(item, ItemType.Chest)),
            new StandPlace(PlaceKind.Legs, "Legs", VisSlot.Legs, 0, item => IsType(item, ItemType.Legs)),
            new StandPlace(PlaceKind.Belt, "Belt", VisSlot.Utility, 1, item => StrengthBelt.IsOn && StrengthBelt.IsBelt(item)),
            new StandPlace(PlaceKind.Cape, "Cape", VisSlot.Shoulder, 0, item => IsType(item, ItemType.Shoulder)),
            new StandPlace(PlaceKind.Utility, "Utility", VisSlot.Utility, 0, item => IsType(item, ItemType.Utility) && !(StrengthBelt.IsOn && StrengthBelt.IsBelt(item))),
            new StandPlace(PlaceKind.Trinket, "Trinket", VisSlot.BackLeft, 1, item => IsType(item, ItemType.Trinket)),
            new StandPlace(PlaceKind.MainHand, "Main\nhand", VisSlot.BackRight, 0, null),
            new StandPlace(PlaceKind.OffHand, "Off\nhand", VisSlot.BackLeft, 0, null)
        };

        public PlaceKind Kind { get; }

        public string Name { get; }

        /// <summary>
        /// The game's stand has two of each place, but only uses the first one. The second ones are free for the belt and the
        /// trinket, so everything is saved by the game itself and falls out when the stand breaks, also without this mod.
        /// </summary>
        public VisSlot Storage { get; }

        /// <summary>0 for the first place of that type, 1 for the second.</summary>
        public int StorageNumber { get; }

        /// <summary>
        /// The male and female stand have one of each place, and places for the hands and the back. Their places for the back hold the
        /// belt and the trinket.
        /// </summary>
        public VisSlot StorageOnBody
        {
            get
            {
                switch (Kind)
                {
                    case PlaceKind.MainHand:
                        return VisSlot.HandRight;
                    case PlaceKind.OffHand:
                        return VisSlot.HandLeft;
                    case PlaceKind.Belt:
                        return VisSlot.BackLeft;
                    case PlaceKind.Trinket:
                        return VisSlot.BackRight;
                    default:
                        return Storage;
                }
            }
        }

        public bool IsHand => Kind == PlaceKind.MainHand || Kind == PlaceKind.OffHand;

        public static bool NeedsBothHands(ItemDrop.ItemData item) => item != null && (item.IsTwoHanded() || IsHeldLeft(item) || IsType(item, ItemType.Tool));

        /// <summary>Bows and crossbows are the main weapon, but are held in the left hand.</summary>
        public static bool IsHeldLeft(ItemDrop.ItemData item) => item != null && (IsType(item, ItemType.Bow) || IsType(item, ItemType.TwoHandedWeaponLeft));

        /// <summary>Where an item from the inventory goes on a stand, or null when it does not belong on one.</summary>
        public static StandPlace For(ItemDrop.ItemData item)
        {
            PlaceKind? hand = HandFor(item.m_shared.m_itemType);
            return All.FirstOrDefault(place => place.IsHand ? place.Kind == hand : place._accepts(item));
        }

        private static PlaceKind? HandFor(ItemType type)
        {
            switch (type)
            {
                case ItemType.Shield:
                case ItemType.Torch:
                    return PlaceKind.OffHand;
                case ItemType.OneHandedWeapon:
                case ItemType.TwoHandedWeapon:
                case ItemType.TwoHandedWeaponLeft:
                case ItemType.Bow:
                case ItemType.Tool:
                case ItemType.Attach_Atgeir:
                    return PlaceKind.MainHand;
                default:
                    return null;
            }
        }

        /// <summary>What the player has in this place, or null. Weapons that are put away on the back count too.</summary>
        public ItemDrop.ItemData WornBy(Player player)
        {
            if (!IsHand)
            {
                return player.GetInventory().GetAllItems().Find(item => item.m_equipped && _accepts(item));
            }

            ItemDrop.ItemData left = GameAccess.LeftItem(player) ?? GameAccess.HiddenLeftItem(player);
            ItemDrop.ItemData right = player.RightItem ?? GameAccess.HiddenRightItem(player);
            if (IsHeldLeft(left))
            {
                right = left;
                left = null;
            }

            return Kind == PlaceKind.MainHand ? right : left;
        }

        private static bool IsType(ItemDrop.ItemData item, ItemType type) => item.m_shared.m_itemType == type;
    }
}
