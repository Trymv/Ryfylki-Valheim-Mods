using System.IO;
using System.Linq;
using BepInEx.Configuration;
using Ryfylki.Shared;
using UnityEngine;

namespace RyfylkiUI
{
    internal enum BarText
    {
        Off,
        Left,
        Right
    }

    internal enum ScreenCorner
    {
        TopRight,
        TopLeft,
        BottomRight,
        BottomLeft
    }

    /// <summary>The settings of the mod. They show up in the F7 window by themselves. All of them belong to the player and never to a server.</summary>
    internal sealed class UiOptions
    {
        private const string Keys = "1. Keys";
        private const string Items = "2. Inventory and equipment";
        private const string Screen = "3. Health, buffs and items on the screen";
        private const string Bar = "4. Quick bar";
        private const float LongestWait = 3600f;
        private const string Map = "5. Mini map";

        private readonly ConfigFile _config;

        public UiOptions(ConfigFile config)
        {
            _config = config;
            bool isFirstStart = !File.Exists(config.ConfigFilePath);
            BindKeys();
            BindItems();
            BindScreen();
            BindQuickBar();
            BindMap();
            if (isFirstStart)
            {
                OldSettings.TakeOver(this);
            }
        }

        public ConfigEntry<KeyCode>[] PotionKeys { get; private set; }

        public ConfigEntry<KeyCode>[] ArrowKeys { get; private set; }

        public ConfigEntry<KeyCode> ArrowWheelKey { get; private set; }

        public ConfigEntry<bool> ButtonBar { get; private set; }

        public ConfigEntry<bool> ArmourSlots { get; private set; }

        public ConfigEntry<bool> BeltSlot { get; private set; }

        public ConfigEntry<bool> PotionSlots { get; private set; }

        public ConfigEntry<bool> ArrowSlots { get; private set; }

        public ConfigEntry<bool> PlayerPicture { get; private set; }

        public ConfigEntry<bool> Attributes { get; private set; }

        public ConfigEntry<bool> ArrowWheel { get; private set; }

        /// <summary>The bars, the buffs and the diamonds in the corner, in the place of what the game shows.</summary>
        public ConfigEntry<bool> OwnDisplay { get; private set; }

        public ConfigEntry<BarText> BarNumbers { get; private set; }

        public ConfigEntry<bool> HideEmptyEitr { get; private set; }

        public ConfigEntry<float> BarSize { get; private set; }

        public ConfigEntry<float> BuffIconSize { get; private set; }

        public ConfigEntry<float> CornerSize { get; private set; }

        public ConfigEntry<bool> QuickBar { get; private set; }

        public ConfigEntry<float> QuickBarSeconds { get; private set; }

        public ConfigEntry<float> QuickBarHiddenOpacity { get; private set; }

        public ConfigEntry<float> QuickBarSize { get; private set; }

        public ConfigEntry<float> MapSize { get; private set; }

        public ConfigEntry<ScreenCorner> MapCorner { get; private set; }

        public ConfigEntry<int> MapSideDistance { get; private set; }

        public ConfigEntry<int> MapEdgeDistance { get; private set; }

        private void BindKeys()
        {
            KeyCode[] potionKeys = { KeyCode.Y, KeyCode.U, KeyCode.I };
            KeyCode[] arrowKeys = { KeyCode.H, KeyCode.J, KeyCode.N };
            PotionKeys = potionKeys.Select((key, i) => _config.Bind(Keys, $"Potion {i + 1}", key, $"Drinks from potion slot {i + 1}.")).ToArray();
            ArrowKeys = arrowKeys.Select((key, i) => _config.Bind(Keys, $"Arrows {i + 1}", key, $"Uses the arrows or bolts in slot {i + 1}.")).ToArray();
            ArrowWheelKey = _config.Bind(Keys, "Change arrows", KeyCode.LeftAlt, "Hold and scroll while you aim or block with a bow or crossbow. With Quality of Life+ installed, the key of its tool menu is used instead.");
        }

        private void BindItems()
        {
            ButtonBar = Switch(Items, "Search and buttons", "A row above your items. The buttons need Quality of Life+.");
            ArmourSlots = Switch(Items, "Armour slots", "Own places in the character window for what you wear.");
            BeltSlot = Switch(Items, "Own slot for the strength belt", "Megingjord can be worn together with a Wisplight, a wishbone or similar.");
            PotionSlots = Switch(Items, "Potion slots", "Three places for potions, each with a key.");
            ArrowSlots = Switch(Items, "Arrow slots", "Three places for arrows or bolts, each with a key.");
            PlayerPicture = Switch(Items, "Picture of you", "Shows your character between the armour slots.");
            Attributes = Switch(Items, "Attributes", "A list with your health, armour, resistances and more beside the equipment.");
            ArrowWheel = Switch(Items, "Change arrows with the wheel", "Changes between the arrow slots while you aim or block.");
        }

        private void BindScreen()
        {
            OwnDisplay = Switch(Screen, "New look", "Bars for health, stamina and Eitr, buffs below them, and boss power, potions, arrows and food in the corner. Off: the look of the game.");
            BarNumbers = _config.Bind(Screen, "Numbers on the bars", BarText.Left, Describe("Shows how much you have of the most you can have.", null));
            HideEmptyEitr = Switch(Screen, "Hide Eitr when you have none", "The Eitr bar only shows after food or gear that gives Eitr.");
            BarSize = Decimal(Screen, "Size of the bars", 1f, 0.5f, 2f, "Compared to the normal size.");
            BuffIconSize = Decimal(Screen, "Buff icon size", 0.75f, 0.4f, 1.5f, "Compared to the size in the game.");
            CornerSize = Decimal(Screen, "Size of the diamonds", 1.1f, 0.5f, 2f, "Boss power, potions, arrows and food in the lower left corner.");
        }

        private void BindQuickBar()
        {
            QuickBar = Switch(Bar, "Quick bar at the bottom", "Moves the bar with keys 1 to 8 to the bottom of the screen, and always shows all places.");
            QuickBarSeconds = _config.Bind(Bar, "Hide after seconds", 0f, new ConfigDescription("The bar fades away when you have not used it for this long. 0: it always shows.", new AcceptableValueRange<float>(0f, LongestWait), ServerSettings.OwnChoice, SettingsMenu.TypedNumber));
            QuickBarHiddenOpacity = Decimal(Bar, "Opacity when hidden", 0f, 0f, 1f, "How well you still see the bar after it faded away. 0: not at all, 1: as clearly as before.");
            QuickBarSize = Decimal(Bar, "Size of the quick bar", 1f, 0.5f, 1.5f, "Compared to the normal size.");
        }

        private void BindMap()
        {
            MapSize = Decimal(Map, "Size of the mini map", 1f, 0.5f, 2.5f, "Compared to the normal size.");
            MapCorner = _config.Bind(Map, "Corner of the mini map", ScreenCorner.TopRight, Describe("Where the map stands.", null));
            MapSideDistance = Whole(Map, "Distance from the side", 40, 0, 1500, "From the left or right edge of the screen.");
            MapEdgeDistance = Whole(Map, "Distance from top or bottom", 40, 0, 800, "From the upper or lower edge of the screen.");
        }

        private ConfigEntry<bool> Switch(string section, string name, string description) => _config.Bind(section, name, true, Describe(description, null));

        private ConfigEntry<float> Decimal(string section, string name, float value, float smallest, float largest, string description)
        {
            return _config.Bind(section, name, value, Describe(description, new AcceptableValueRange<float>(smallest, largest)));
        }

        private ConfigEntry<int> Whole(string section, string name, int value, int smallest, int largest, string description)
        {
            return _config.Bind(section, name, value, Describe(description, new AcceptableValueRange<int>(smallest, largest)));
        }

        private static ConfigDescription Describe(string description, AcceptableValueBase allowed) => new ConfigDescription(description, allowed, ServerSettings.OwnChoice);
    }
}
