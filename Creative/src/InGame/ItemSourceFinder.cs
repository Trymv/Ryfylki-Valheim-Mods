using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>Finds out how an item is made: crafted, smelted, cooked, fermented, or dropped by a monster.</summary>
    internal static class ItemSourceFinder
    {
        public static List<ItemSource> Find(CatalogItem item, int quality)
        {
            string id = item.Id;
            IEnumerable<ItemSource> sources = FindRecipes(id, quality);
            if (quality <= 1)
            {
                List<GameObject> prefabs = ZNetScene.instance.m_prefabs.Where(prefab => prefab != null).ToList();
                sources = sources.Concat(prefabs.SelectMany(prefab => FindStationSources(prefab, id))).Concat(FindDrops(prefabs, id)).Concat(FindCarriers(id));
            }

            return sources.ToList();
        }

        private static bool Is(ItemDrop drop, string id) => drop != null && drop.gameObject.name == id;

        private static string NameOf(GameObject prefab)
        {
            Piece piece = prefab.GetComponent<Piece>();
            return piece != null ? GameText.TranslateName(piece.m_name, prefab.name) : prefab.name;
        }

        private static IEnumerable<ItemSource> FindRecipes(string id, int quality)
        {
            foreach (Recipe recipe in ObjectDB.instance.m_recipes.Where(recipe => recipe != null && recipe.m_enabled && Is(recipe.m_item, id)))
            {
                ItemSource source = new ItemSource(DescribeRecipe(recipe, quality));
                foreach (Piece.Requirement needed in recipe.m_resources.Where(needed => !needed.m_upgraderResource))
                {
                    source.With(needed.m_resItem, needed.GetAmount(quality));
                }

                yield return source;
            }
        }

        private static string DescribeRecipe(Recipe recipe, int quality)
        {
            CraftingStation station = recipe.GetRequiredStation(quality);
            string place = station == null
                ? "without a station"
                : $"at {GameText.Translate(station.m_name)} level {recipe.GetRequiredStationLevel(quality)}";
            string choice = recipe.m_requireOnlyOneIngredient ? ", with one of these" : string.Empty;
            string amount = recipe.m_amount > 1 ? $" {recipe.m_amount}" : string.Empty;
            return quality > 1 ? $"Upgrade to quality {quality} {place}{choice}" : $"Craft{amount} {place}{choice}";
        }

        private static IEnumerable<ItemSource> FindStationSources(GameObject prefab, string id)
        {
            List<ItemSource> sources = new List<ItemSource>();
            if (prefab.TryGetComponent(out Smelter smelter))
            {
                sources.AddRange(smelter.m_conversion.Where(made => Is(made.m_to, id)).Select(made => new ItemSource($"Make in {NameOf(prefab)}").With(made.m_from, 1)));
            }

            if (prefab.TryGetComponent(out CookingStation cooking))
            {
                sources.AddRange(cooking.m_conversion.Where(made => Is(made.m_to, id)).Select(made => new ItemSource($"Cook on {NameOf(prefab)}").With(made.m_from, 1)));
            }

            if (prefab.TryGetComponent(out Fermenter fermenter))
            {
                sources.AddRange(fermenter.m_conversion.Where(made => Is(made.m_to, id))
                    .Select(made => new ItemSource($"Ferment {made.m_producedItems} in {NameOf(prefab)}").With(made.m_from, 1)));
            }

            return sources;
        }

        private static IEnumerable<ItemSource> FindCarriers(string id)
        {
            List<string> names = ItemCarriers.FindAll()[id].Select(ItemCarriers.NameOf).Distinct().ToList();
            return names.Count > 0 ? new[] { new ItemSource("Carried by " + string.Join(", ", names)) } : new ItemSource[0];
        }

        private static IEnumerable<ItemSource> FindDrops(IEnumerable<GameObject> prefabs, string id)
        {
            List<string> monsters = new List<string>();
            foreach (GameObject prefab in prefabs)
            {
                CharacterDrop drops = prefab.GetComponent<CharacterDrop>();
                Character monster = prefab.GetComponent<Character>();
                CharacterDrop.Drop drop = drops == null || monster == null ? null : drops.m_drops.Find(found => found.m_prefab != null && found.m_prefab.name == id);
                if (drop != null)
                {
                    monsters.Add($"{GameText.Translate(monster.m_name)} ({drop.m_chance * 100f:0.#} %)");
                }
            }

            return monsters.Count > 0 ? new[] { new ItemSource("Dropped by " + string.Join(", ", monsters.Distinct())) } : new ItemSource[0];
        }
    }
}
