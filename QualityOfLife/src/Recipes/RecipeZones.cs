using System.Collections.Generic;
using System.Linq;

namespace RyfylkiQualityOfLife.Recipes
{
    /// <summary>
    /// The zone that a recipe belongs to: the last one you must visit to get its ingredients. The game does not know this, so
    /// the materials are listed here by the names of their prefabs.
    /// </summary>
    internal static class RecipeZones
    {
        /// <summary>For recipes from other mods with materials that are not known here.</summary>
        public const Heightmap.Biome Unknown = Heightmap.Biome.None;

        private const int DeepestSearch = 4;

        /// <summary>In the order in which they are normally visited.</summary>
        private static readonly Heightmap.Biome[] s_order =
        {
            Heightmap.Biome.Meadows, Heightmap.Biome.BlackForest, Heightmap.Biome.Swamp, Heightmap.Biome.Ocean, Heightmap.Biome.Mountain,
            Heightmap.Biome.Plains, Heightmap.Biome.Mistlands, Heightmap.Biome.AshLands, Heightmap.Biome.DeepNorth, Unknown
        };

        private static readonly Dictionary<Heightmap.Biome, string> s_materials = new Dictionary<Heightmap.Biome, string>
        {
            [Heightmap.Biome.Meadows] = "Wood Stone Flint Resin LeatherScraps DeerHide DeerMeat RawMeat CookedMeat CookedDeerMeat NeckTail NeckTailGrilled Feathers Honey QueenBee "
                + "Raspberry Mushroom Dandelion HardAntler BeechSeeds Acorn BirchSeeds FishRaw FishCooked Fish1 FishingBait "
                + "TrophyBoar TrophyDeer TrophyDeerWhite TrophyNeck TrophyEikthyr FeastMeadows_Material",
            [Heightmap.Biome.BlackForest] = "RoundLog FineWood CopperOre Copper CopperScrap TinOre Tin Bronze BronzeNails BronzeScrap Coal SurtlingCore TrollHide BoneFragments GreydwarfEye "
                + "AncientSeed Blueberries MushroomYellow Thistle Carrot CarrotSeeds PineCone FirCone BjornHide BjornPaw BjornMeat CookedBjornMeat YmirRemains Thunderstone "
                + "Fish2 Fish5 FishingBaitForest SpiceForests CryptKey HildirKey_forestcrypt "
                + "TrophyBjorn TrophyGreydwarf TrophyGreydwarfBrute TrophyGreydwarfShaman TrophySkeleton TrophySkeletonPoison TrophySkeletonHildir TrophyForestTroll TrophyGhost "
                + "TrophyTheElder FeastBlackforest_Material",
            [Heightmap.Biome.Swamp] = "IronScrap IronOre Iron IronNails Ironpit Chain ElderBark Guck Ooze Bloodbag Entrails WitheredBone Root Turnip TurnipSeeds Sausages "
                + "Fish6 FishingBaitSwamp PungentPebbles PowderedDragonEgg CuredSquirrelHamstring FragrantBundle ScytheHandle "
                + "TrophyAbomination TrophyBlob TrophyBonemass TrophyDraugr TrophyDraugrElite TrophyDraugrFem TrophyLeech TrophySurtling TrophyWraith FeastSwamps_Material",
            [Heightmap.Biome.Ocean] = "Chitin SerpentScale SerpentMeat SerpentMeatCooked Fish3 Fish8 FishingBaitOcean FreshSeaweed SpiceOceans TrophySerpent FeastOceans_Material",
            [Heightmap.Biome.Mountain] = "SilverOre Silver Obsidian Crystal FreezeGland WolfPelt WolfFang WolfMeat CookedWolfMeat WolfClaw WolfHairBundle JuteRed DragonTear DragonEgg Onion "
                + "OnionSeeds Fish4_cave FishingBaitCave SpiceMountains HildirKey_mountaincave "
                + "TrophyCultist TrophyCultist_Hildir TrophyDragonQueen TrophyFenring TrophyFrostTroll TrophyHatchling TrophySGolem TrophyUlv TrophyWolf FeastMountains_Material",
            [Heightmap.Biome.Plains] = "BlackMetalScrap BlackMetal Barley BarleyFlour BarleyWine Flax LinenThread Needle LoxPelt LoxMeat CookedLoxMeat Cloudberry Tar Bread BreadDough "
                + "ChickenEgg CookedEgg ChickenMeat CookedChickenMeat GoblinTotem YagluthDrop UndeadBjornRibcage "
                + "Fish7 FishingBaitPlains SpicePlains HildirKey_plainsfortress "
                + "TrophyBjornUndead TrophyDeathsquito TrophyGoblin TrophyGoblinBrute TrophyGoblinBruteBrosBrute TrophyGoblinBruteBrosShaman TrophyGoblinKing TrophyGoblinShaman "
                + "TrophyGrowth TrophyLox FeastPlains_Material",
            [Heightmap.Biome.Mistlands] = "YggdrasilWood BlackMarble BlackCore Sap Eitr Softtissue Carapace Mandible Bilebag BlobVial Wisp JuteBlue ScaleHide RoyalJelly GiantBloodSack "
                + "DvergrNeedle DvergrKeyFragment DvergrKey MechanicalSpring MushroomJotunPuffs MushroomMagecap BugMeat CookedBugMeat HareMeat CookedHareMeat Lantern QueenDrop "
                + "Fish9 Fish12 FishAnglerRaw FishingBaitMistlands SpiceMistlands "
                + "TrophyDvergr TrophyGjall TrophyHare TrophySeeker TrophySeekerBrute TrophySeekerQueen TrophyTick FeastMistlands_Material",
            [Heightmap.Biome.AshLands] = "FlametalOre Flametal FlametalOreNew FlametalNew Blackwood Grausten SulfurStone MoltenCore AskHide AskBladder AsksvinMeat CookedAsksvinMeat AsksvinEgg "
                + "AsksvinCarrionNeck AsksvinCarrionPelvic AsksvinCarrionRibcage AsksvinCarrionSkull BonemawSerpentScale BonemawSerpentTooth BoneMawSerpentMeat CookedBoneMawSerpentMeat "
                + "CelestialFeather CeramicPlate CharcoalResin CharredBone CharredCogwheel Charredskull ProustitePowder Pot_Shard_Green Pot_Shard_Red MorgenHeart MorgenSinew "
                + "GemstoneBlue GemstoneGreen GemstoneRed ShieldCore FaderDrop FaderEmber Bell BellFragment DyrnwynBladeFragment DyrnwynHiltFragment DyrnwynTipFragment "
                + "MushroomSmokePuff Fiddleheadfern Vineberry VoltureEgg VoltureMeat CookedVoltureMeat Fish11 FishingBaitAshlands SpiceAshlands "
                + "TrophyAsksvin TrophyBlob_Lava TrophyBonemawSerpent TrophyCharredArcher TrophyCharredMage TrophyCharredMelee TrophyFader TrophyFallenValkyrie TrophyMorgen TrophyVolture "
                + "FeastAshlands_Material",
            [Heightmap.Biome.DeepNorth] = "GoldOre Gold Frostwood FirConeFrost FrozenFuel FrostCore Ice GlowWorm MooseHide MooseSinew MooseMeat CookedMooseMeat SmokedMooseMeat SealHide SealBlubber "
                + "CookedSealBlubber BarkaBranch WrithanRoots MoleClaws ElakingHairBundle Lingonberry Kale KaleSeeds Oat OatFlour OatSeeds OatMilk Poteitr PoteitrSeeds NornThread "
                + "OrbFrostFire OrbThunderBlood HatefulBlood Voidplasm Ectoplasm OozeMork CrownJewel MemorialCoal FrozenKingDrop BloodGoldKey Fish10 FishingBaitDeepNorth SpiceDeepNorth "
                + "TrophyBarka TrophyBlob_Frost TrophyBlob_Morkhalla TrophyElaking TrophyJotunWarrior TrophyJotunWitch TrophyMole TrophyMoose TrophySeal TrophyWrithan "
                + "FeastDeepNorth_Material"
        };

        private static readonly Dictionary<string, Heightmap.Biome> s_zoneOfMaterial = s_materials
            .SelectMany(zone => zone.Value.Split(' '), (zone, material) => new KeyValuePair<string, Heightmap.Biome>(material, zone.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        private static readonly Dictionary<Recipe, Heightmap.Biome> s_zoneOfRecipe = new Dictionary<Recipe, Heightmap.Biome>();

        public static IReadOnlyList<Heightmap.Biome> Order => s_order;

        public static string NameOf(Heightmap.Biome zone)
        {
            return zone == Unknown ? "Other" : Localization.instance.Localize("$biome_" + zone.ToString().ToLowerInvariant());
        }

        public static Heightmap.Biome Of(Recipe recipe)
        {
            if (!s_zoneOfRecipe.TryGetValue(recipe, out Heightmap.Biome zone))
            {
                zone = Find(recipe, 0);
                s_zoneOfRecipe[recipe] = zone;
            }

            return zone;
        }

        private static Heightmap.Biome Find(Recipe recipe, int depth)
        {
            if (s_zoneOfMaterial.TryGetValue(recipe.m_item.name, out Heightmap.Biome listed))
            {
                return listed;
            }

            List<Heightmap.Biome> zones = recipe.m_resources
                .Where(resource => resource.m_resItem != null && resource.m_amount > 0)
                .Select(resource => OfMaterial(resource.m_resItem.name, depth))
                .Where(zone => zone != Unknown)
                .OrderBy(PlaceInOrder).ToList();
            if (zones.Count == 0)
            {
                return Unknown;
            }

            return recipe.m_requireOnlyOneIngredient ? zones[0] : zones[zones.Count - 1];
        }

        /// <summary>A material that is not listed may be made from others, such as a sword that is made into a better one.</summary>
        private static Heightmap.Biome OfMaterial(string material, int depth)
        {
            if (s_zoneOfMaterial.TryGetValue(material, out Heightmap.Biome zone))
            {
                return zone;
            }

            Recipe source = depth >= DeepestSearch ? null : ObjectDB.instance.m_recipes.FirstOrDefault(recipe => recipe.m_item != null && recipe.m_item.name == material);
            return source == null ? Unknown : Find(source, depth + 1);
        }

        private static int PlaceInOrder(Heightmap.Biome zone) => System.Array.IndexOf(s_order, zone);
    }
}
