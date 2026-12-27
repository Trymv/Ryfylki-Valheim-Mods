using System.Collections.Generic;
using System.Linq;
using RyfylkiQualityOfLife.Slots;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>Joins stacks and orders them by type and name. Items are only moved, never made or removed.</summary>
    internal static class ItemSorter
    {
        public static void SortPlayer(Player player)
        {
            Inventory inventory = player.GetInventory();
            Sort(inventory, 1, ExtraSlots.NormalRowsOf(inventory), item => !item.m_equipped && !ItemMarks.IsFavourite(item) && !player.IsEquipActionQueued(item));
        }

        public static void SortChest(Container chest)
        {
            NearbyChests.PrepareToChange(chest);
            Sort(chest.GetInventory(), 0, chest.GetInventory().GetHeight(), _ => true);
        }

        private static void Sort(Inventory inventory, int firstRow, int endRow, System.Func<ItemDrop.ItemData, bool> canMove)
        {
            List<ItemDrop.ItemData> items = inventory.GetAllItems();
            List<ItemDrop.ItemData> movable = items.Where(item => item.m_gridPos.y >= firstRow && item.m_gridPos.y < endRow && canMove(item)).ToList();
            foreach (IGrouping<(string, int, int, bool), ItemDrop.ItemData> same in movable.GroupBy(item => (item.m_shared.m_name, item.m_quality, item.m_worldLevel, item.m_cheated)))
            {
                JoinStacks(same.ToList());
            }

            items.RemoveAll(item => item.m_stack <= 0);
            movable.RemoveAll(item => item.m_stack <= 0);
            HashSet<Vector2i> taken = new HashSet<Vector2i>(items.Except(movable).Select(item => item.m_gridPos));
            List<Vector2i> places = FreePlaces(inventory.GetWidth(), firstRow, endRow, taken);
            List<ItemDrop.ItemData> ordered = InOrder(movable);
            for (int i = 0; i < ordered.Count; i++)
            {
                ordered[i].m_gridPos = places[i];
            }

            GameAccess.NotifyChanged(inventory);
        }

        private static void JoinStacks(List<ItemDrop.ItemData> stacks)
        {
            int left = stacks.Sum(stack => stack.m_stack);
            int largest = stacks[0].m_shared.m_maxStackSize;
            if (largest <= 1 || stacks.Exists(stack => stack.m_stack > largest))
            {
                return;
            }

            foreach (ItemDrop.ItemData stack in stacks)
            {
                stack.m_stack = Mathf.Min(left, largest);
                left -= stack.m_stack;
            }
        }

        private static List<ItemDrop.ItemData> InOrder(List<ItemDrop.ItemData> items)
        {
            return items.OrderBy(item => item.m_shared.m_itemType).ThenBy(item => Localization.instance.Localize(item.m_shared.m_name))
                .ThenByDescending(item => item.m_quality).ThenByDescending(item => item.m_stack).ToList();
        }

        private static List<Vector2i> FreePlaces(int width, int firstRow, int endRow, HashSet<Vector2i> taken)
        {
            return Enumerable.Range(firstRow, endRow - firstRow).SelectMany(row => Enumerable.Range(0, width).Select(column => new Vector2i(column, row)))
                .Where(place => !taken.Contains(place)).ToList();
        }
    }
}
