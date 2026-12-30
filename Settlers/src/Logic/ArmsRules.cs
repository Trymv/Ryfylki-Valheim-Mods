using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>How long a call to arms works, and when the next one is possible. All times in seconds of the world.</summary>
    public static class ArmsRules
    {
        public const double SecondsOfFight = 180d;
        public const double SecondsOfRest = 300d;

        /// <summary>For a town that never called.</summary>
        public const double Never = double.NegativeInfinity;

        /// <returns>0 when the call is over.</returns>
        public static double SecondsLeft(double calledAt, double now) => Remaining(calledAt, now, SecondsOfFight);

        /// <summary>The rest begins when the call is over.</summary>
        /// <returns>0 when a new call is possible.</returns>
        public static double SecondsUntilReady(double calledAt, double now) => Remaining(calledAt, now, SecondsOfFight + SecondsOfRest);

        /// <param name="seconds">For example "2:05".</param>
        public static string Describe(double seconds)
        {
            const int secondsInMinute = 60;
            int whole = (int)Math.Ceiling(seconds);
            return $"{whole / secondsInMinute}:{whole % secondsInMinute:00}";
        }

        /// <summary>A call in the future means that the time of the world was set back, so it does not count.</summary>
        private static double Remaining(double calledAt, double now, double duration) => calledAt > now ? 0d : Math.Max(0d, calledAt + duration - now);
    }
}
