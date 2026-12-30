using System;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>What settlers without a job pay for living in the town, and when.</summary>
    public static class TaxMath
    {
        private const int Fewest = 1;
        private const int Most = 10;

        /// <summary>A handful of berries.</summary>
        private const float WorstMeal = 25f;

        /// <summary>The comfort of a house with about everything in it.</summary>
        private const float BestComfort = 17f;

        /// <summary>1 would be a straight line. With more, only those who eat and live really well pay much.</summary>
        private const float Steepness = 2f;

        /// <summary>After they wake up. Everybody has another time, so they do not all run to the chest at once.</summary>
        private const float HoursToPay = 3f;

        /// <param name="mealValue">Of the last meal. 0 means hungry.</param>
        /// <param name="comfort">From 1.</param>
        /// <returns>In coins. Hungry settlers pay nothing.</returns>
        public static int CoinsFor(float mealValue, int comfort)
        {
            if (mealValue <= 0f)
            {
                return 0;
            }

            float food = Mathf.InverseLerp(WorstMeal, WorkMath.BestMeal, mealValue);
            float home = Mathf.InverseLerp(1f, BestComfort, comfort);
            float share = Mathf.Pow((food + home) * 0.5f, Steepness);
            return Fewest + (int)Math.Round((Most - Fewest) * share, MidpointRounding.AwayFromZero);
        }

        public static long DayOf(double seconds, double dayLength) => (long)Math.Floor(seconds / dayLength);

        /// <returns>When this settler pays on that day, in seconds of the world's clock.</returns>
        public static double TimeOf(long settlerId, long day, double dayLength) => DayPlan.Morning(day, DailyLuck.ShareOf(settlerId, day) * HoursToPay, dayLength);
    }
}
