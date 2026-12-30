using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>How long a settler is away from the town, and how much of that time is work.</summary>
    public readonly struct TripTimes
    {
        public TripTimes(float awaySeconds, float workSeconds)
        {
            AwaySeconds = awaySeconds;
            WorkSeconds = workSeconds;
        }

        public float AwaySeconds { get; }

        public float WorkSeconds { get; }

        /// <summary>False when it is too late in the day, or too far.</summary>
        public bool IsPossible => WorkSeconds > 0f;
    }

    /// <summary>Settlers who leave the town must be back before 18:00.</summary>
    public static class TripPlan
    {
        /// <summary>The game's clock runs faster at night: the hours from 6:00 to 18:00 take the time from 0.15 to 0.85 of a day.</summary>
        private const double EveningShare = 0.85;
        private const float SecondsBeforeEvening = 60f;
        private const float ShortestWork = 90f;

        /// <summary>Those who work beside the town also rest a third of the time.</summary>
        public const float ShareOfWork = 2f / 3f;

        /// <param name="worldSeconds">The clock of the world, which starts at midnight.</param>
        /// <returns>0 in the evening.</returns>
        public static float SecondsUntilEvening(double worldSeconds, double dayLength)
        {
            double sinceMidnight = worldSeconds % dayLength;
            return (float)Math.Max(0.0, EveningShare * dayLength - sinceMidnight);
        }

        /// <summary>For looking around near the town.</summary>
        public static TripTimes Around(float secondsUntilEvening, float wantedSeconds)
        {
            float seconds = Math.Min(wantedSeconds, secondsUntilEvening - SecondsBeforeEvening);
            return new TripTimes(seconds, seconds >= Math.Min(ShortestWork, wantedSeconds) ? seconds : 0f);
        }

        /// <summary>For the rest of the day outside the town.</summary>
        public static TripTimes ForDay(float secondsUntilEvening) => ToMine(secondsUntilEvening, 1f);

        /// <summary>For the rest of the day in a mine.</summary>
        /// <param name="shareOfDay">What the way leaves for work, from 0 to 1.</param>
        public static TripTimes ToMine(float secondsUntilEvening, float shareOfDay)
        {
            float away = secondsUntilEvening - SecondsBeforeEvening;
            float work = away * shareOfDay;
            return new TripTimes(away, work >= ShortestWork ? work * ShareOfWork : 0f);
        }
    }
}
