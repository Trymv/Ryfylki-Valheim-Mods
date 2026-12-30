using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Something that comes out of a fermenter, and what goes into it.</summary>
    internal sealed class Mead
    {
        public Mead(GameObject item, Dish mash, int amount)
        {
            Item = item;
            Mash = mash;
            Amount = amount;
        }

        public GameObject Item { get; }

        /// <summary>The game calls it a mead base. Made at the cauldron.</summary>
        public Dish Mash { get; }

        /// <summary>How many come out of one fermenter.</summary>
        public int Amount { get; }

        public string Name => Item.name;
    }

    /// <summary>All meads and wines that the game and other mods know how to brew.</summary>
    internal static class Meads
    {
        private static ObjectDB s_items;
        private static List<Mead> s_all = new List<Mead>();

        public static IReadOnlyList<Mead> All
        {
            get
            {
                if (s_items != ObjectDB.instance)
                {
                    s_items = ObjectDB.instance;
                    s_all = FindAll();
                }

                return s_all;
            }
        }

        public static Mead Find(string name) => All.FirstOrDefault(mead => mead.Name == name);

        /// <param name="mashHash">As a fermenter saves it.</param>
        /// <returns>Null when nothing is made from it.</returns>
        public static Mead FromMash(int mashHash) => All.FirstOrDefault(mead => mead.Mash.Name.GetStableHashCode() == mashHash);

        private static List<Mead> FindAll()
        {
            return ZNetScene.instance.m_prefabs
                .Where(prefab => prefab != null)
                .Select(prefab => prefab.GetComponent<Fermenter>())
                .Where(fermenter => fermenter != null)
                .SelectMany(fermenter => fermenter.m_conversion)
                .Where(conversion => conversion.m_from != null && conversion.m_to != null)
                .GroupBy(conversion => conversion.m_to.name)
                .Select(group => group.First())
                .Select(conversion => new Mead(conversion.m_to.gameObject, new Dish(conversion.m_from.gameObject, Dishes.RecipesFor(conversion.m_from)), Mathf.Max(1, conversion.m_producedItems)))
                .OrderBy(mead => ShareSources.TitleOf(mead.Item))
                .ToList();
        }
    }

    internal sealed class MeadShares : IShareSource, IRecipeSource
    {
        public string Heading => "What to brew";

        public IReadOnlyList<ShareKind> Kinds => Meads.All.Select(mead => new ShareKind(mead.Name, mead.Item)).ToList();

        public string ProblemOf(CommanderTable table, SettlerRecord settler, string kind)
        {
            Mead mead = Meads.Find(kind);
            return mead == null ? "Not in the game any more" : BrewerJob.ProblemOf(table, settler, mead);
        }

        public string DescribeCost(string kind) => RecipeText.Of(Meads.Find(kind));

        public bool IsOpen(CommanderTable table, string kind)
        {
            Mead mead = Meads.Find(kind);
            return mead != null && (ShareSources.IsKnown(mead.Item) || ShareSources.IsKnown(mead.Mash.Item) || mead.Mash.Ways.Any(DishShares.HasKnownIngredients));
        }
    }
}
