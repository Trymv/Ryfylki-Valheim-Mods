using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Something that the merchant can have. The price is what players pay for one.</summary>
    public sealed class Ware
    {
        public Ware(string item, int level, int price, int most, bool isRare = false)
        {
            Item = item;
            Level = level;
            Price = price;
            Most = most;
            IsRare = isRare;
        }

        public string Item { get; }

        /// <summary>Of the biome, as in <see cref="ResearchTiers"/>.</summary>
        public int Level { get; }

        public int Price { get; }

        /// <summary>That can be traded in one visit.</summary>
        public int Most { get; }

        /// <summary>Ores and others that are hard to get.</summary>
        public bool IsRare { get; }

        /// <summary>What the merchant pays for one.</summary>
        public int Payment => Math.Max(1, Price * 3 / 10);
    }

    /// <summary>What the merchant brings and wants. The same number always gives the same goods, so all players see the same.</summary>
    public static class MerchantGoods
    {
        private const int OffersEachLevel = 3;
        private const int WishesEachLevel = 3;
        private const double RareOfferChance = 0.3d;
        private const double RareWishChance = 0.5d;
        private const int FirstCoins = 100;
        private const int CoinsEachLevel = 50;

        private static readonly Ware[] s_all =
        {
            new Ware("LeatherScraps", 1, 3, 30),
            new Ware("DeerHide", 1, 5, 20),
            new Ware("Resin", 1, 1, 50),
            new Ware("Feathers", 1, 3, 40),
            new Ware("Honey", 1, 6, 15),
            new Ware("Flint", 1, 2, 30),
            new Ware("QueenBee", 1, 80, 1, true),
            new Ware("TrollHide", 2, 14, 10),
            new Ware("GreydwarfEye", 2, 3, 30),
            new Ware("CarrotSeeds", 2, 6, 15),
            new Ware("Thistle", 2, 6, 20),
            new Ware("FineWood", 2, 4, 40),
            new Ware("CopperOre", 2, 18, 10, true),
            new Ware("TinOre", 2, 16, 10, true),
            new Ware("Bloodbag", 3, 8, 15),
            new Ware("WitheredBone", 3, 14, 6),
            new Ware("Guck", 3, 10, 15),
            new Ware("TurnipSeeds", 3, 9, 15),
            new Ware("ElderBark", 3, 5, 40),
            new Ware("IronScrap", 3, 30, 10, true),
            new Ware("Chain", 3, 45, 3, true),
            new Ware("WolfPelt", 4, 16, 12),
            new Ware("Obsidian", 4, 8, 25),
            new Ware("FreezeGland", 4, 11, 12),
            new Ware("OnionSeeds", 4, 12, 15),
            new Ware("Crystal", 4, 14, 10),
            new Ware("SilverOre", 4, 38, 8, true),
            new Ware("LoxPelt", 5, 22, 10),
            new Ware("Needle", 5, 13, 15),
            new Ware("Barley", 5, 6, 40),
            new Ware("Flax", 5, 7, 40),
            new Ware("Cloudberry", 5, 4, 30),
            new Ware("BlackMetalScrap", 5, 42, 8, true),
            new Ware("Tar", 5, 25, 10, true),
            new Ware("Carapace", 6, 22, 12),
            new Ware("ScaleHide", 6, 20, 12),
            new Ware("Sap", 6, 20, 12),
            new Ware("YggdrasilWood", 6, 6, 40),
            new Ware("MushroomJotunPuffs", 6, 8, 20),
            new Ware("Softtissue", 6, 40, 8, true),
            new Ware("BlackCore", 6, 160, 1, true),
            new Ware("AskHide", 7, 26, 12),
            new Ware("Blackwood", 7, 7, 40),
            new Ware("SulfurStone", 7, 16, 12),
            new Ware("Vineberry", 7, 7, 20),
            new Ware("CharredBone", 7, 14, 15),
            new Ware("FlametalOreNew", 7, 65, 6, true),
            new Ware("MoltenCore", 7, 170, 1, true),
            new Ware("MooseHide", 8, 30, 12),
            new Ware("SealHide", 8, 28, 12),
            new Ware("GoldOre", 8, 80, 5, true),
        };

        public static IReadOnlyList<Ware> All => s_all;

        /// <summary>What the merchant brings along. The coins that players pay come in addition.</summary>
        /// <param name="level">Of the highest biome with a dead boss.</param>
        public static int CoinsAt(int level) => FirstCoins + CoinsEachLevel * level;

        public static List<Ware> Offers(int seed, int level) => Enumerable.Range(1, level).SelectMany(biome => Choose(seed, biome).Offers).ToList();

        /// <summary>Never something that the merchant sells in the same visit.</summary>
        public static List<Ware> Wishes(int seed, int level) => Enumerable.Range(1, level).SelectMany(biome => Choose(seed, biome).Wishes).ToList();

        /// <summary>Each biome by itself, so the goods stay when a boss dies during the visit.</summary>
        private static (List<Ware> Offers, List<Ware> Wishes) Choose(int seed, int biome)
        {
            const int farApart = 7919;
            Random dice = new Random(unchecked(seed * 31 + biome * farApart));
            List<Ware> mixed = s_all.Where(ware => ware.Level == biome).Select(ware => (Ware: ware, Place: dice.Next())).OrderBy(pair => pair.Place).Select(pair => pair.Ware).ToList();
            List<Ware> common = mixed.Where(ware => !ware.IsRare).ToList();
            List<Ware> rare = mixed.Where(ware => ware.IsRare).ToList();
            List<Ware> offers = common.Take(OffersEachLevel).ToList();
            List<Ware> wishes = common.Skip(OffersEachLevel).Take(WishesEachLevel).ToList();
            bool isRareOffered = dice.NextDouble() < RareOfferChance;
            bool isRareWished = dice.NextDouble() < RareWishChance;
            offers.AddRange(rare.Take(isRareOffered ? 1 : 0));
            wishes.AddRange(rare.Skip(isRareOffered ? 1 : 0).Take(isRareWished ? 1 : 0));
            return (offers, wishes);
        }
    }
}
