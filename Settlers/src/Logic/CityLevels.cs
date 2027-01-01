using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    /// <summary>What each level of the commander table allows, and what it costs to reach it.</summary>
    public static class CityLevels
    {
        private static readonly CityLevel[] s_levels =
        {
            new CityLevel(1600f, 5),
            new CityLevel(3025f, 8, ("FineWood", 40), ("Bronze", 20)),
            new CityLevel(4900f, 12, ("RoundLog", 60), ("Iron", 30)),
            new CityLevel(7225f, 16, ("FineWood", 80), ("Silver", 30)),
            new CityLevel(10000f, 20, ("FineWood", 100), ("BlackMetal", 40)),
        };

        public static int Highest => s_levels.Length;

        /// <param name="level">From 1.</param>
        public static CityLevel At(int level) => s_levels[System.Math.Max(1, System.Math.Min(level, Highest)) - 1];
    }

    public sealed class CityLevel
    {
        public const float MoreLand = 2f;
        public const int MoreSettlers = 5;

        public CityLevel(float largestSize, int mostSettlers, params (string Item, int Amount)[] cost)
        {
            LargestSize = largestSize;
            MostSettlers = mostSettlers;
            Cost = cost;
        }

        /// <summary>In square metres, in any shape.</summary>
        public float LargestSize { get; }

        public int MostSettlers { get; }

        public IReadOnlyList<(string Item, int Amount)> Cost { get; }

        /// <summary>The two upgrades that make every level better.</summary>
        /// <param name="hasMoreLand">Twice the area.</param>
        /// <param name="hasMoreSettlers">Room for some more.</param>
        public CityLevel With(bool hasMoreLand, bool hasMoreSettlers)
        {
            return new CityLevel(LargestSize * (hasMoreLand ? MoreLand : 1f), MostSettlers + (hasMoreSettlers ? MoreSettlers : 0), Cost.ToArray());
        }
    }
}
