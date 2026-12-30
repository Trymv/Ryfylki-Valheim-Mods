using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    internal enum SlotKind
    {
        Gear,
        Tool,
        Player,

        /// <summary>What the settler carries. Only for looking at.</summary>
        Carried,
    }

    /// <summary>One place for an item in the window.</summary>
    internal sealed class ItemSlot
    {
        public ItemSlot(SlotKind kind, Rect place, ItemDrop.ItemData item)
        {
            Kind = kind;
            Place = place;
            Item = item;
        }

        public SlotKind Kind { get; }

        public Rect Place { get; }

        /// <summary>Null when the place is empty.</summary>
        public ItemDrop.ItemData Item { get; }

        /// <summary>Shown while the place is empty.</summary>
        public string Title { get; set; }

        public GearPlace Gear { get; set; }

        public int Index { get; set; }

        public bool IsSame(ItemSlot other) => other != null && Kind == other.Kind && Gear == other.Gear && Index == other.Index;

        public bool Accepts(ItemDrop.ItemData item)
        {
            switch (Kind)
            {
                case SlotKind.Gear:
                    return GearBox.PlaceOf(item) == Gear;
                case SlotKind.Tool:
                    return ToolBox.CanUse(item);
                default:
                    return Kind == SlotKind.Player;
            }
        }
    }
}
