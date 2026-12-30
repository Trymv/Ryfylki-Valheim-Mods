using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Which things of a biome may go through portals after an upgrade.</summary>
    public static class PortalTiers
    {
        private const int Bars = 25;

        private static readonly PortalTier[] s_tiers =
        {
            new PortalTier(2, "Copper, tin and bronze", "TrophyTheElder", "Bronze", "Copper", "CopperOre", "CopperScrap", "Tin", "TinOre", "Bronze", "BronzeScrap", "chest_hildir1"),
            new PortalTier(3, "Iron", "TrophyBonemass", "Iron", "Iron", "IronOre", "IronScrap", "Ironpit"),
            new PortalTier(4, "Silver and dragon eggs", "TrophyDragonQueen", "Silver", "Silver", "SilverOre", "DragonEgg", "chest_hildir2"),
            new PortalTier(5, "Black metal", "TrophyGoblinKing", "BlackMetal", "BlackMetal", "BlackMetalScrap", "chest_hildir3"),
            new PortalTier(6, "Things of the dvergr", "TrophySeekerQueen", "Eitr", "DvergrNeedle", "MechanicalSpring"),
            new PortalTier(7, "Flametal", "TrophyFader", "FlametalNew", "Flametal", "FlametalNew", "FlametalOre", "FlametalOreNew", "CharredCogwheel"),
            new PortalTier(8, "Gold", "FrozenKingDrop", "Gold", "Gold", "GoldOre"),
        };

        public static int Highest => s_tiers.Length;

        /// <param name="rank">From 1.</param>
        public static PortalTier At(int rank) => s_tiers[rank - 1];

        /// <returns>The rank that lets an item through, or 0 when no upgrade does.</returns>
        public static int RankFor(string item) => Enumerable.Range(1, Highest).FirstOrDefault(rank => At(rank).Items.Contains(item));

        public sealed class PortalTier
        {
            public PortalTier(int biomeLevel, string title, string trophy, string bar, params string[] items)
            {
                BiomeLevel = biomeLevel;
                Title = title;
                Items = items;
                Cost = new[] { (trophy, 1), (bar, Bars) };
            }

            /// <summary>In <see cref="ResearchTiers"/>.</summary>
            public int BiomeLevel { get; }

            public string Title { get; }

            public IReadOnlyList<string> Items { get; }

            public IReadOnlyList<(string Item, int Amount)> Cost { get; }
        }
    }
}
