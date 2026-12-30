using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Cooks the chosen dishes from what is in the own chest, and puts the food back there.</summary>
    internal sealed class CookJob : ShiftJob, IAbsentJob
    {
        private const float SecondsForStir = 2f;
        private const float StationDistance = 1.8f;

        /// <summary>For the ingredients and the way to the chest, when nobody sees the cook.</summary>
        private const float SecondsBetweenDishes = 6f;

        public override string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            return JobList.ChestProblem(table, settler) ?? (ShareSources.HasChosen(settler, SettlerJob.Cook) ? null : "Choose what to cook");
        }

        /// <summary>One dish after the other until the time, the ingredients or the room in the chest runs out.</summary>
        public override void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            Container chest = table.Objects.FindChest(settler.ChestId);
            float secondsLeft = workSeconds;
            bool isCooking = ChestAccess.TryUse(chest);
            while (isCooking && secondsLeft > 0f)
            {
                Dish dish = ChooseDish(table, settler, chest);
                CookingWay way = dish == null ? null : Kitchen.FindWay(table, chest, dish);
                int portions = way == null ? 0 : Kitchen.CountPortions(chest, way);
                isCooking = way != null && TryCook(settler, chest, dish, way, FindStationAway(table, chest, way), portions);
                if (isCooking)
                {
                    secondsLeft -= way.SecondsFor(portions) * Research.CraftTimeOf(table) + SecondsBetweenDishes;
                    ChestAccess.PutIn(chest, settler.Carried);
                    isCooking = settler.Carried.Count == 0;
                }
            }
        }

        /// <summary>A fire that was lit now only burns a moment later, but nobody sees that.</summary>
        public static Component FindStationAway(CommanderTable table, Container chest, CookingWay way)
        {
            Component burning = Kitchen.FindStation(table, chest, way);
            Fireplace cold = burning == null ? Kitchen.FindColdFire(table, chest, way) : null;
            if (cold != null)
            {
                Kitchen.Light(cold, chest);
            }

            return burning != null ? burning : cold;
        }

        protected override bool MustDeliver(SettlerMind mind) => mind.Settler.Carried.Count > 0;

        protected override Errand FindErrand(SettlerMind mind)
        {
            Container chest = mind.Table.Objects.FindChest(mind.Settler.ChestId);
            Dish dish = ChooseDish(mind.Table, mind.Settler, chest);
            CookingWay way = dish == null ? null : Kitchen.FindWay(mind.Table, chest, dish);
            Component station = way == null ? null : Kitchen.FindStation(mind.Table, chest, way);
            if (way == null)
            {
                IdleReason = DescribeProblem(mind.Table, mind.Settler);
                return null;
            }

            if (station == null)
            {
                return LightFire(chest, Kitchen.FindColdFire(mind.Table, chest, way));
            }

            int portions = Kitchen.CountPortions(chest, way);
            return new Errand
            {
                Place = station.transform.position,
                Focus = station.transform.position,
                Distance = StationDistance,
                IsAtHome = true,
                WalkStatus = "Going to cook",
                WorkStatus = $"Making {ShareSources.TitleOf(dish.Item)}",
                SecondsForEach = SecondsForStir,
                Times = Mathf.Max(1, Mathf.RoundToInt(way.SecondsFor(portions) * Research.CraftTimeOf(mind.Table) / SecondsForStir)),
                OnStart = () => LightOven(chest, station),
                OnDone = () => Cook(mind, chest, dish, way, station, portions),
            };
        }

        /// <summary>The flames need up to two seconds, and the dish comes after that.</summary>
        public static Errand LightFire(Container chest, Fireplace fire)
        {
            return new Errand
            {
                Place = fire.transform.position,
                Focus = fire.transform.position,
                Distance = StationDistance,
                IsAtHome = true,
                WalkStatus = "Going to light the fire",
                WorkStatus = "Lighting the fire",
                SecondsForEach = SecondsForStir,
                Times = 2,
                OnStart = () => TryLight(chest, fire),
                OnDone = () => { },
            };
        }

        private static void TryLight(Container chest, Fireplace fire)
        {
            if (fire != null && ChestAccess.TryUse(chest))
            {
                Kitchen.Light(fire, chest);
            }
        }

        /// <summary>What is wrong with the most wanted dish.</summary>
        private static string DescribeProblem(CommanderTable table, SettlerRecord settler)
        {
            string wanted = settler.SharesOf(SettlerJob.Cook).Amounts.OrderByDescending(share => share.Value).Select(share => share.Key).FirstOrDefault();
            Dish dish = wanted == null ? null : Dishes.Find(wanted);
            string problem = dish == null ? null : Kitchen.ProblemOf(table, settler, dish);
            return problem == null ? "Waiting for ingredients" : $"{ShareSources.TitleOf(dish.Item)}: {problem}";
        }

        /// <summary>The wood goes in first, so the oven burns while the food is inside.</summary>
        private static void LightOven(Container chest, Component station)
        {
            if (station != null && ChestAccess.TryUse(chest))
            {
                Kitchen.AddFuel(station, chest);
            }
        }

        private static void Cook(SettlerMind mind, Container chest, Dish dish, CookingWay way, Component station, int portions)
        {
            if (ChestAccess.TryUse(chest) && TryCook(mind.Settler, chest, dish, way, station, portions))
            {
                mind.Table.Save();
            }
        }

        private static bool TryCook(SettlerRecord settler, Container chest, Dish dish, CookingWay way, Component station, int portions)
        {
            bool isPossible = station != null && Kitchen.TryTakeIngredients(chest, way, portions);
            if (isPossible)
            {
                Kitchen.AddFuel(station, chest);
                Goods.Add(settler.Carried, dish.Name, way.Amount * portions);
            }

            return isPossible;
        }

        /// <summary>
        /// Food that goes in the oven uses up the dough, so the dough would always look too few and be made again and again.
        /// Each finished bread counts as a dough that was made.
        /// </summary>
        private static void CountDoughInFood(Dictionary<string, int> existing)
        {
            Dictionary<string, int> counted = new Dictionary<string, int>(existing);
            foreach (Dish food in counted.Keys.Select(Dishes.Find).Where(dish => dish != null))
            {
                foreach (string dough in food.Ways.Where(way => !way.IsRecipe).SelectMany(way => way.Ingredients).Select(part => part.Key).Distinct().Where(existing.ContainsKey))
                {
                    existing[dough] += counted[food.Name];
                }
            }
        }

        private static Dish ChooseDish(CommanderTable table, SettlerRecord settler, Container chest)
        {
            Dictionary<string, int> shares = settler.SharesOf(SettlerJob.Cook).Amounts;
            List<string> possible = shares.Where(share => share.Value > 0)
                .Select(share => Dishes.Find(share.Key))
                .Where(dish => dish != null && Kitchen.FindWay(table, chest, dish) != null)
                .Select(dish => dish.Name)
                .ToList();
            Container shared = table.Objects.FindChest(table.Record.FoodChestId);
            Dictionary<string, int> existing = shares.Keys.ToDictionary(name => name, name => ChestAccess.CountPrefab(chest, name) + (shared == chest ? 0 : ChestAccess.CountPrefab(shared, name)));
            CountDoughInFood(existing);
            return Dishes.Find(SharedChoice.Next(shares, existing, possible));
        }
    }
}
