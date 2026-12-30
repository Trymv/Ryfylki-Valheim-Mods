using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>All items in the game, also those that other mods added.</summary>
    internal sealed class ItemCatalog
    {
        private const char Separator = ',';
        private const int MostRecentItems = 24;

        private readonly CreativeSettings _options;
        private ObjectDB _source;
        private int _sourceCount;
        private List<CatalogItem> _items = new List<CatalogItem>();

        public ItemCatalog(CreativeSettings options)
        {
            _options = options;
        }

        public List<CatalogItem> Find(ItemGroup group, string search)
        {
            Refresh();
            string[] words = search.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return ItemsIn(group).Where(item => words.All(word => item.SearchText.Contains(word))).ToList();
        }

        public CatalogItem Get(string id)
        {
            Refresh();
            return _items.Find(item => item.Id == id);
        }

        public bool IsFavourite(CatalogItem item) => ReadIds(_options.FavouriteItems).Contains(item.Id);

        public void ToggleFavourite(CatalogItem item)
        {
            List<string> ids = ReadIds(_options.FavouriteItems);
            if (!ids.Remove(item.Id))
            {
                ids.Add(item.Id);
            }

            WriteIds(_options.FavouriteItems, ids);
        }

        public void RememberUse(CatalogItem item)
        {
            IEnumerable<string> ids = new[] { item.Id }.Concat(ReadIds(_options.RecentItems).Where(id => id != item.Id)).Take(MostRecentItems);
            WriteIds(_options.RecentItems, ids);
        }

        private static List<string> ReadIds(ConfigEntry<string> entry) => entry.Value.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries).ToList();

        private static void WriteIds(ConfigEntry<string> entry, IEnumerable<string> ids) => entry.Value = string.Join(Separator.ToString(), ids);

        private IEnumerable<CatalogItem> ItemsIn(ItemGroup group)
        {
            switch (group)
            {
                case ItemGroup.All:
                    return _items;
                case ItemGroup.Favourites:
                    return ReadIds(_options.FavouriteItems).Select(id => _items.Find(item => item.Id == id)).Where(item => item != null);
                case ItemGroup.Recent:
                    return ReadIds(_options.RecentItems).Select(id => _items.Find(item => item.Id == id)).Where(item => item != null);
                default:
                    return _items.Where(item => item.Group == group);
            }
        }

        private void Refresh()
        {
            ObjectDB source = ObjectDB.instance;
            if (source == _source && source.m_items.Count == _sourceCount)
            {
                return;
            }

            _source = source;
            _sourceCount = source.m_items.Count;
            List<CatalogItem> items = source.m_items.Where(IsRealItem)
                .Select(prefab => new CatalogItem(prefab, prefab.GetComponent<ItemDrop>().m_itemData)).ToList();
            ItemVariants.Mark(items);
            _items = items.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>The attacks of monsters are items too, but have no picture.</summary>
        private static bool IsRealItem(GameObject prefab)
        {
            ItemDrop drop = prefab == null ? null : prefab.GetComponent<ItemDrop>();
            Sprite[] icons = drop == null ? null : drop.m_itemData.m_shared.m_icons;
            return icons != null && icons.Length > 0 && icons[0] != null;
        }
    }
}
