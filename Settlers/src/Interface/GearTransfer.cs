using System.Collections.Generic;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Moves items between a player and a settler.</summary>
    internal static class GearTransfer
    {
        /// <summary>A click sends an item to the other side, to the place where it fits best.</summary>
        public static void Click(Player player, ITown town, long settlerId, ItemSlot slot)
        {
            SettlerRecord settler = town.Record.Find(settlerId);
            if (settler == null || slot.Item == null)
            {
                return;
            }

            if (slot.Kind != SlotKind.Player)
            {
                Take(player, town, settler, slot);
                return;
            }

            // An axe is a weapon for a guard, and a tool for everybody else.
            bool isTool = ToolBox.CanUse(slot.Item) && (settler.Job != SettlerJob.Guard || GearBox.PlaceOf(slot.Item) == null);
            if (isTool)
            {
                GiveTool(player, town, settler, ToolBox.PlaceForNew(settler), slot.Item);
            }
            else if (GearBox.PlaceOf(slot.Item) != null)
            {
                GiveGear(player, town, settler, slot.Item);
            }
            else
            {
                player.Message(MessageHud.MessageType.Center, "Settlers cannot use this");
            }
        }

        public static void Drop(Player player, ITown town, long settlerId, ItemSlot from, ItemSlot to)
        {
            SettlerRecord settler = town.Record.Find(settlerId);
            if (settler == null || from.Item == null || from.Kind == SlotKind.Carried)
            {
                return;
            }

            if (!to.Accepts(from.Item))
            {
                player.Message(MessageHud.MessageType.Center, "It does not fit there");
            }
            else if (to.Kind == SlotKind.Player && from.Kind != SlotKind.Player)
            {
                Take(player, town, settler, from);
            }
            else if (from.Kind == SlotKind.Player && to.Kind == SlotKind.Gear)
            {
                GiveGear(player, town, settler, from.Item);
            }
            else if (from.Kind == SlotKind.Player && to.Kind == SlotKind.Tool)
            {
                GiveTool(player, town, settler, to.Index, from.Item);
            }
            else if (from.Kind != SlotKind.Player)
            {
                MoveBetweenOwnPlaces(player, town, settler, from, to);
            }
        }

        private static void Take(Player player, ITown town, SettlerRecord settler, ItemSlot slot)
        {
            if (slot.Kind == SlotKind.Carried)
            {
                return;
            }

            if (!player.GetInventory().HaveEmptySlot())
            {
                player.Message(MessageHud.MessageType.Center, "$inventory_full");
                return;
            }

            ItemDrop.ItemData item = TakeFromSettler(settler, slot);
            if (item != null)
            {
                town.Save();
                AddToPlayer(player, item);
            }
        }

        private static void GiveGear(Player player, ITown town, SettlerRecord settler, ItemDrop.ItemData item)
        {
            if (TryTakeFromPlayer(player, item))
            {
                List<ItemDrop.ItemData> replaced = GearBox.Give(settler, item);
                town.Save();
                replaced.ForEach(old => AddToPlayer(player, old));
            }
        }

        private static void GiveTool(Player player, ITown town, SettlerRecord settler, int place, ItemDrop.ItemData item)
        {
            if (TryTakeFromPlayer(player, item))
            {
                ItemDrop.ItemData replaced = ToolBox.Put(settler, place, item);
                town.Save();
                AddToPlayer(player, replaced);
            }
        }

        /// <summary>For an axe, which can be a weapon or a tool, and for the order of the tools.</summary>
        private static void MoveBetweenOwnPlaces(Player player, ITown town, SettlerRecord settler, ItemSlot from, ItemSlot to)
        {
            if (from.IsSame(to))
            {
                return;
            }

            ItemDrop.ItemData item = TakeFromSettler(settler, from);
            if (item == null)
            {
                return;
            }

            List<ItemDrop.ItemData> replaced = to.Kind == SlotKind.Gear ? GearBox.Give(settler, item) : new List<ItemDrop.ItemData> { ToolBox.Put(settler, to.Index, item) };
            town.Save();
            replaced.ForEach(old => AddToPlayer(player, old));
        }

        /// <returns>Null when it is no longer there, such as after two clicks at once.</returns>
        private static ItemDrop.ItemData TakeFromSettler(SettlerRecord settler, ItemSlot slot)
        {
            ItemDrop.ItemData item = slot.Kind == SlotKind.Gear ? GearBox.ItemAt(settler, slot.Gear) : ToolBox.ItemAt(settler, slot.Index);
            if (item == null || item.m_shared.m_name != slot.Item.m_shared.m_name)
            {
                return null;
            }

            if (slot.Kind == SlotKind.Gear)
            {
                GearBox.Remove(settler, slot.Gear);
            }
            else
            {
                ToolBox.Remove(settler, slot.Index);
            }

            return item;
        }

        private static bool TryTakeFromPlayer(Player player, ItemDrop.ItemData item)
        {
            if (!player.GetInventory().GetAllItems().Contains(item))
            {
                return false;
            }

            player.UnequipItem(item, false);
            return player.GetInventory().RemoveItem(item, 1);
        }

        /// <summary>What does not fit lands on the ground.</summary>
        private static void AddToPlayer(Player player, ItemDrop.ItemData item)
        {
            if (item == null)
            {
                return;
            }

            ItemDrop.ItemData copy = ItemBox.CopyOne(item);
            if (!player.GetInventory().AddItem(copy))
            {
                ItemDrop.DropItem(copy, copy.m_stack, player.transform.position + player.transform.forward + Vector3.up, Quaternion.identity);
            }
        }
    }
}
