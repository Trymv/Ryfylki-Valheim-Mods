using System;
using System.Collections.Generic;

namespace RyfylkiSettlers.Logic
{
    /// <summary>What the upgrades of the professions cost, in things that belong to the profession.</summary>
    public static class ProfessionCosts
    {
        private const string Coins = "Coins";
        private const int CoinsForEachLevel = 25;

        private static readonly int[] s_efficiencyCoins = { 250, 500, 1000, 1750, 2500 };

        /// <summary>From level 2, one for each biome.</summary>
        private static readonly Dictionary<string, (string Item, int Amount)[]> s_levels = new Dictionary<string, (string Item, int Amount)[]>
        {
            ["Miner"] = new[] { ("Bronze", 20), ("Iron", 20), ("Silver", 20), ("BlackMetal", 20), ("Eitr", 20), ("FlametalNew", 20), ("Gold", 20) },
            ["Gatherer"] = new[] { ("Blueberries", 50), ("Thistle", 25), ("Obsidian", 25), ("Cloudberry", 50), ("MushroomMagecap", 25), ("Fiddleheadfern", 25), ("Lingonberry", 50) },
            ["Hunter"] = new[] { ("TrollHide", 25), ("Bloodbag", 25), ("WolfPelt", 25), ("LoxPelt", 15), ("ScaleHide", 25), ("AskHide", 25), ("MooseHide", 25) },
            ["Fisherman"] = new[] { ("FishingBaitForest", 20), ("FishingBaitSwamp", 20), ("FishingBaitCave", 20), ("FishingBaitPlains", 20), ("FishingBaitMistlands", 20), ("FishingBaitAshlands", 20), ("FishingBaitDeepNorth", 20) },
        };

        private static readonly Dictionary<string, (string Item, int Amount)[]> s_efficiency = new Dictionary<string, (string Item, int Amount)[]>
        {
            ["Miner"] = new[] { ("Bronze", 200), ("Iron", 200), ("Silver", 200), ("BlackMetal", 200), ("FlametalNew", 200) },
            ["Gatherer"] = new[] { ("Blueberries", 40), ("Thistle", 40), ("Cloudberry", 40), ("MushroomMagecap", 40), ("Fiddleheadfern", 40) },
            ["Hunter"] = new[] { ("DeerHide", 200), ("BjornHide", 100), ("WolfPelt", 150), ("LoxPelt", 100), ("AskHide", 150) },
            ["Fisherman"] = new[] { ("FishRaw", 30), ("Chitin", 40), ("SerpentScale", 20), ("FishAnglerRaw", 20), ("BonemawSerpentScale", 10) },
            ["Forester"] = new[] { ("Wood", 1000), ("FineWood", 1200), ("ElderBark", 1200), ("YggdrasilWood", 1200), ("Blackwood", 1200) },
            ["Farmer"] = new[] { ("Carrot", 40), ("Turnip", 40), ("Onion", 40), ("Barley", 80), ("MushroomJotunPuffs", 40) },
            ["Cook"] = new[] { ("Honey", 30), ("TurnipStew", 10), ("Sausages", 30), ("Bread", 30), ("MeatPlatter", 10) },
            ["Brewer"] = new[] { ("Honey", 40), ("Thistle", 40), ("Cloudberry", 40), ("Barley", 80), ("MushroomJotunPuffs", 40) },
        };

        public static int HighestEfficiency => s_efficiencyCoins.Length;

        /// <summary>Professions whose work does not depend on the biome have no levels.</summary>
        public static bool HasLevels(string profession) => s_levels.ContainsKey(profession);

        /// <param name="level">The new level, from 2.</param>
        public static IReadOnlyList<(string Item, int Amount)> ForLevel(string profession, int level) => new[] { (Coins, CoinsForEachLevel * (level - 1)), s_levels[profession][level - 2] };

        /// <param name="rank">The new rank, from 1.</param>
        public static IReadOnlyList<(string Item, int Amount)> ForEfficiency(string profession, int rank) => new[] { (Coins, s_efficiencyCoins[rank - 1]), s_efficiency[profession][rank - 1] };

        /// <summary>
        /// Until format 5 each level also made the work better. Professions without levels keep what was paid for them as ranks.
        /// </summary>
        public static int RankForOldLevel(string profession, int level) => HasLevels(profession) ? 0 : Math.Min(level - 1, HighestEfficiency);
    }
}
