using System;
using System.Collections.Generic;
using System.Linq;
using Ryfylki.Shared;
using RyfylkiUI.Common;
using UnityEngine;
using ItemType = ItemDrop.ItemData.ItemType;

namespace RyfylkiUI.Slots
{
    /// <summary>
    /// Places for armour, potions and arrows, shown in the character window. They are three real rows of the same
    /// inventory, so everything in the game that looks for items still finds them. New places only need a line in the list.
    /// </summary>
    internal static class ExtraSlots
    {
        public const int RowCount = 3;
        private const int VanillaRows = 4;
        private const int RingCount = 4;
        private const int RowOfJewellery = 2;
        private const int RowsOutside = 1000;
        private const float SecondsBetweenTidying = 0.2f;

        private static ExtraSlot[] s_slots;
        private static Inventory s_extended;
        private static int s_normalRows = VanillaRows;
        private static float s_nextTidying;

        public static IReadOnlyList<ExtraSlot> All => s_slots ?? (s_slots = MakeSlots());

        public static int AllRows => s_normalRows + RowCount;

        /// <summary>True while the game drops what no longer has a place. Nothing may stop that, or the items would be stuck.</summary>
        public static bool IsDroppingLeftovers { get; private set; }

        private static bool IsWanted => !OldQualityOfLife.IsInstalled && All.Any(slot => slot.IsOn);

        public static bool IsExtended(Inventory inventory) => inventory != null && inventory == s_extended;

        public static int NormalRowsOf(Inventory inventory) => IsExtended(inventory) ? s_normalRows : inventory.GetHeight();

        public static bool IsInExtraSlot(ItemDrop.ItemData item) => s_extended != null && item.m_gridPos.y >= s_normalRows && s_extended.ContainsItem(item);

        public static bool IsExtraRow(Inventory inventory, int row) => IsExtended(inventory) && row >= s_normalRows;

        /// <summary>Null when there is no slot in that place, or when it is switched off.</summary>
        public static ExtraSlot SlotAt(int column, int row) => All.FirstOrDefault(slot => slot.IsOn && slot.Place.x == column && slot.Place.y == row - s_normalRows);

        /// <summary>Also a slot that is switched off, because an item stays in it while the inventory is full.</summary>
        public static ExtraSlot SlotToShowAt(int column, int row)
        {
            return All.FirstOrDefault(slot => slot.Place.x == column && slot.Place.y == row - s_normalRows && (slot.IsOn || ItemIn(slot) != null));
        }

        public static bool CanHold(Inventory inventory, ItemDrop.ItemData item, Vector2i place)
        {
            return !IsExtraRow(inventory, place.y) || (SlotAt(place.x, place.y)?.Accepts(item) ?? false);
        }

        public static ItemDrop.ItemData ItemIn(ExtraSlot slot) => s_extended?.GetItemAt(slot.Place.x, slot.Place.y + s_normalRows);

        public static int CountFreeNormalPlaces(Inventory inventory)
        {
            return (inventory.GetWidth() * s_normalRows) - inventory.GetAllItems().Count(item => item.m_gridPos.y < s_normalRows);
        }

        /// <summary>Called when the player appears, and when the game gives them more rows.</summary>
        public static void SetRows(Player player, int normalRows)
        {
            Inventory inventory = player.GetInventory();
            if (IsExtended(inventory) && normalRows != s_normalRows)
            {
                MoveOutOfLostRows(inventory, normalRows);
                MoveExtraItems(inventory, normalRows);
            }

            s_normalRows = normalRows;
            s_extended = IsWanted ? inventory : null;
            if (s_extended == null)
            {
                MoveToNormalPlaces(inventory, item => item.m_gridPos.y >= normalRows, normalRows);
            }

            int rows = normalRows + (IsWanted ? RowCount : 0);
            inventory.SetHeight(rows);
            InventoryGui.instance.SetInventorySize(normalRows);
            IsDroppingLeftovers = true;
            player.DropInvalidItems();
            IsDroppingLeftovers = false;
        }

        public static void Update(Player player)
        {
            if (Time.time < s_nextTidying)
            {
                return;
            }

            s_nextTidying = Time.time + SecondsBetweenTidying;
            Inventory inventory = player.GetInventory();
            if (GameAccess.DraggedItem(InventoryGui.instance) != null || player.IsTeleporting())
            {
                return;
            }

            if (IsWanted != IsExtended(inventory))
            {
                SetRows(player, NormalRowsOf(inventory));
            }

            if (IsExtended(inventory) && Tidy(inventory))
            {
                GameAccess.NotifyChanged(inventory);
            }
        }

        /// <summary>Worn armour belongs in its slot, and armour that is taken off does not. True when something was moved.</summary>
        private static bool Tidy(Inventory inventory)
        {
            bool isMoved = false;
            foreach (ExtraSlot slot in All.Where(slot => slot.IsOn && slot.IsArmour))
            {
                isMoved |= PlaceWornArmour(inventory, slot);
            }

            return MoveToNormalPlaces(inventory, IsMisplaced, s_normalRows) || isMoved;
        }

        private static bool PlaceWornArmour(Inventory inventory, ExtraSlot slot)
        {
            Vector2i place = new Vector2i(slot.Place.x, slot.Place.y + s_normalRows);
            ItemDrop.ItemData current = inventory.GetItemAt(place.x, place.y);
            if (current != null && current.m_equipped && slot.Accepts(current))
            {
                return false;
            }

            ItemDrop.ItemData worn = inventory.GetAllItems().Find(item => item.m_equipped && slot.Accepts(item) && !IsInOwnSlot(item));
            if (worn == null)
            {
                return false;
            }

            if (current != null)
            {
                current.m_gridPos = worn.m_gridPos;
            }

            worn.m_gridPos = place;
            return true;
        }

        /// <summary>There are several places for rings, and a ring that has one stays there.</summary>
        private static bool IsInOwnSlot(ItemDrop.ItemData item) => item.m_gridPos.y >= s_normalRows && (SlotAt(item.m_gridPos.x, item.m_gridPos.y)?.Accepts(item) ?? false);

        private static bool IsMisplaced(ItemDrop.ItemData item)
        {
            if (item.m_gridPos.y < s_normalRows)
            {
                return false;
            }

            ExtraSlot slot = SlotAt(item.m_gridPos.x, item.m_gridPos.y);
            return slot == null || !slot.Accepts(item) || (slot.IsArmour && !item.m_equipped);
        }

        /// <summary>Items stay where they are when the inventory is full.</summary>
        private static bool MoveToNormalPlaces(Inventory inventory, Func<ItemDrop.ItemData, bool> isMoved, int normalRows)
        {
            bool isAnyMoved = false;
            foreach (ItemDrop.ItemData item in inventory.GetAllItems().Where(isMoved).ToList())
            {
                if (TryFindFreePlace(inventory, normalRows, out Vector2i place))
                {
                    item.m_gridPos = place;
                    isAnyMoved = true;
                }
            }

            return isAnyMoved;
        }

        /// <summary>From the bottom, because the top row is the hotbar.</summary>
        public static bool TryFindFreePlace(Inventory inventory, int normalRows, out Vector2i place)
        {
            for (int row = normalRows - 1; row >= 0; row--)
            {
                for (int column = 0; column < inventory.GetWidth(); column++)
                {
                    if (inventory.GetItemAt(column, row) == null)
                    {
                        place = new Vector2i(column, row);
                        return true;
                    }
                }
            }

            place = new Vector2i(-1, -1);
            return false;
        }

        /// <summary>The extra rows take the place of rows that disappear. What has no place left goes outside, where the game drops it.</summary>
        private static void MoveOutOfLostRows(Inventory inventory, int normalRows)
        {
            foreach (ItemDrop.ItemData item in inventory.GetAllItems().Where(item => item.m_gridPos.y >= normalRows && item.m_gridPos.y < s_normalRows).ToList())
            {
                item.m_gridPos = TryFindFreePlace(inventory, normalRows, out Vector2i place) ? place : new Vector2i(item.m_gridPos.x, item.m_gridPos.y + RowsOutside);
            }
        }

        private static void MoveExtraItems(Inventory inventory, int normalRows)
        {
            foreach (ItemDrop.ItemData item in inventory.GetAllItems().Where(item => item.m_gridPos.y >= s_normalRows && item.m_gridPos.y < AllRows))
            {
                item.m_gridPos = new Vector2i(item.m_gridPos.x, item.m_gridPos.y + normalRows - s_normalRows);
            }
        }

        private static ExtraSlot[] MakeSlots()
        {
            UiOptions options = UiPlugin.Options;
            List<ExtraSlot> slots = new List<ExtraSlot>
            {
                MakeArmourSlot(0, "Head", ItemType.Helmet),
                MakeArmourSlot(1, "Chest", ItemType.Chest),
                MakeArmourSlot(2, "Legs", ItemType.Legs),
                MakeArmourSlot(3, "Cloak", ItemType.Shoulder),
                new ExtraSlot(new Vector2i(4, 0), "Utility", () => options.ArmourSlots.Value, IsUtilityItem, true),
                MakeArmourSlot(5, "Trinket", ItemType.Trinket),
                new ExtraSlot(new Vector2i(6, 0), "Belt", () => options.ArmourSlots.Value && StrengthBelt.IsOn, StrengthBelt.IsBelt, true)
            };
            slots.AddRange(options.PotionKeys.Select((key, i) => new ExtraSlot(new Vector2i(i, 1), "Potion", () => options.PotionSlots.Value, ItemKinds.IsPotion, false, key)));
            slots.AddRange(options.ArrowKeys.Select((key, i) => new ExtraSlot(new Vector2i(i + 3, 1), "Arrow", () => options.ArrowSlots.Value, ItemKinds.IsArrow, false, key, true)));
            slots.Add(MakeLinkedSlot(0, "Necklace", ModLinks.IsNecklace));
            slots.AddRange(Enumerable.Range(1, RingCount).Select(number => MakeLinkedSlot(number, $"Ring {number}", ModLinks.IsRing)));
            return slots.ToArray();
        }

        /// <summary>The Wisplight, the wishbone and similar, and the strength belt when it has no slot of its own.</summary>
        private static bool IsUtilityItem(ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemType.Utility && !(StrengthBelt.IsOn && StrengthBelt.IsBelt(item));

        private static ExtraSlot MakeArmourSlot(int column, string name, ItemType type)
        {
            return new ExtraSlot(new Vector2i(column, 0), name, () => UiPlugin.Options.ArmourSlots.Value, item => item.m_shared.m_itemType == type, true);
        }

        /// <summary>The game has no such gear. A mod that adds it says which items belong here.</summary>
        private static ExtraSlot MakeLinkedSlot(int column, string name, string link)
        {
            bool IsFitting(ItemDrop.ItemData item) => ModLinks.Find<Func<ItemDrop.ItemData, bool>>(link)?.Invoke(item) ?? false;
            return new ExtraSlot(new Vector2i(column, RowOfJewellery), name, () => UiPlugin.Options.ArmourSlots.Value, IsFitting, true);
        }
    }
}
