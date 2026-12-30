using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>Settlers who live in the town without a job pay for it each morning, more when they eat and live well.</summary>
    internal static class Tax
    {
        private const string Coins = "Coins";

        private static double Now => ZNet.instance.GetTimeSeconds();

        private static double DayLength => EnvMan.instance.m_dayLengthSec;

        public static long Today => TaxMath.DayOf(Now, DayLength);

        /// <returns>Why the settler pays nothing, or null.</returns>
        public static string Problem(CommanderTable table, SettlerRecord settler)
        {
            return JobList.CommonProblem(table, settler) ?? ChestProblem(table);
        }

        public static string ChestProblem(CommanderTable table) => table.Objects.FindChest(table.Record.FoodChestId) == null ? "The town needs a shared chest" : null;

        /// <summary>From the morning until it is paid. After an absence, the days before come first.</summary>
        public static bool IsDue(CommanderTable table, SettlerRecord settler)
        {
            const double longestGap = 60d;
            bool isCaughtUp = Now - settler.WorkedUntil < longestGap;
            return settler.TaxedDay < Today && isCaughtUp && Now >= TaxMath.TimeOf(settler.Id, Today, DayLength) && Problem(table, settler) == null;
        }

        public static int CoinsOf(CommanderTable table, SettlerRecord settler) => TaxMath.CoinsFor(settler.MealValue, Homes.ComfortOf(table.Objects.FindBed(settler.BedId)));

        /// <summary>Call <see cref="ChestAccess.TryUse"/> first.</summary>
        /// <returns>False when there is no room in the chest.</returns>
        public static bool TryPay(CommanderTable table, SettlerRecord settler, Container chest)
        {
            int coins = CoinsOf(table, settler);
            if (!TryPutIn(chest, coins))
            {
                return false;
            }

            settler.TaxedDay = Today;
            table.Save();
            return true;
        }

        /// <summary>For the mornings while nobody was near.</summary>
        public static void PayFor(CommanderTable table, SettlerRecord settler, WorkTime time)
        {
            Container chest = table.Objects.FindChest(table.Record.FoodChestId);
            for (long day = System.Math.Max(settler.TaxedDay + 1L, TaxMath.DayOf(time.Start, DayLength)); day <= TaxMath.DayOf(time.End, DayLength); day++)
            {
                double payTime = TaxMath.TimeOf(settler.Id, day, DayLength);
                if (payTime >= time.Start && payTime < time.End && ChestAccess.TryUse(chest) && TryPutIn(chest, CoinsOf(table, settler)))
                {
                    settler.TaxedDay = day;
                }
            }
        }

        /// <summary>For the page of a settler.</summary>
        public static string Describe(CommanderTable table, SettlerRecord settler, int comfort)
        {
            string problem = Problem(table, settler);
            if (problem != null)
            {
                return $"Pays nothing: {char.ToLowerInvariant(problem[0])}{problem.Substring(1)}";
            }

            string today = settler.TaxedDay >= Today ? "The next is tomorrow" : "Not paid today yet";
            return $"{TaxMath.CoinsFor(settler.MealValue, comfort)} coins each morning to the shared chest. {today}";
        }

        /// <returns>What all settlers without a job pay each day, as far as they are in the world now.</returns>
        public static int DailySum(CommanderTable table)
        {
            return table.Record.Settlers
                .Where(settler => settler.IsAlive && settler.Job == SettlerJob.None && settler.BedId != 0L)
                .Select(settler => (Settler: settler, Body: SettlerBody.Of(settler.Id)))
                .Where(known => known.Body != null)
                .Sum(known => TaxMath.CoinsFor(known.Settler.MealValue, known.Body.GetComponent<SettlerMind>().Comfort));
        }

        private static bool TryPutIn(Container chest, int coins)
        {
            Dictionary<string, int> money = new Dictionary<string, int> { [Coins] = Mathf.Max(0, coins) };
            ChestAccess.PutIn(chest, money);
            return !money.TryGetValue(Coins, out int left) || left < coins;
        }
    }
}
