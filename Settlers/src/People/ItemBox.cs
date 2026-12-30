using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace RyfylkiSettlers.People
{
    /// <summary>Turns items into the bytes of a settler's record and back, in the format of the game's inventories.</summary>
    internal static class ItemBox
    {
        /// <summary>Settlers look at their tools many times each second, and reading the bytes takes time.</summary>
        private static readonly ConditionalWeakTable<byte[], List<ItemDrop.ItemData>> s_known = new ConditionalWeakTable<byte[], List<ItemDrop.ItemData>>();

        /// <summary>Only for looking at. Call <see cref="Load"/> to change something.</summary>
        public static IReadOnlyList<ItemDrop.ItemData> Look(byte[] saved, int width, int height)
        {
            return saved == null ? new List<ItemDrop.ItemData>() : s_known.GetValue(saved, bytes => Load(bytes, width, height).GetAllItems().ToList());
        }

        public static Inventory Load(byte[] saved, int width, int height)
        {
            Inventory items = new Inventory("Settler", null, width, height);
            if (saved != null)
            {
                items.Load(new ZPackage(saved));
            }

            return items;
        }

        /// <returns>Null when there are no items.</returns>
        public static byte[] Save(Inventory items)
        {
            ZPackage package = new ZPackage();
            items.Save(package);
            return items.NrOfItems() == 0 ? null : package.GetArray();
        }

        /// <summary>One piece of an item, which nobody holds.</summary>
        public static ItemDrop.ItemData CopyOne(ItemDrop.ItemData item)
        {
            ItemDrop.ItemData copy = item.Clone();
            copy.m_stack = 1;
            copy.m_equipped = false;
            return copy;
        }
    }
}
