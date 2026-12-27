using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Sizes
{
    /// <summary>
    /// Moves items between places in windows of different widths. The game loses items in columns that it does not have, but
    /// keeps items in rows that it does not have.
    /// </summary>
    internal static class ContainerLayout
    {
        /// <summary>Counts the places row by row and finds the same number in the other width, so no two items get the same place.</summary>
        public static Vector2i ChangeWidth(Vector2i place, int oldColumns, int newColumns)
        {
            int number = (place.y * oldColumns) + place.x;
            return new Vector2i(number % newColumns, number / newColumns);
        }

        /// <summary>Items to the right of the last column go to the first free places, in new rows at the bottom if needed.</summary>
        public static void MoveIntoColumns(List<ItemDrop.ItemData> items, int columns)
        {
            List<ItemDrop.ItemData> outside = items.Where(item => item.m_gridPos.x >= columns).ToList();
            if (outside.Count == 0)
            {
                return;
            }

            HashSet<Vector2i> taken = new HashSet<Vector2i>(items.Except(outside).Select(item => item.m_gridPos));
            int number = 0;
            foreach (ItemDrop.ItemData item in outside)
            {
                while (!taken.Add(PlaceOf(number, columns)))
                {
                    number++;
                }

                item.m_gridPos = PlaceOf(number, columns);
            }
        }

        public static int ColumnsUsed(List<ItemDrop.ItemData> items) => items.Count == 0 ? 0 : items.Max(item => item.m_gridPos.x) + 1;

        public static int RowsUsed(List<ItemDrop.ItemData> items) => items.Count == 0 ? 0 : items.Max(item => item.m_gridPos.y) + 1;

        private static Vector2i PlaceOf(int number, int columns) => new Vector2i(number % columns, number / columns);
    }
}
