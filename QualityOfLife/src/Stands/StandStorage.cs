using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>What an armour stand holds, in the game's own saved data.</summary>
    internal sealed class StandStorage
    {
        private readonly ArmorStand _stand;
        private readonly Dictionary<PlaceKind, int> _indexes;

        private StandStorage(ArmorStand stand, Dictionary<PlaceKind, int> indexes)
        {
            _stand = stand;
            _indexes = indexes;
        }

        /// <summary>Null for a stand with other places than those of the game. It works as without this mod.</summary>
        public static StandStorage Of(ArmorStand stand)
        {
            bool hasBody = HasBody(stand);
            Dictionary<PlaceKind, int> indexes = StandPlace.All.ToDictionary(place => place.Kind, place => hasBody ? IndexOf(stand, place.StorageOnBody, 0) : IndexOf(stand, place.Storage, place.StorageNumber));
            return indexes.Values.Any(index => index < 0) ? null : new StandStorage(stand, indexes);
        }

        /// <summary>True for the male and female stand. Only they have a switch for poses.</summary>
        public static bool HasBody(ArmorStand stand) => stand.m_changePoseSwitch != null;

        public int IndexOf(PlaceKind kind) => _indexes[kind];

        public bool IsArmourIndex(int index)
        {
            return index == _indexes[PlaceKind.Head] || index == _indexes[PlaceKind.Chest] || index == _indexes[PlaceKind.Legs] || index == _indexes[PlaceKind.Cape];
        }

        public int HashIn(PlaceKind kind) => Data?.GetInt(ItemKey(_indexes[kind])) ?? 0;

        public int VariantIn(PlaceKind kind) => Data?.GetInt(VariantKey(_indexes[kind])) ?? 0;

        /// <summary>False for an empty place, and for an item of a mod that is not there any more.</summary>
        public bool TryRead(PlaceKind kind, out ItemDrop.ItemData item)
        {
            item = null;
            GameObject prefab = HashIn(kind) == 0 ? null : ObjectDB.instance.GetItemPrefab(HashIn(kind));
            if (prefab == null)
            {
                return false;
            }

            item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            item.m_dropPrefab = prefab;
            ItemDrop.LoadFromZDO(item, Data, _indexes[kind]);
            item.m_equipped = false;
            item.m_stack = 1;
            return true;
        }

        /// <summary>Null empties the place. The stand must belong to this PC first.</summary>
        public void Write(PlaceKind kind, ItemDrop.ItemData item)
        {
            int index = _indexes[kind];
            int hash = 0;
            int variant = 0;
            if (item != null)
            {
                ItemDrop.ItemData saved = item.Clone();
                saved.m_stack = 1;
                saved.m_equipped = false;
                hash = item.m_dropPrefab.name.GetStableHashCode();
                variant = item.m_variant;
                ItemDrop.SaveToZDO(saved, Data, index);
            }

            Data.Set(VariantKey(index), variant);
            Data.Set(ItemKey(index), hash);
            GameAccess.ViewOfStand(_stand).InvokeRPC(ZNetView.Everybody, "RPC_SetVisualItem", index, hash, variant);
        }

        private ZDO Data
        {
            get
            {
                ZNetView view = GameAccess.ViewOfStand(_stand);
                return view != null && view.IsValid() ? view.GetZDO() : null;
            }
        }

        private static int IndexOf(ArmorStand stand, VisSlot storage, int number)
        {
            int[] matching = Enumerable.Range(0, stand.m_slots.Count).Where(index => stand.m_slots[index].m_slot == storage).ToArray();
            return number < matching.Length ? matching[number] : -1;
        }

        private static int ItemKey(int index) => (index + "_item").GetStableHashCode();

        private static int VariantKey(int index) => (index + "_variant").GetStableHashCode();
    }
}
