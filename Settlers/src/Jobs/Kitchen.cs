using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>What a cook can make now, with the stations of the town and what is in the chest.</summary>
    internal static class Kitchen
    {
        /// <summary>The flames of a fire that was lit now come a moment later.</summary>
        private const float SecondsUntilFlames = 3f;

        private static readonly Dictionary<Fireplace, float> s_litAt = new Dictionary<Fireplace, float>();

        /// <returns>Null when it can be made now.</returns>
        public static string ProblemOf(CommanderTable table, SettlerRecord settler, Dish dish)
        {
            Container chest = table.Objects.FindChest(settler.ChestId);
            List<string> problems = dish.Ways.Select(way => ProblemOf(table, chest, way)).ToList();
            return problems.Contains(null) ? null : problems.First();
        }

        public static CookingWay FindWay(CommanderTable table, Container chest, Dish dish) => dish.Ways.FirstOrDefault(way => ProblemOf(table, chest, way) == null);

        /// <returns>A station that is ready, or null.</returns>
        public static Component FindStation(CommanderTable table, Container chest, CookingWay way) => StationsFor(table, chest, way).FirstOrDefault(IsBurning);

        /// <returns>A cold fire below a station, with wood for it in the chest, or null.</returns>
        public static Fireplace FindColdFire(CommanderTable table, Container chest, CookingWay way)
        {
            return StationsFor(table, chest, way).Select(station => ColdFireAt(station, chest)).FirstOrDefault(fire => fire != null);
        }

        /// <summary>Call <see cref="ChestAccess.TryUse"/> first. It takes the game a moment to show the flames.</summary>
        public static void Light(Fireplace fire, Container chest)
        {
            const int burning = 1;
            ZNetView view = fire.GetComponent<ZNetView>();
            view.ClaimOwnership();
            if (FuelIn(fire) <= 0f && !fire.m_infiniteFuel && ChestAccess.TryTake(chest, fire.m_fuelItem.name, 1))
            {
                view.GetZDO().Set(ZDOVars.s_fuel, 1f);
            }

            view.GetZDO().Set(ZDOVars.s_state, burning);
            fire.m_fuelAddedEffects.Create(fire.transform.position, fire.transform.rotation);
            s_litAt.Keys.Where(old => old == null).ToList().ForEach(old => s_litAt.Remove(old));
            s_litAt[fire] = Time.time;
        }

        /// <returns>How many portions there is enough of everything for.</returns>
        public static int CountPortions(Container chest, CookingWay way)
        {
            IEnumerable<int> portions = way.Ingredients.Select(part => ChestAccess.CountPrefab(chest, part.Key) / part.Value);
            int possible = way.NeedsOnlyOne ? portions.DefaultIfEmpty(0).Max() : portions.DefaultIfEmpty(0).Min();
            return Mathf.Min(way.MostPortions, possible);
        }

        /// <summary>Call <see cref="ChestAccess.TryUse"/> first.</summary>
        public static bool TryTakeIngredients(Container chest, CookingWay way, int portions)
        {
            if (portions == 0 || CountPortions(chest, way) < portions)
            {
                return false;
            }

            IEnumerable<KeyValuePair<string, int>> parts = way.NeedsOnlyOne
                ? way.Ingredients.Where(part => ChestAccess.CountPrefab(chest, part.Key) >= part.Value * portions).Take(1)
                : way.Ingredients;
            parts.ToList().ForEach(part => ChestAccess.TryTake(chest, part.Key, part.Value * portions));
            return true;
        }

        /// <summary>Puts wood in an oven that is cold.</summary>
        public static void AddFuel(Component station, Container chest)
        {
            if (station is CookingStation stove && stove.m_useFuel && FuelIn(stove) <= 0f && ChestAccess.TryTake(chest, stove.m_fuelItem.name, 1))
            {
                ZNetView view = stove.GetComponent<ZNetView>();
                view.ClaimOwnership();
                view.GetZDO().Set(ZDOVars.s_fuel, 1f);
            }
        }

        private static string ProblemOf(CommanderTable table, Container chest, CookingWay way)
        {
            bool isStationHere = way.IsRecipe ? table.Objects.CraftingStations.Any(station => station.m_name == way.Station) : StovesFor(table, way).Any();
            if (!isStationHere)
            {
                return $"Needs {way.StationTitle} in the town";
            }

            if (CountPortions(chest, way) == 0)
            {
                return $"The chest needs {DescribeIngredients(way)}";
            }

            if (!StationsFor(table, chest, way).Any())
            {
                return way.IsRecipe ? $"{way.StationTitle} must have level {way.StationLevel}" : $"{way.StationTitle} needs wood in the chest";
            }

            bool canCook = FindStation(table, chest, way) != null || FindColdFire(table, chest, way) != null;
            return canCook ? null : $"The fire below the {way.StationTitle} cannot burn: it needs fuel in the chest, a roof, and a way out for the smoke";
        }

        /// <summary>Good enough for the dish, burning or not.</summary>
        private static IEnumerable<Component> StationsFor(CommanderTable table, Container chest, CookingWay way)
        {
            return way.IsRecipe
                ? table.Objects.CraftingStations.Where(station => station.m_name == way.Station && station.GetLevel() >= way.StationLevel)
                : StovesFor(table, way).Where(stove => HasFuel(stove, chest)).Cast<Component>();
        }

        private static bool IsBurning(Component station)
        {
            bool isWarm = station is CookingStation stove
                ? !stove.m_requireFire || GameAccess.IsFireLit(stove)
                : !(station is CraftingStation other) || !other.m_craftRequireFire || EffectArea.IsPointPlus025InsideBurningArea(other.transform.position);
            return isWarm || FiresAt(station).Any(IsJustLit);
        }

        /// <summary>The work of a long absence is done at once, without waiting for the flames.</summary>
        private static bool IsJustLit(Fireplace fire) => s_litAt.TryGetValue(fire, out float time) && Time.time - time < SecondsUntilFlames;

        private static Fireplace ColdFireAt(Component station, Container chest) => FiresAt(station).FirstOrDefault(fire => CanLight(fire, chest));

        /// <returns>The nearest first.</returns>
        private static IEnumerable<Fireplace> FiresAt(Component station)
        {
            const float reach = 1.5f;
            const float below = 1f;
            Vector3 middle = station.transform.position + Vector3.down * below * 0.5f;
            return Physics.OverlapSphere(middle, reach, LayerMask.GetMask("piece", "piece_nonsolid", "Default"))
                .Select(part => part.GetComponentInParent<Fireplace>())
                .Where(fire => fire != null)
                .Distinct()
                .OrderBy(fire => Vector3.Distance(fire.transform.position, station.transform.position));
        }

        /// <summary>A fire that has fuel and was not turned off, but does not burn, has too much smoke. One in the rain would go out again at once.</summary>
        private static bool CanLight(Fireplace fire, Container chest)
        {
            const int turnedOff = 2;
            bool isOff = fire.m_canTurnOff && fire.GetComponent<ZNetView>().GetZDO().GetInt(ZDOVars.s_state, 1) == turnedOff;
            bool isEmpty = !fire.m_infiniteFuel && FuelIn(fire) <= 0f;
            bool canFill = !isEmpty || (fire.m_canRefill && fire.m_fuelItem != null && ChestAccess.CountPrefab(chest, fire.m_fuelItem.name) > 0);
            bool goesOut = fire.m_canTurnOff && GameAccess.IsWet(fire);
            return (isOff || isEmpty) && canFill && !goesOut;
        }

        private static float FuelIn(Fireplace fire) => fire.GetComponent<ZNetView>().GetZDO().GetFloat(ZDOVars.s_fuel);

        private static string DescribeIngredients(CookingWay way)
        {
            IEnumerable<string> parts = way.Ingredients.Select(part => $"{part.Value} {ShareSources.TitleOf(ObjectDB.instance.GetItemPrefab(part.Key))}");
            return string.Join(way.NeedsOnlyOne ? " or " : ", ", parts);
        }

        private static IEnumerable<CookingStation> StovesFor(CommanderTable table, CookingWay way) => table.Objects.CookingStations.Where(stove => Utils.GetPrefabName(stove.gameObject) == way.Station);

        private static bool HasFuel(CookingStation stove, Container chest) => !stove.m_useFuel || FuelIn(stove) > 0f || ChestAccess.CountPrefab(chest, stove.m_fuelItem.name) > 0;

        private static float FuelIn(CookingStation stove) => stove.GetComponent<ZNetView>().GetZDO().GetFloat(ZDOVars.s_fuel);
    }
}
