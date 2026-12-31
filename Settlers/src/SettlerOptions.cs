using BepInEx.Configuration;
using Ryfylki.Shared;
using UnityEngine;

namespace RyfylkiSettlers
{
    internal sealed class SettlerOptions
    {
        private const string Costs = "1. Costs";
        private const string City = "2. City";
        private const string Life = "3. Life of the settlers";
        private const string Fighting = "4. Fighting";
        private const string Trees = "5. Trees and foresters";
        private const string Outside = "6. Gatherers, hunters and fishermen";
        private const string Mines = "7. Mines";
        private const string ResearchSection = "8. Research and absence";
        private const string Internal = "9. Internal";
        private const int CurrentVersion = 7;

        private readonly ConfigFile _config;

        public SettlerOptions(ConfigFile config)
        {
            _config = config;
            HireCost = Number(Costs, "Coins for a settler", 50, 0, 1000, "For the first five settlers, and for bringing one back to life at the table. The next five cost twice as much, and so on.");
            GuardPay = Number(Costs, "Coins for a guard each day", 2, 0, 100, "Guards take it from the shared chest. Without pay they stay at home.");
            IsCityProtected = config.Bind(City, "Protect the city", true, "Monsters can only damage doors inside the town area.");
            IsSpawningStopped = config.Bind(City, "No monsters appear in the city", true, "Nothing spawns inside the town area, also not during raids. Raiders still come from outside.");
            DoMonstersAttackDoors = config.Bind(City, "Monsters go for doors", true, "Monsters that are chasing somebody in the town attack the doors in their way.");
            AreRaidsAtTowns = config.Bind(City, "Raids only come to towns", true, "Other bases are left alone. A raid never comes before 5 minutes after the last death of a player, and is larger in a town with a higher level.");
            DoesMerchantCome = config.Bind(City, "A merchant visits the town", true, "Comes with a cart for one day, and again after 3 to 5 days.");
            IsWholeTownLoaded = config.Bind(City, "Load the whole town", true, "While a player is in a town or within 50 m of it, all of it stays loaded, so settlers live and work also at the other end of a large town. Turn it off if a very large town costs too much performance.");
            FarthestWork = Decimal(City, "Farthest work area", 100f, 10f, 200f, "How many metres outside the town a work area may reach.");
            LargestWorkArea = Decimal(City, "Largest work area in square metres", 1600f, 100f, 3600f, "1600 is as much as 40 x 40 m, in any shape.");
            MealDays = Decimal(Life, "Days for each meal", 1f, 0.25f, 5f, "How long one piece of food lasts, in days of the game.");
            ComfortBonus = Decimal(Life, "Faster for each comfort level", 0.03f, 0f, 0.2f, "0.03 is 3% better for each level of comfort above 1 at the settler's bed.");
            WorkSeconds = Decimal(Life, "Seconds of work before a rest", 240f, 30f, 1200f, "Then settlers bring home what they have and rest in their house.");
            RestSeconds = Decimal(Life, "Seconds of rest", 120f, 0f, 1200f, "For a normal settler. Better food and more comfort make the rest shorter.");
            DoGuardsSleep = config.Bind(Life, "Guards sleep at night", false, "Otherwise they stay on duty day and night.");
            Health = Decimal(Fighting, "Health of a settler", 200f, 25f, 3000f, "Armour gives no more health, but stops damage as it does for players, half as well without research.");
            GuardHealth = Decimal(Fighting, "More health for guards", 150f, 0f, 3000f, "In addition to the normal health. For thralls too.");
            ArmsHealth = Decimal(Fighting, "More health during a call to arms", 150f, 0f, 3000f, "For everybody in the town, guards and thralls too.");
            ArmsDamage = Decimal(Fighting, "More damage during a call to arms", 0.15f, 0f, 5f, "0.15 is 15% more damage for everybody in the town, guards and thralls too.");
            Damage = Decimal(Fighting, "Damage of settlers", 0.25f, 0.05f, 5f, "1 is the full damage of the weapon.");
            ThrallDamage = Decimal(Fighting, "Damage of thralls", 0.5f, 0.05f, 5f, "0.5 is half the damage of a guard with the same weapon.");
            FleeHealth = Decimal(Fighting, "Flee below this health", 0.3f, 0f, 0.9f, "0.3 is 30% of the full health. Guards never flee.");
            DamageLog = config.Bind(Fighting, "Write damage to settlers in the log", true, "One line in BepInEx/LogOutput.log for each time that a settler is hurt.");
            HornKey = config.Bind(Fighting, "Key for the orders of the Thrall Horn", KeyCode.LeftAlt, "Hold it with the horn in your hand, and scroll. Other mods do not see this key while you hold the horn.");
            ReviveSeconds = Decimal(Fighting, "Seconds to revive a settler", 10f, 1f, 60f, "How long to hold the use key at a dead settler.");
            ReviveMinutes = Decimal(Fighting, "Minutes to revive a settler", 5f, 1f, 30f, "After this the body is gone, and only the table can bring the settler back.");
            SeedsPerTree = Decimal(Trees, "Seeds from each tree", 1.2f, 0f, 5f, "The average for trees that can be planted, also when a player fells them.");
            SaplingCare = Decimal(Trees, "Seconds saved by each visit to a sapling", 60f, 0f, 600f, "Foresters without other work take care of saplings, which then grow up earlier. Each sapling at most once a minute.");
            SecondsForFish = Decimal(Outside, "Seconds for a fish", 240f, 5f, 600f, "For a normal fisherman on an average day. Each fish needs a bait.");
            TripDistance = Decimal(Outside, "Farthest trip in metres", 500f, 100f, 2000f, "They only find what lives or grows in the biomes within this distance, and only where the boss is dead and their profession has the level.");
            PlantsEachDay = Decimal(Outside, "Plants each day", 34f, 1f, 300f, "For a normal settler on an average day. Better food and more comfort give more.");
            AnimalsEachDay = Decimal(Outside, "Animals each day", 5.5f, 0.5f, 150f, "For a normal settler on an average day.");
            StonesFromMine = Decimal(Mines, "Stone from a mine each day", 25f, 0f, 1000f, "On plain ground, for a normal settler with an antler pickaxe. Bronze gives 2.5 times as much, iron 4 and black metal 5.5, and each quality level 10% more.");
            VeinTimes = Number(Mines, "Times as much from a vein", 5, 1, 20, "How many times more a miner gets out of a vein than a player with a pickaxe. This is for stone. Of ore it is half as much, so 5 gives 2.5 times.");
            VeinDays = Decimal(Mines, "Days to use up a vein", 30f, 1f, 200f, "In days of the game, for a normal settler.");
            ShowMinesOnMap = config.Bind(Mines, "Show your mines on the map", false, new ConfigDescription("The mines that you have built. The picture of a mine on the right side of the large map also turns this on and off.", null, ServerSettings.OwnChoice));
            VeinChance = Decimal(Mines, "Underground veins in percent", 10f, 0f, 50f, "How many parts of the world, 64 x 64 m each, have a vein deep in the ground. A higher number also adds veins to places that were visited before.");
            MustBossesDie = config.Bind(ResearchSection, "Bosses must be dead", true, "Settlers only bring things from a biome, and professions and travel only rise to its level, after the boss of the biome is dead.");
            ResearchBonus = Decimal(ResearchSection, "Better for each research level", 0.1f, 0f, 1f, "0.1 is 10% more resources for each upgrade of a profession. For cooks it is 10% less craft time. Also for each upgrade of the damage of all settlers.");
            DoesWorkWhileAway = config.Bind(ResearchSection, "Work while nobody is near", true, "When you come back to a town, the work of the time without you is done at once. Settlers eat and guards are paid for that time too.");
            MostDaysAway = Decimal(ResearchSection, "Most days of work while nobody is near", 30f, 1f, 100f, "In days of the game. The rest of a longer absence is not counted.");
            UpdateOldSettings();
        }

        public ConfigEntry<bool> AreRaidsAtTowns { get; }

        public ConfigEntry<bool> DoesMerchantCome { get; }

        public ConfigEntry<bool> MustBossesDie { get; }

        public ConfigEntry<float> ResearchBonus { get; }

        public ConfigEntry<bool> DoesWorkWhileAway { get; }

        public ConfigEntry<float> MostDaysAway { get; }

        public ConfigEntry<float> SecondsForFish { get; }

        public ConfigEntry<float> TripDistance { get; }

        public ConfigEntry<float> PlantsEachDay { get; }

        public ConfigEntry<float> AnimalsEachDay { get; }

        public ConfigEntry<float> StonesFromMine { get; }

        public ConfigEntry<int> VeinTimes { get; }

        public ConfigEntry<float> VeinDays { get; }

        public ConfigEntry<bool> ShowMinesOnMap { get; }

        public ConfigEntry<float> VeinChance { get; }

        public ConfigEntry<int> HireCost { get; }

        public ConfigEntry<int> GuardPay { get; }

        public ConfigEntry<bool> IsCityProtected { get; }

        public ConfigEntry<bool> IsSpawningStopped { get; }

        public ConfigEntry<bool> DoMonstersAttackDoors { get; }

        public ConfigEntry<bool> IsWholeTownLoaded { get; }

        public ConfigEntry<float> FarthestWork { get; }

        public ConfigEntry<float> LargestWorkArea { get; }

        public ConfigEntry<float> MealDays { get; }

        public ConfigEntry<float> ComfortBonus { get; }

        public ConfigEntry<float> WorkSeconds { get; }

        public ConfigEntry<float> RestSeconds { get; }

        public ConfigEntry<bool> DoGuardsSleep { get; }

        public ConfigEntry<float> Health { get; }

        public ConfigEntry<float> GuardHealth { get; }

        public ConfigEntry<float> ArmsHealth { get; }

        /// <summary>1 is twice the damage.</summary>
        public ConfigEntry<float> ArmsDamage { get; }

        public ConfigEntry<float> Damage { get; }

        public ConfigEntry<float> ThrallDamage { get; }

        public ConfigEntry<float> FleeHealth { get; }

        public ConfigEntry<bool> DamageLog { get; }

        public ConfigEntry<KeyCode> HornKey { get; }

        public ConfigEntry<float> ReviveSeconds { get; }

        public ConfigEntry<float> ReviveMinutes { get; }

        public ConfigEntry<float> SeedsPerTree { get; }

        public ConfigEntry<float> SaplingCare { get; }

        private static void Replace(ConfigEntry<float> setting, float oldDefault)
        {
            bool isUnchanged = System.Math.Abs(setting.Value - oldDefault) < 0.001f;
            setting.Value = isUnchanged ? (float)setting.DefaultValue : setting.Value;
        }

        /// <summary>A settings file keeps the old normal values for ever, so they are changed once. What the player chose stays.</summary>
        private void UpdateOldSettings()
        {
            ConfigEntry<int> version = _config.Bind(Internal, "Settings version", 1, "Do not change this.");
            if (version.Value < CurrentVersion)
            {
                Replace(FarthestWork, 60f);
                Replace(Health, 300f);
                Replace(GuardHealth, 300f);
                Replace(StonesFromMine, 60f);
                Replace(StonesFromMine, 100f);
                Replace(SecondsForFish, 60f);
                Replace(SecondsForFish, 120f);
                Replace(AnimalsEachDay, 11f);
                Replace(VeinChance, 8f);
                Replace(VeinChance, 20f);
                VeinTimes.Value = VeinTimes.Value == 10 ? (int)VeinTimes.DefaultValue : VeinTimes.Value;
                version.Value = CurrentVersion;
            }
        }

        private ConfigEntry<int> Number(string section, string name, int value, int smallest, int largest, string description)
        {
            return _config.Bind(section, name, value, new ConfigDescription(description, new AcceptableValueRange<int>(smallest, largest)));
        }

        private ConfigEntry<float> Decimal(string section, string name, float value, float smallest, float largest, string description)
        {
            return _config.Bind(section, name, value, new ConfigDescription(description, new AcceptableValueRange<float>(smallest, largest)));
        }
    }
}
