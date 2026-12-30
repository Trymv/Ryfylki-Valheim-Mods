using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Some days a settler finds more, and some days less. The whole day has the same luck, so nothing must be saved.</summary>
    public static class DailyLuck
    {
        /// <summary>The best day gives this share more than an average one, and the worst day this share less.</summary>
        public const float LargestChange = 0.4f;

        /// <param name="settlerId">Each settler has other good days.</param>
        /// <param name="day">The number of the day in the world.</param>
        /// <returns>1 on average. Days in the middle are more common than very good or bad ones.</returns>
        public static float Of(long settlerId, long day)
        {
            ulong mixed = Mix((ulong)settlerId ^ Mix((ulong)day + 1UL));
            float first = (mixed & 0xFFFFFFUL) / (float)0xFFFFFF;
            float second = ((mixed >> 32) & 0xFFFFFFUL) / (float)0xFFFFFF;
            return 1f + (first + second - 1f) * LargestChange;
        }

        /// <param name="seconds">Of the world's clock, which starts at midnight.</param>
        public static float At(long settlerId, double seconds, double dayLength) => Of(settlerId, (long)Math.Floor(seconds / dayLength));

        /// <returns>From 0 to 1, all equally common, and always the same for this settler and day.</returns>
        public static float ShareOf(long settlerId, long day) => (Mix((ulong)day ^ Mix((ulong)settlerId + 1UL)) & 0xFFFFFFUL) / (float)0xFFFFFF;

        /// <summary>The well known "splitmix64", because neighbouring days must not look alike.</summary>
        private static ulong Mix(ulong value)
        {
            unchecked
            {
                ulong mixed = value + 0x9E3779B97F4A7C15UL;
                mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
                return mixed ^ (mixed >> 31);
            }
        }
    }
}
