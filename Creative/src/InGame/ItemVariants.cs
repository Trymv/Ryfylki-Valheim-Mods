using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>
    /// The game has several items with the same name and icon, such as the black metal swords of players, fallen warriors
    /// and shadow persons. Every one except the normal one gets a text that tells them apart.
    /// </summary>
    internal static class ItemVariants
    {
        public static void Mark(IEnumerable<CatalogItem> items)
        {
            ILookup<string, GameObject> carriers = ItemCarriers.FindAll();
            HashSet<string> craftedIds = new HashSet<string>(ObjectDB.instance.m_recipes
                .Where(recipe => recipe != null && recipe.m_enabled && recipe.m_item != null).Select(recipe => recipe.m_item.gameObject.name));
            foreach (List<CatalogItem> sameName in items.GroupBy(item => item.Name).Select(group => group.ToList()).Where(group => group.Count > 1))
            {
                MarkGroup(sameName, carriers, craftedIds);
            }
        }

        private static void MarkGroup(List<CatalogItem> sameName, ILookup<string, GameObject> carriers, HashSet<string> craftedIds)
        {
            CatalogItem normal = OnlyOne(sameName.Where(item => craftedIds.Contains(item.Id))) ?? OnlyOne(sameName.Where(item => !carriers.Contains(item.Id)));
            Dictionary<CatalogItem, List<string>> labels = sameName.ToDictionary(item => item, item => PossibleLabels(item, carriers));
            foreach (CatalogItem item in sameName.Where(item => item != normal))
            {
                HashSet<string> labelsOfOthers = new HashSet<string>(labels.Where(other => other.Key != item).SelectMany(other => other.Value));
                item.Variant = labels[item].Find(label => !labelsOfOthers.Contains(label)) ?? item.Id;
            }
        }

        private static CatalogItem OnlyOne(IEnumerable<CatalogItem> items)
        {
            List<CatalogItem> found = items.Take(2).ToList();
            return found.Count == 1 ? found[0] : null;
        }

        /// <summary>The best one first. Different monsters can have the same name as well.</summary>
        private static List<string> PossibleLabels(CatalogItem item, ILookup<string, GameObject> carriers)
        {
            List<GameObject> monsters = carriers[item.Id].ToList();
            return monsters.Select(ItemCarriers.NameOf)
                .Concat(monsters.Select(monster => GameText.MakeReadable(monster.name)))
                .Append(GameText.MakeReadable(item.Id)).ToList();
        }
    }
}
