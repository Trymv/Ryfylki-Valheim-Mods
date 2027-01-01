using System.Collections.Generic;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Upgrades for the whole town, besides the levels and ranks of the professions.</summary>
    public static class UpgradeCosts
    {
        private const string Coins = "Coins";

        private static readonly int[] s_staminaCoins = { 150, 350, 650, 1100, 1800 };

        private static readonly (string Item, int Amount)[] s_stamina = { ("Honey", 40), ("CarrotSoup", 20), ("Sausages", 40), ("OnionSoup", 20), ("LoxPie", 20) };

        public static readonly IReadOnlyList<(string Item, int Amount)> GuardBows = new[] { (Coins, 25) };

        public static readonly IReadOnlyList<(string Item, int Amount)> Scout = new[] { ("Bronze", 100), ("TrollHide", 50), (Coins, 250) };

        public static readonly IReadOnlyList<(string Item, int Amount)> CallToArms = new[] { ("Silver", 20), (Coins, 250) };

        public static readonly IReadOnlyList<(string Item, int Amount)> BruteTactics = new[] { ("TrophyGoblinBrute", 3), ("BlackMetal", 20) };

        public static readonly IReadOnlyList<(string Item, int Amount)> TrollTactics = new[] { (Coins, 50), ("TrophyFrostTroll", 3) };

        public static readonly IReadOnlyList<(string Item, int Amount)> Healer = new[] { (Coins, 2500), ("Cloudberry", 500), ("LoxPie", 50) };

        public static readonly IReadOnlyList<(string Item, int Amount)> BallistaDefence = new[] { (Coins, 2500), ("BlackMetal", 200), ("YggdrasilWood", 250), ("MechanicalSpring", 20) };

        /// <summary>Twice the area for the town.</summary>
        public static readonly IReadOnlyList<(string Item, int Amount)> Landnam = new[] { (Coins, 1000), ("Stone", 2000), ("Wood", 2000) };

        /// <summary>A great feast, which brings more settlers.</summary>
        public static readonly IReadOnlyList<(string Item, int Amount)> Veizla = new[] { (Coins, 3000), ("LoxPie", 50), ("HoneyGlazedChicken", 50), ("RoastedCrustPie", 50) };

        /// <summary>Coins and bars are the same for armour and damage.</summary>
        private static readonly int[] s_smithCoins = { 250, 350, 500, 750, 1000 };

        private static readonly (string Item, int Amount)[] s_smithBars = { ("Bronze", 20), ("Iron", 20), ("Silver", 20), ("BlackMetal", 30), ("FlametalNew", 50) };

        /// <summary>Hides and chains to fit the armour.</summary>
        private static readonly (string Item, int Amount)[] s_armour = { ("TrollHide", 20), ("Chain", 10), ("WolfPelt", 50), ("LoxPelt", 50), ("AskHide", 50) };

        /// <summary>Bones, teeth and needles for sharper weapons.</summary>
        private static readonly (string Item, int Amount)[] s_damage = { ("BoneFragments", 50), ("WitheredBone", 10), ("WolfFang", 20), ("Needle", 50), ("CharredBone", 50) };

        private static readonly (string Item, int Amount)[][] s_doors =
        {
            new[] { ("Bronze", 100), ("FineWood", 250) },
            new[] { ("Iron", 100), ("FineWood", 300) },
            new[] { ("Silver", 100), ("FineWood", 300) },
            new[] { ("BlackMetal", 150), ("FineWood", 500) },
            new[] { ("FlametalNew", 100), ("Iron", 100), ("Blackwood", 250) },
        };

        /// <summary>The first level needs none.</summary>
        private static readonly string[] s_defensiveBars = { null, "Bronze", "Iron", "Silver", "BlackMetal" };

        public static int HighestDoors => s_doors.Length;

        /// <param name="level">The new level, from 1.</param>
        public static IReadOnlyList<(string Item, int Amount)> ForDoors(int level) => s_doors[level - 1];

        public static int HighestDefensiveMeasures => s_defensiveBars.Length;

        /// <summary>For Defensive Measures. The coins rise by the same amount each time.</summary>
        /// <param name="level">The new level, from 1.</param>
        public static IReadOnlyList<(string Item, int Amount)> ForDefensiveMeasures(int level)
        {
            const int coinsForLevel = 100;
            const int wood = 200;
            const int stone = 200;
            const int bars = 10;
            string bar = s_defensiveBars[level - 1];
            List<(string Item, int Amount)> cost = new List<(string Item, int Amount)> { (Coins, coinsForLevel * level), ("Wood", wood), ("Stone", stone) };
            if (bar != null)
            {
                cost.Add((bar, bars));
            }

            return cost;
        }

        /// <summary>For the armour and for the damage of all settlers.</summary>
        public static int HighestSmith => s_smithCoins.Length;

        /// <param name="level">The new level, from 1.</param>
        public static IReadOnlyList<(string Item, int Amount)> ForArmour(int level) => ForSmith(level, s_armour);

        /// <param name="level">The new level, from 1.</param>
        public static IReadOnlyList<(string Item, int Amount)> ForDamage(int level) => ForSmith(level, s_damage);

        public static int HighestStamina => s_staminaCoins.Length;

        /// <param name="rank">The new rank, from 1.</param>
        public static IReadOnlyList<(string Item, int Amount)> ForStamina(int rank) => new[] { (Coins, s_staminaCoins[rank - 1]), s_stamina[rank - 1] };

        private static IReadOnlyList<(string Item, int Amount)> ForSmith(int level, (string Item, int Amount)[] materials) => new[] { (Coins, s_smithCoins[level - 1]), s_smithBars[level - 1], materials[level - 1] };
    }
}
