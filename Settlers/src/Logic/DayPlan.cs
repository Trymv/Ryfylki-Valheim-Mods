using System;

namespace RyfylkiSettlers.Logic
{
    public enum DayPart
    {
        Work,

        /// <summary>At home, but still awake.</summary>
        Evening,

        Sleep,
    }

    /// <summary>When settlers work and sleep.</summary>
    public static class DayPlan
    {
        private const float HoursInDay = 24f;
        private const float WakeUpHour = 6f;
        private const float HomeHour = 18f;
        private const float BedHour = 21f;

        /// <summary>The game's clock runs faster at night: the hours from 6:00 to 18:00 take the time from 0.15 to 0.85 of a day.</summary>
        private const double WorkStartShare = 0.15;
        private const double WorkEndShare = 0.85;

        /// <returns>A time after 6:00, in seconds of the world's clock.</returns>
        /// <param name="hours">Of the game's clock, up to 12.</param>
        public static double Morning(long day, float hours, double dayLength) => (day + WorkStartShare + hours / (HomeHour - WakeUpHour) * (WorkEndShare - WorkStartShare)) * dayLength;

        /// <summary>How much of a time is between 6:00 and 18:00.</summary>
        /// <param name="from">In seconds of the world's clock, which starts at midnight.</param>
        public static float DaylightSeconds(double from, double to, double dayLength)
        {
            double seconds = 0.0;
            for (long day = (long)(from / dayLength); day * dayLength < to; day++)
            {
                double start = Math.Max(from, (day + WorkStartShare) * dayLength);
                double end = Math.Min(to, (day + WorkEndShare) * dayLength);
                seconds += Math.Max(0.0, end - start);
            }

            return (float)seconds;
        }

        /// <param name="shareOfDay">From 0 at midnight to 1 at the next midnight.</param>
        public static DayPart At(float shareOfDay)
        {
            float hour = shareOfDay * HoursInDay;
            if (hour < WakeUpHour || hour >= BedHour)
            {
                return DayPart.Sleep;
            }

            return hour >= HomeHour ? DayPart.Evening : DayPart.Work;
        }
    }
}
