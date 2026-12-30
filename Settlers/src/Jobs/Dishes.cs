using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>One way to make a dish: at a cauldron or table from a recipe, or over a fire or in an oven.</summary>
    internal sealed class CookingWay
    {
        /// <summary>The name of a crafting station, or the prefab of a cooking station.</summary>
        public string Station { get; set; }

        public string StationTitle { get; set; }

        public bool IsRecipe { get; set; }

        public int StationLevel { get; set; } = 1;

        /// <summary>Prefab names and amounts for one portion.</summary>
        public List<KeyValuePair<string, int>> Ingredients { get; set; }

        /// <summary>Any one of the ingredients is enough.</summary>
        public bool NeedsOnlyOne { get; set; }

        /// <summary>Otherwise it is made at a plain table.</summary>
        public bool NeedsFire { get; set; }

        /// <summary>How many one portion gives.</summary>
        public int Amount { get; set; } = 1;

        /// <summary>For one portion of a recipe, or for all portions that are in the oven at the same time.</summary>
        public float Seconds { get; set; }

        /// <param name="portions">How many are made at once.</param>
        public float SecondsFor(int portions) => IsRecipe ? Seconds * portions : Seconds;

        public int MostPortions { get; set; } = 1;
    }

    internal sealed class Dish
    {
        public Dish(GameObject item, List<CookingWay> ways)
        {
            Item = item;
            Ways = ways;
        }

        public GameObject Item { get; }

        public List<CookingWay> Ways { get; }

        public string Name => Item.name;

        /// <summary>False for dough and other things that must go in the oven.</summary>
        public bool IsReadyToEat => FoodStore.IsFood(Item.GetComponent<ItemDrop>().m_itemData);
    }

    /// <summary>All food that the game and other mods know how to make.</summary>
    internal static class Dishes
    {
        /// <summary>As long as a player needs at a cauldron or a table, with the stirring of the cook.</summary>
        private const float SecondsForRecipe = 4f;
        private const int PortionsOfRecipe = 3;

        private static ObjectDB s_items;
        private static List<Dish> s_all = new List<Dish>();

        public static IReadOnlyList<Dish> All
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

        public static Dish Find(string name) => All.FirstOrDefault(dish => dish.Name == name);

        /// <summary>For things that are not food, such as what goes into a fermenter.</summary>
        public static List<CookingWay> RecipesFor(ItemDrop item)
        {
            return ObjectDB.instance.m_recipes
                .Where(recipe => recipe != null && recipe.m_enabled && recipe.m_item != null && recipe.m_item.name == item.name && recipe.m_craftingStation != null)
                .Where(recipe => recipe.m_resources.All(part => part.m_resItem != null))
                .Select(MakeWay)
                .ToList();
        }

        private static List<Dish> FindAll()
        {
            List<(GameObject Item, CookingWay Way)> cooked = FindConversions();
            HashSet<string> halfMade = new HashSet<string>(cooked.SelectMany(found => found.Way.Ingredients).Select(part => part.Key));
            return FindRecipes(halfMade)
                .Concat(cooked)
                .GroupBy(found => found.Item)
                .Select(group => new Dish(group.Key, group.Select(found => found.Way).ToList()))
                .OrderBy(dish => ShareSources.TitleOf(dish.Item))
                .ToList();
        }

        private static List<(GameObject Item, CookingWay Way)> FindConversions()
        {
            List<(GameObject Item, CookingWay Way)> found = new List<(GameObject Item, CookingWay Way)>();
            foreach (CookingStation station in ZNetScene.instance.m_prefabs.Where(prefab => prefab != null).Select(prefab => prefab.GetComponent<CookingStation>()).Where(station => station != null))
            {
                foreach (CookingStation.ItemConversion conversion in station.m_conversion.Where(conversion => conversion.m_from != null && conversion.m_to != null && FoodStore.IsFood(conversion.m_to.m_itemData)))
                {
                    found.Add((conversion.m_to.gameObject, new CookingWay
                    {
                        Station = station.name,
                        StationTitle = Localization.instance.Localize(station.m_name),
                        Ingredients = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(conversion.m_from.name, 1) },
                        Seconds = conversion.m_cookTime,
                        MostPortions = Mathf.Max(1, station.m_slots.Length),
                        NeedsFire = station.m_useFuel || station.m_requireFire,
                    }));
                }
            }

            return found;
        }

        private static IEnumerable<(GameObject Item, CookingWay Way)> FindRecipes(HashSet<string> halfMade)
        {
            return s_items.m_recipes
                .Where(recipe => recipe != null && recipe.m_enabled && recipe.m_item != null && recipe.m_craftingStation != null)
                .Where(recipe => FoodStore.IsFood(recipe.m_item.m_itemData) || halfMade.Contains(recipe.m_item.name))
                .Where(recipe => recipe.m_resources.All(part => part.m_resItem != null))
                .Select(recipe => (recipe.m_item.gameObject, MakeWay(recipe)));
        }

        private static CookingWay MakeWay(Recipe recipe)
        {
            return new CookingWay
            {
                Station = recipe.m_craftingStation.m_name,
                StationTitle = Localization.instance.Localize(recipe.m_craftingStation.m_name),
                IsRecipe = true,
                StationLevel = recipe.m_minStationLevel,
                Ingredients = recipe.m_resources.Where(part => part.m_amount > 0).Select(part => new KeyValuePair<string, int>(part.m_resItem.name, part.m_amount)).ToList(),
                NeedsOnlyOne = recipe.m_requireOnlyOneIngredient,
                Amount = Mathf.Max(1, recipe.m_amount),
                Seconds = SecondsForRecipe,
                MostPortions = PortionsOfRecipe,
                NeedsFire = recipe.m_craftingStation.m_craftRequireFire,
            };
        }
    }

    internal sealed class DishShares : IShareSource, IRecipeSource
    {
        public string Heading => "What to cook";

        public IReadOnlyList<ShareKind> Kinds => Dishes.All.Select(dish => new ShareKind(dish.Name, dish.Item)).ToList();

        public string ProblemOf(CommanderTable table, SettlerRecord settler, string kind)
        {
            Dish dish = Dishes.Find(kind);
            return dish == null ? "Not in the game any more" : Kitchen.ProblemOf(table, settler, dish);
        }

        public string DescribeCost(string kind) => RecipeText.Of(Dishes.Find(kind));

        public bool IsOpen(CommanderTable table, string kind)
        {
            Dish dish = Dishes.Find(kind);
            return dish != null && (ShareSources.IsKnown(dish.Item) || dish.Ways.Any(HasKnownIngredients));
        }

        public static bool HasKnownIngredients(CookingWay way)
        {
            IEnumerable<bool> known = way.Ingredients.Select(part => ShareSources.IsKnown(ObjectDB.instance.GetItemPrefab(part.Key)));
            return way.NeedsOnlyOne ? known.Any(isKnown => isKnown) : known.All(isKnown => isKnown);
        }
    }
}
