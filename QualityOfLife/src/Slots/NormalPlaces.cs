using System.Linq;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>The places in the inventory of the player that take every item, without the slots of Ryfylki - UI.</summary>
    internal static class NormalPlaces
    {
        public static int CountFree(Inventory inventory)
        {
            int rows = UiMod.NormalRowsOf(inventory);
            return (inventory.GetWidth() * rows) - inventory.GetAllItems().Count(item => item.m_gridPos.y < rows);
        }

        /// <summary>From the bottom, because the top row is the hotbar.</summary>
        public static bool TryFindFree(Inventory inventory, out Vector2i place)
        {
            for (int row = UiMod.NormalRowsOf(inventory) - 1; row >= 0; row--)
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
    }
}
