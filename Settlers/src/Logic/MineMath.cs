using System;

namespace RyfylkiSettlers.Logic
{
    /// <summary>
    /// How fast miners work. A vein is made of parts, and each part drops something when a player breaks it. A miner gets the same
    /// from each part several times before it is used up.
    /// </summary>
    public static class MineMath
    {
        /// <summary>From 6:00 to 18:00 without the breaks of a normal settler.</summary>
        public const float WorkSecondsEachDay = 840f;

        /// <summary>How often a miner gets what one part drops.</summary>
        /// <param name="parts">Of a whole vein.</param>
        /// <param name="times">How much more a miner gets than a player.</param>
        /// <param name="days">How long a whole vein lasts for a normal settler.</param>
        public static float FindsEachSecond(int parts, int times, float days) => parts * times / (Math.Max(0.1f, days) * WorkSecondsEachDay);

        public static float StonesEachSecond(float stonesEachDay) => stonesEachDay / WorkSecondsEachDay;

        /// <summary>How many times more stone than with the simplest pickaxe. The damage alone would make too little difference.</summary>
        /// <param name="toolTier">0 antler, 1 bronze, 2 iron, 3 black metal.</param>
        /// <param name="quality">From 1.</param>
        public static float StoneFactor(int toolTier, int quality)
        {
            const float forEachTier = 1.5f;
            const float forEachQuality = 0.1f;
            return (1f + Math.Max(0, toolTier) * forEachTier) * (1f + Math.Max(0, quality - 1) * forEachQuality);
        }
    }
}
