using BepInEx.Configuration;
using Ryfylki.Shared;
using UnityEngine;

namespace RyfylkiCreative
{
    /// <summary>Everything that is saved in the settings file, and shown in the F7 menu.</summary>
    internal sealed class CreativeSettings
    {
        public const float SlowestFlying = 2f;
        public const float FastestFlying = 200f;

        private const string KeySection = "1. Keys";
        private const string CheatSection = "2. While cheats are on";
        private const string LimitSection = "3. Flying and limits";
        private const string InternalSection = "9. Internal";

        private readonly ConfigFile _config;

        public CreativeSettings(ConfigFile config)
        {
            _config = config;
            FlyKey = config.Bind(KeySection, "Fly", KeyCode.O, "Starts and stops flying, while cheats are on.");
            FasterKey = config.Bind(KeySection, "Fly faster", KeyCode.PageUp, "Raises the flying speed.");
            SlowerKey = config.Bind(KeySection, "Fly slower", KeyCode.PageDown, "Lowers the flying speed.");

            HasFreeBuilding = BindCheat("Free building", true, "Building and crafting cost nothing, need no crafting station, and everything is unlocked.");
            IsFlying = BindCheat("Flying", false, "Space goes up and left Ctrl goes down. Hold run to go faster. Turned off when you enter a world.");
            HasGodMode = BindCheat("God mode", false, "You cannot die.");
            HasUnlimitedStamina = BindCheat("Unlimited stamina", false, "Nothing uses stamina or eitr.");
            IsIgnoredByEnemies = BindCheat("Enemies ignore me", false, "Monsters do not see or hear you, and forget you if they were chasing you.");
            CanFlyThroughWalls = BindCheat("Fly through walls", false, "Only while flying. The ground still stops you.");
            HasNoWeightLimit = BindCheat("No weight limit", false, "You can carry any weight.");
            HasNoItemWear = BindCheat("No item wear", false, "Equipment you use does not wear out.");
            HasNoPowerCooldown = BindCheat("No power cooldown", false, "Forsaken powers can be used again at once.");
            KeepsSkills = BindCheat("Keep skills", false, "You lose no skill levels when you die.");

            FlyingSpeed = config.Bind(LimitSection, "Flying speed", 20f,
                new ConfigDescription("Metres per second. Running is 2.5 times faster.", new AcceptableValueRange<float>(SlowestFlying, FastestFlying), ServerSettings.OwnChoice));
            MaximumItems = config.Bind(LimitSection, "Maximum items", 1000,
                new ConfigDescription("Most items you can take with one click.", new AcceptableValueRange<int>(1, 5000)));
            MaximumMonsters = config.Bind(LimitSection, "Maximum monsters", 20,
                new ConfigDescription("Most monsters spawned with one click. Many at once make the game slow.", new AcceptableValueRange<int>(1, 100)));
            RemoveRadius = config.Bind(LimitSection, "Nearby distance", 30f,
                new ConfigDescription("How many metres around you 'Remove monsters', 'Remove items' and 'Repair everything' reach.", new AcceptableValueRange<float>(5f, 100f)));
            RemembersCheats = config.Bind(LimitSection, "Remember that cheats are on", true,
                new ConfigDescription("Turns cheats on when you enter a world, if they were on when this character left it.", null, ServerSettings.OwnChoice));

            FavouriteItems = config.Bind(InternalSection, "Favourite items", string.Empty, "Chosen in the item list.");
            RecentItems = config.Bind(InternalSection, "Recent items", string.Empty, "The last items taken from the item list.");
        }

        public ConfigEntry<KeyCode> FlyKey { get; }

        public ConfigEntry<KeyCode> FasterKey { get; }

        public ConfigEntry<KeyCode> SlowerKey { get; }

        public ConfigEntry<bool> HasFreeBuilding { get; }

        public ConfigEntry<bool> IsFlying { get; }

        public ConfigEntry<bool> HasGodMode { get; }

        public ConfigEntry<bool> HasUnlimitedStamina { get; }

        public ConfigEntry<bool> IsIgnoredByEnemies { get; }

        public ConfigEntry<bool> CanFlyThroughWalls { get; }

        public ConfigEntry<bool> HasNoWeightLimit { get; }

        public ConfigEntry<bool> HasNoItemWear { get; }

        public ConfigEntry<bool> HasNoPowerCooldown { get; }

        public ConfigEntry<bool> KeepsSkills { get; }

        public ConfigEntry<float> FlyingSpeed { get; }

        public ConfigEntry<int> MaximumItems { get; }

        public ConfigEntry<int> MaximumMonsters { get; }

        public ConfigEntry<float> RemoveRadius { get; }

        public ConfigEntry<bool> RemembersCheats { get; }

        public ConfigEntry<string> FavouriteItems { get; }

        public ConfigEntry<string> RecentItems { get; }

        /// <summary>Every player turns their own cheats on and off. The server decides who may use them, with the white list.</summary>
        private ConfigEntry<bool> BindCheat(string name, bool isOnFromStart, string description)
        {
            return _config.Bind(CheatSection, name, isOnFromStart, new ConfigDescription(description, null, ServerSettings.OwnChoice));
        }
    }
}
