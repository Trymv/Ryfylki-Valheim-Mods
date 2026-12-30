using System;
using System.Collections.Generic;

namespace RyfylkiSettlers.Logic
{
    /// <summary>
    /// How far the settlers travel, and how fast. Each upgrade costs ten times what its boat does. Biomes without a boat have
    /// another way to travel.
    /// </summary>
    public static class TravelTiers
    {
        /// <summary>However long the way is, a little work is always done.</summary>
        private const float SmallestShare = 0.1f;
        private const float MetresInKilometre = 1000f;

        private static readonly TravelTier[] s_tiers =
        {
            new TravelTier(0, "On foot", 1500f, 0.3f),
            new TravelTier(1, "Raft", 2500f, 0.22f, ("Coins", 100), ("Wood", 200), ("LeatherScraps", 60), ("Resin", 60)),
            new TravelTier(2, "Karve", 3500f, 0.17f, ("Coins", 250), ("FineWood", 300), ("DeerHide", 100), ("Resin", 200), ("BronzeNails", 800)),
            new TravelTier(3, "Longship", 5000f, 0.13f, ("Coins", 500), ("FineWood", 400), ("DeerHide", 100), ("ElderBark", 400), ("IronNails", 1000)),
            new TravelTier(4, "Wolf Sled", 6500f, 0.105f, ("Coins", 1000), ("Wood", 200), ("BronzeNails", 100), ("WolfPelt", 100), ("Silver", 50)),
            new TravelTier(5, "Lox Caravan", 8000f, 0.088f, ("Coins", 2000), ("FineWood", 300), ("LoxPelt", 60), ("LinenThread", 200), ("BlackMetal", 50)),
            new TravelTier(6, "Dvergr Skiff", 10000f, 0.075f, ("Coins", 3500), ("YggdrasilWood", 400), ("ScaleHide", 100), ("Feathers", 200), ("Eitr", 50)),
            new TravelTier(7, "Drakkar", 13000f, 0.062f, ("Coins", 5000), ("FineWood", 500), ("YggdrasilWood", 250), ("CeramicPlate", 300), ("IronNails", 1000)),
            new TravelTier(8, "Moose Sleigh", float.PositiveInfinity, 0.05f, ("Coins", 7500), ("Frostwood", 500), ("MooseHide", 100), ("LinenThread", 200), ("Gold", 50)),
        };

        public static int Highest => s_tiers.Length - 1;

        public static IReadOnlyList<TravelTier> All => s_tiers;

        /// <param name="level">0 without any upgrade.</param>
        public static TravelTier At(int level) => s_tiers[Math.Max(0, Math.Min(level, Highest))];

        /// <returns>The first upgrade that reaches so far.</returns>
        public static TravelTier For(float distance) => Array.Find(s_tiers, tier => distance <= tier.Range);

        /// <returns>How much of a day is left for work after the way there and back, from 0 to 1.</returns>
        public static float ShareOfDay(int level, float distance) => Math.Max(SmallestShare, 1f - At(level).LossForKilometre * distance / MetresInKilometre);
    }

    public sealed class TravelTier
    {
        public TravelTier(int level, string name, float range, float lossForKilometre, params (string Item, int Amount)[] cost)
        {
            Level = level;
            Name = name;
            Range = range;
            LossForKilometre = lossForKilometre;
            Cost = cost;
        }

        /// <summary>Also the level of the biome whose boss must be dead.</summary>
        public int Level { get; }

        public string Name { get; }

        /// <summary>In metres from the edge of the town.</summary>
        public float Range { get; }

        public bool IsWholeMap => float.IsPositiveInfinity(Range);

        /// <summary>The part of the day that is lost for each 1000 m, such as 0.05.</summary>
        public float LossForKilometre { get; }

        public IReadOnlyList<(string Item, int Amount)> Cost { get; }
    }
}
