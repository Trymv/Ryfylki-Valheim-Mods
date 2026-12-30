using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Tells the player what must be in the chest of a settler to make something.</summary>
    internal static class RecipeText
    {
        public static string Of(Dish dish) => dish == null || dish.Ways.Count == 0 ? null : DescribeWays(dish);

        public static string Of(Mead mead)
        {
            if (mead == null)
            {
                return null;
            }

            string mash = ShareSources.TitleOf(mead.Mash.Item);
            string first = $"{mead.Amount} {ShareSources.TitleOf(mead.Item)} from one fermenter, with:\n- 1 {mash}";
            return mead.Mash.Ways.Count == 0 ? first : $"{first}\n\nThe brewer makes that too:\n{DescribeWays(mead.Mash)}";
        }

        public static string Of(SaplingKind kind) => kind == null ? null : $"Each needs {kind.SeedAmount} {ShareSources.TitleOf(kind.Seed)}";

        private static string DescribeWays(Dish dish) => string.Join("\n\nOr:\n", dish.Ways.Select(way => DescribeWay(dish, way)));

        private static string DescribeWay(Dish dish, CookingWay way)
        {
            string station = way.IsRecipe ? $"{way.StationTitle}, level {way.StationLevel}" : way.StationTitle;
            string heading = $"{way.Amount} {ShareSources.TitleOf(dish.Item)} ({station}):";
            string each = way.NeedsOnlyOne ? "\n  or " : "\n- ";
            string parts = "\n- " + string.Join(each, way.Ingredients.Select(DescribePart));
            string fire = way.NeedsFire ? "\nAlso wood, when the fire has gone out" : string.Empty;
            return $"{heading}{parts}{fire}";
        }

        /// <summary>Dough is made by the cook too, but only with a share of its own.</summary>
        private static string DescribePart(KeyValuePair<string, int> part)
        {
            string title = ShareSources.TitleOf(ObjectDB.instance.GetItemPrefab(part.Key));
            return $"{part.Value} {title}{(Dishes.Find(part.Key) == null ? string.Empty : " (also in the list of the cook)")}";
        }
    }
}
