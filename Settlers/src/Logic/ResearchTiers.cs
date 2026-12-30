using System;
using System.Collections.Generic;

namespace RyfylkiSettlers.Logic
{
    /// <summary>What the levels of the professions need. Each level belongs to one biome and its boss.</summary>
    public static class ResearchTiers
    {
        private static readonly ResearchTier[] s_tiers =
        {
            new ResearchTier(1, "Meadows", "Eikthyr", 1),
            new ResearchTier(2, "Black Forest", "gd_king", 2),
            new ResearchTier(3, "Swamp", "Bonemass", 3),
            new ResearchTier(4, "Mountain", "Dragon", 4),
            new ResearchTier(5, "Plains", "GoblinKing", 5),
            new ResearchTier(6, "Mistlands", "SeekerQueen", 5),
            new ResearchTier(7, "Ashlands", "Fader", 5),
            new ResearchTier(8, "Deep North", "FrozenKing_p3", 5),
        };

        public static int Highest => s_tiers.Length;

        public static IReadOnlyList<ResearchTier> All => s_tiers;

        /// <param name="level">From 1.</param>
        public static ResearchTier At(int level) => s_tiers[Math.Max(1, Math.Min(level, Highest)) - 1];
    }

    public sealed class ResearchTier
    {
        public ResearchTier(int level, string biome, string boss, int townLevel)
        {
            Level = level;
            Biome = biome;
            Boss = boss;
            TownLevel = townLevel;
        }

        public int Level { get; }

        public string Biome { get; }

        /// <summary>The prefab of the boss that must be dead.</summary>
        public string Boss { get; }

        public int TownLevel { get; }
    }
}
