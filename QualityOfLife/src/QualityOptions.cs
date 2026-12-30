using System.Collections.Generic;
using BepInEx.Configuration;
using Ryfylki.Shared;
using RyfylkiQualityOfLife.Building;
using RyfylkiQualityOfLife.Sizes;
using UnityEngine;

namespace RyfylkiQualityOfLife
{
    /// <summary>Every setting of the mod. The F7 window is made from these, so a new setting shows up there by itself.</summary>
    internal sealed class QualityOptions
    {
        private const string Keys = "1. Keys";
        private const string Chests = "2. Inventory and chests";
        private const string Sizes = "3. Stacks and sizes";
        public const string Containers = "3b. Chests, carts and boats";
        private const string Stations = "4. Crafting and stations";
        private const string Farming = "5. Farming and animals";
        private const string Players = "6. Player and combat";
        private const string Skill = "7. Skills and powers";
        private const string Travel = "8. Map and travel";
        private const string World = "9. World and comfort";
        private const string Strength = "9b. Strength of buildings";
        private const string Internal = "9. Internal";
        private const int CurrentVersion = 4;
        private const int VersionWithNewRoads = 3;
        private const float NewStoneSpeed = 0.3f;
        private const float NewDirtSpeed = 0.2f;

        /// <summary>What stone and dirt roads were from the start in settings version 1 and 2.</summary>
        private static readonly Vector2[] s_oldRoadSpeeds = { new Vector2(0.25f, 0.15f), new Vector2(0.4f, 0.25f) };

        private const float ChestFactor = 2f;
        private const float CartFactor = 2.5f;
        private const float BoatFactor = 3f;
        private const float WoodIncrease = 0.5f;
        private const float StoneIncrease = 3f;
        private const float IronIncrease = 0.25f;

        private const string WhenLoaded = " Counts for what is loaded after the change.";

        private readonly ConfigFile _config;

        public QualityOptions(ConfigFile config)
        {
            _config = config;
            BindKeys();
            BindChests();
            BindSizes();
            BindContainers();
            BindStations();
            BindFarming();
            BindPlayer();
            BindSkills();
            BindTravel();
            BindWorld();
            BindStrength();
            UpdateOldSettings();
        }

        public ConfigEntry<bool> StrongerBuildings { get; private set; }
        public ConfigEntry<bool> StandWindow { get; private set; }
        public IReadOnlyList<BuildingMaterial> BuildingMaterials { get; private set; }
        public ConfigEntry<KeyCode> StackKey { get; private set; }
        public ConfigEntry<KeyCode> RestockKey { get; private set; }
        public ConfigEntry<KeyCode> KeepKey { get; private set; }
        public ConfigEntry<KeyCode> FavouriteKey { get; private set; }
        public ConfigEntry<KeyCode> AutoShieldKey { get; private set; }
        public ConfigEntry<KeyCode>[] PotionKeys { get; private set; }
        public ConfigEntry<KeyCode>[] ArrowKeys { get; private set; }
        public ConfigEntry<KeyCode> ToolWheelKey { get; private set; }
        public ConfigEntry<KeyCode> DiveKey { get; private set; }
        public ConfigEntry<KeyCode> GraveKey { get; private set; }

        public ConfigEntry<bool> CraftFromChests { get; private set; }
        public ConfigEntry<bool> QuickStack { get; private set; }
        public ConfigEntry<bool> SharedChests { get; private set; }
        public ConfigEntry<bool> SortButtons { get; private set; }
        public ConfigEntry<bool> Favourites { get; private set; }
        public ConfigEntry<bool> ChestSearch { get; private set; }
        public ConfigEntry<bool> Restock { get; private set; }
        public ConfigEntry<int> RestockArrows { get; private set; }
        public ConfigEntry<int> RestockPotions { get; private set; }
        public ConfigEntry<int> RestockFood { get; private set; }
        public ConfigEntry<bool> ArmourSlots { get; private set; }
        public ConfigEntry<bool> BeltSlot { get; private set; }
        public ConfigEntry<bool> PotionSlots { get; private set; }
        public ConfigEntry<bool> ArrowSlots { get; private set; }
        public ConfigEntry<bool> TrashCan { get; private set; }
        public ConfigEntry<bool> PlayerPicture { get; private set; }
        public ConfigEntry<bool> AreaPickup { get; private set; }
        public ConfigEntry<float> AreaPickupRadius { get; private set; }
        public ConfigEntry<float> ChestRange { get; private set; }
        public ConfigEntry<float> VehicleDistance { get; private set; }

        public ConfigEntry<bool> ItemSizes { get; private set; }
        public ConfigEntry<int> BulkStackSize { get; private set; }
        public ConfigEntry<float> BulkWeight { get; private set; }
        public ConfigEntry<string> ExtraBulkItems { get; private set; }
        public ConfigEntry<float> OtherStackSize { get; private set; }
        public ConfigEntry<float> OtherWeight { get; private set; }
        public ConfigEntry<bool> ContainerSizes { get; private set; }
        public ContainerKind[] ContainerKinds { get; private set; }
        public ConfigEntry<bool> LightCarts { get; private set; }

        public ConfigEntry<bool> RepairAll { get; private set; }
        public ConfigEntry<bool> TimeLeft { get; private set; }
        public ConfigEntry<bool> FillStations { get; private set; }
        public ConfigEntry<bool> FillBallistas { get; private set; }
        public ConfigEntry<bool> LargerSmelters { get; private set; }
        public ConfigEntry<float> SmelterSize { get; private set; }
        public ConfigEntry<bool> SmeltersTake { get; private set; }
        public ConfigEntry<bool> SmeltersDeliver { get; private set; }
        public ConfigEntry<int> WoodToKeep { get; private set; }
        public ConfigEntry<int> CoalLimit { get; private set; }
        public ConfigEntry<bool> StationRange { get; private set; }
        public ConfigEntry<float> StationRangeFactor { get; private set; }
        public ConfigEntry<bool> UpgradeDistance { get; private set; }
        public ConfigEntry<float> UpgradeDistanceFactor { get; private set; }
        public ConfigEntry<bool> HotTubSwitch { get; private set; }
        public ConfigEntry<bool> FuelSwitches { get; private set; }
        public ConfigEntry<bool> RecipeSearch { get; private set; }
        public ConfigEntry<bool> RecipeZones { get; private set; }
        public ConfigEntry<bool> SmoothRecipeScroll { get; private set; }

        public ConfigEntry<int> RecipesPerScroll { get; private set; }

        public ConfigEntry<bool> ConsoleHelp { get; private set; }
        public ConfigEntry<string> ClosedRecipeZones { get; private set; }

        public ConfigEntry<bool> PlantGrid { get; private set; }
        public ConfigEntry<int> PlantColumns { get; private set; }
        public ConfigEntry<int> PlantRows { get; private set; }
        public ConfigEntry<bool> PlantOutline { get; private set; }
        public ConfigEntry<bool> RemovePlants { get; private set; }
        public ConfigEntry<bool> HarvestArea { get; private set; }
        public ConfigEntry<float> HarvestRadius { get; private set; }
        public ConfigEntry<bool> AnimalStatus { get; private set; }
        public ConfigEntry<bool> CalmTaming { get; private set; }
        public ConfigEntry<bool> AnimalsEatFromChests { get; private set; }
        public ConfigEntry<bool> LargerPens { get; private set; }
        public ConfigEntry<int> AnimalsPerPen { get; private set; }

        public ConfigEntry<bool> SwimWithTools { get; private set; }
        public ConfigEntry<bool> EquipAfterSwim { get; private set; }
        public ConfigEntry<bool> Diving { get; private set; }
        public ConfigEntry<int> BreathAtStart { get; private set; }
        public ConfigEntry<int> BreathAtMost { get; private set; }
        public ConfigEntry<float> UnderwaterSight { get; private set; }
        public ConfigEntry<bool> WaterSurface { get; private set; }
        public ConfigEntry<bool> FastSwimming { get; private set; }
        public ConfigEntry<float> FastSwimmingSpeed { get; private set; }
        public ConfigEntry<float> FastSwimmingStamina { get; private set; }
        public ConfigEntry<bool> SwimmingRest { get; private set; }
        public ConfigEntry<float> SwimmingRestDelay { get; private set; }
        public ConfigEntry<float> SwimmingRestSpeed { get; private set; }
        public ConfigEntry<bool> WalkOverweight { get; private set; }
        public ConfigEntry<float> OverweightSpeed { get; private set; }
        public ConfigEntry<bool> FreshFood { get; private set; }
        public ConfigEntry<bool> ToolWheel { get; private set; }
        public ConfigEntry<bool> ToolWheelAnywhere { get; private set; }
        public ConfigEntry<bool> GraveHelp { get; private set; }
        public ConfigEntry<bool> LowCrouch { get; private set; }
        public ConfigEntry<float> CrouchHeight { get; private set; }
        public ConfigEntry<bool> AutoShield { get; private set; }
        public ConfigEntry<bool> SlopeCombat { get; private set; }
        public ConfigEntry<bool> ToolAim { get; private set; }
        public ConfigEntry<bool> ArrowDisplay { get; private set; }
        public ConfigEntry<bool> ArrowWheel { get; private set; }
        public ConfigEntry<bool> ArrowRecovery { get; private set; }
        public ConfigEntry<float> ArrowRecoveryChance { get; private set; }

        public ConfigEntry<bool> KeepLevels { get; private set; }
        public ConfigEntry<bool> SkillGain { get; private set; }
        public ConfigEntry<float> SwimGain { get; private set; }
        public ConfigEntry<float> SneakGain { get; private set; }
        public ConfigEntry<bool> SwimStamina { get; private set; }
        public ConfigEntry<bool> PassivePowers { get; private set; }
        public ConfigEntry<float> EikthyrStamina { get; private set; }
        public ConfigEntry<float> ElderDamage { get; private set; }
        public ConfigEntry<float> ElderHealing { get; private set; }

        public ConfigEntry<bool> RoadSpeed { get; private set; }
        public ConfigEntry<float> StoneRoadSpeed { get; private set; }
        public ConfigEntry<float> DirtRoadSpeed { get; private set; }
        public ConfigEntry<bool> EasyStairs { get; private set; }
        public ConfigEntry<bool> PortalMap { get; private set; }
        public ConfigEntry<bool> PortalPins { get; private set; }
        public ConfigEntry<bool> VehiclePins { get; private set; }
        public ConfigEntry<bool> SmoothPortals { get; private set; }
        public ConfigEntry<bool> FastPortals { get; private set; }
        public ConfigEntry<bool> MapDragFix { get; private set; }
        public ConfigEntry<bool> WiderExploring { get; private set; }
        public ConfigEntry<float> LandExploring { get; private set; }
        public ConfigEntry<float> SeaExploring { get; private set; }
        public ConfigEntry<bool> Clock { get; private set; }
        public ConfigEntry<bool> ShareMap { get; private set; }

        public ConfigEntry<bool> EndlessFires { get; private set; }
        public ConfigEntry<bool> ClosingDoors { get; private set; }
        public ConfigEntry<float> DoorDelay { get; private set; }
        public ConfigEntry<bool> KeepDoorsOpen { get; private set; }
        public ConfigEntry<bool> DoubleDoors { get; private set; }
        public ConfigEntry<bool> SkipIntro { get; private set; }
        public ConfigEntry<bool> SmallIcons { get; private set; }
        public ConfigEntry<float> IconSize { get; private set; }
        public ConfigEntry<bool> EndlessOre { get; private set; }
        public ConfigEntry<bool> NoWeatherDamage { get; private set; }
        public ConfigEntry<bool> RemoveVehicles { get; private set; }

        public ConfigEntry<bool> AreaRepair { get; private set; }
        public ConfigEntry<float> AreaRepairRadius { get; private set; }
        public ConfigEntry<bool> BuildAtSpawn { get; private set; }
        public ConfigEntry<bool> QuickRest { get; private set; }
        public ConfigEntry<float> RestDelay { get; private set; }
        public ConfigEntry<bool> ComfortRange { get; private set; }
        public ConfigEntry<float> ComfortRangeFactor { get; private set; }
        public ConfigEntry<bool> ToolDurability { get; private set; }
        public ConfigEntry<float> ToolDurabilityFactor { get; private set; }
        public ConfigEntry<bool> MistRange { get; private set; }
        public ConfigEntry<float> MistRangeFactor { get; private set; }

        /// <summary>A changed default does not reach a settings file that exists already.</summary>
        private void UpdateOldSettings()
        {
            ConfigEntry<int> version = _config.Bind(Internal, "Settings version", 1, "Do not change this.");
            if (version.Value >= CurrentVersion)
            {
                return;
            }

            if (version.Value < VersionWithNewRoads)
            {
                UpdateRoadSpeeds(version.Value);
            }

            TakeOverContainerSizes();
            version.Value = CurrentVersion;
        }

        private void UpdateRoadSpeeds(int oldVersion)
        {
            Vector2 oldSpeeds = s_oldRoadSpeeds[Mathf.Clamp(oldVersion, 1, s_oldRoadSpeeds.Length) - 1];
            StoneRoadSpeed.Value = Mathf.Approximately(StoneRoadSpeed.Value, oldSpeeds.x) ? NewStoneSpeed : StoneRoadSpeed.Value;
            DirtRoadSpeed.Value = Mathf.Approximately(DirtRoadSpeed.Value, oldSpeeds.y) ? NewDirtSpeed : DirtRoadSpeed.Value;
        }

        /// <summary>Before version 4 there was one factor for the rows of all chests, one for carts and one for boats.</summary>
        private void TakeOverContainerSizes()
        {
            Dictionary<ContainerGroup, float> factors = new Dictionary<ContainerGroup, float>
            {
                { ContainerGroup.Chest, TakeOldValue("Chest size", ChestFactor) },
                { ContainerGroup.Cart, TakeOldValue("Cart size", CartFactor) },
                { ContainerGroup.Boat, TakeOldValue("Boat size", BoatFactor) }
            };
            ContainerSizes.Value = TakeOldValue("Change chest sizes", ContainerSizes.Value);
            foreach (ContainerKind kind in ContainerKinds)
            {
                kind.Rows.Value = kind.RowsTimes(factors[kind.Group]);
            }
        }

        /// <summary>Reads a setting that is not used any more and removes it from the file.</summary>
        private T TakeOldValue<T>(string name, T valueWhenMissing)
        {
            ConfigEntry<T> old = _config.Bind(Sizes, name, valueWhenMissing);
            T value = old.Value;
            _config.Remove(old.Definition);
            return value;
        }

        private void BindKeys()
        {
            StackKey = Key("Put away", KeyCode.P, "Puts items into nearby chests that already hold that type. Never from the hotbar.");
            RestockKey = Key("Restock", KeyCode.Alpha0, "Takes food, arrows and potions from nearby chests, for the types you carry.");
            KeepKey = Key("Never put away", KeyCode.K, "In the inventory, with the mouse on an item: this type is left alone by Put away, or not any more.");
            FavouriteKey = Key("Favourite", KeyCode.F, "In the inventory, with the mouse on an item: it is never put away, sorted, dropped or destroyed, or not any more.");
            AutoShieldKey = Key("Auto shield", KeyCode.L, "In the inventory, with the mouse on a shield: it is equipped together with one-handed weapons, or not any more.");
            PotionKeys = new[] { Key("Potion 1", KeyCode.Y, "Drinks from the first potion slot."), Key("Potion 2", KeyCode.U, "Drinks from the second potion slot."), Key("Potion 3", KeyCode.I, "Drinks from the third potion slot.") };
            ArrowKeys = new[] { Key("Arrows 1", KeyCode.H, "Uses the arrows or bolts in the first slot."), Key("Arrows 2", KeyCode.J, "Uses the arrows or bolts in the second slot."), Key("Arrows 3", KeyCode.N, "Uses the arrows or bolts in the third slot.") };
            ToolWheelKey = Key("Tool menu", KeyCode.LeftAlt, "Hold and scroll to choose an axe, pickaxe, hoe or cultivator. While you aim or block with a bow: change arrows. With a plant in hand: choose between one plant and an area. Add Shift for the width and Ctrl for the depth.");
            DiveKey = Key("Dive", KeyCode.LeftControl, "Press while swimming to go under water. Then swim where you look.");
            GraveKey = Key("Empty gravestone", KeyCode.Alpha9, "Takes everything from your gravestone when you are close to it.");
        }

        private void BindChests()
        {
            CraftFromChests = Switch(Chests, "Craft from chests", "Crafting, building and refuelling use materials from nearby chests.");
            QuickStack = Switch(Chests, "Put away in chests", "The key and the button that put items into nearby chests.");
            SharedChests = Switch(Chests, "Share open chests", "Several players can use the same chest, cart or boat at the same time. Only between players who have this mod.");
            SortButtons = OwnSwitch(Chests, "Sort buttons", "Buttons that sort the inventory and the open chest.");
            Favourites = OwnSwitch(Chests, "Favourite items", "Marked items are never put away, dropped or destroyed.");
            ChestSearch = OwnSwitch(Chests, "Search in chests", "A search in all nearby chests. Chests with the item are marked in the world.");
            Restock = Switch(Chests, "Restock from chests", "The key and the button that fill up food, arrows and potions.");
            RestockArrows = OwnNumber(Chests, "Arrows to carry", 100, 10, 500, "Restock fills each type of arrow up to this.");
            RestockPotions = OwnNumber(Chests, "Potions to carry", 10, 1, 50, "Restock fills each type of potion up to this.");
            RestockFood = OwnNumber(Chests, "Food to carry", 10, 1, 50, "Restock fills each type of food up to this.");
            ArmourSlots = OwnSwitch(Chests, "Armour slots", "Own places in the inventory for what you wear.");
            BeltSlot = OwnSwitch(Chests, "Own slot for the strength belt", "Megingjord can be worn together with a Wisplight, a wishbone or similar. Its slot is one of the armour slots.");
            PotionSlots = OwnSwitch(Chests, "Potion slots", "Three places for potions, each with a key.");
            ArrowSlots = OwnSwitch(Chests, "Arrow slots", "Three places for arrows or bolts, each with a key.");
            TrashCan = Switch(Chests, "Trash can", "Destroys the item you hold, after a warning.");
            PlayerPicture = OwnSwitch(Chests, "Picture of you", "Shows your character between the armour slots.");
            StandWindow = OwnSwitch(Chests, "Armour stand window", "The use key on an armour stand opens a window with its gear and yours. Swap or take single pieces or everything, give it weapons, and choose a pose. Off gives the game's own way with the number keys.");
            AreaPickup = Switch(Chests, "Pick up all of a type", "Shift while picking up an item takes all of the same type nearby.");
            AreaPickupRadius = Decimal(Chests, "Pick up distance", 10f, 2f, 20f, "How far the setting above reaches, in metres.");
            ChestRange = Decimal(Chests, "Chest distance", 20f, 5f, 60f, "How far away a chest can be and still count as nearby, in metres.");
            VehicleDistance = Decimal(Chests, "Put away in carts and boats", 4f, 0f, 60f, "How close you must be to a cart or boat before Put away uses it, in metres. 0 is never.");
        }

        private void BindSizes()
        {
            ItemSizes = Switch(Sizes, "Change stacks and weight", "Larger stacks and less weight for ores, metals, logs, stones and similar." + WhenLoaded);
            BulkStackSize = Number(Sizes, "Stack size of materials", 200, 50, 1000, "For ores, metals, logs, stones and similar.");
            BulkWeight = Decimal(Sizes, "Weight of materials", 0.5f, 0.05f, 1f, "0.5 is half the normal weight.");
            ExtraBulkItems = Text(Sizes, "More materials", string.Empty, "Other items to treat as materials, by the name they have in the game's files, with commas between. For example: Resin,Thistle.");
            OtherStackSize = Decimal(Sizes, "Stack size of other items", 1f, 1f, 10f, "Multiplies the stack size of every other item that can be stacked.");
            OtherWeight = Decimal(Sizes, "Weight of other items", 1f, 0.05f, 1f, "Multiplies the weight of every other item.");
            LightCarts = Switch(Sizes, "Carts ignore weight", "A full cart is as easy to pull as an empty one.");
        }

        private void BindContainers()
        {
            ContainerSizes = Switch(Containers, "Change chest sizes", "Uses the numbers below for chests, carts and boats. Off gives the game's own sizes. Nothing is lost when you make them smaller: what has no room gets extra rows.");
            ContainerKinds = ContainerKind.MakeAll();
            foreach (ContainerKind kind in ContainerKinds)
            {
                float factor = kind.Group == ContainerGroup.Boat ? BoatFactor : kind.Group == ContainerGroup.Cart ? CartFactor : ChestFactor;
                kind.Columns = Number(Containers, $"{kind.Name} columns", kind.NormalColumns, 1, ContainerKind.MostColumns, $"The game's own number is {kind.NormalColumns}.");
                kind.Rows = Number(Containers, $"{kind.Name} rows", kind.RowsTimes(factor), 1, ContainerKind.MostRows, $"The game's own number is {kind.NormalRows}.");
            }
        }

        private void BindStations()
        {
            RepairAll = Switch(Stations, "Repair everything at once", "One click repairs all that the station can repair.");
            TimeLeft = OwnSwitch(Stations, "Show time left and contents", "On smelters, kilns, fermenters, beehives, cooking stations and plants.", false);
            FillStations = Switch(Stations, "Fill with Shift", "Hold Shift while adding wood or ore to fill the smelter or kiln completely. Kilns take normal wood first and never fine wood.");
            FillBallistas = Switch(Stations, "Fill ballistas with Shift", "Shift and the use key load a ballista with all the missiles it has room for, from your inventory and nearby chests.");
            LargerSmelters = Switch(Stations, "Larger smelters and kilns", "They hold more ore and fuel." + WhenLoaded);
            SmelterSize = Decimal(Stations, "Smelter and kiln size", 2f, 1f, 10f, "Multiplies what smelters and kilns can hold.");
            SmeltersTake = Switch(Stations, "Smelters take from chests", "Smelters and kilns fetch fuel and ore from nearby chests.");
            SmeltersDeliver = Switch(Stations, "Smelters deliver to chests", "Finished goods go to a nearby chest that has room.");
            WoodToKeep = Number(Stations, "Wood kilns leave", 100, 0, 1000, "Kilns stop taking wood from chests when this much is left in them.");
            CoalLimit = Number(Stations, "Enough coal", 200, 10, 2000, "Kilns stop taking wood from chests when nearby chests hold this much coal.");
            StationRange = Switch(Stations, "Larger workbench area", "You can build further away from workbenches and other stations." + WhenLoaded);
            StationRangeFactor = Decimal(Stations, "Workbench area", 2f, 1f, 5f, "Multiplies how far from a station you can build.");
            UpgradeDistance = Switch(Stations, "Upgrades further away", "Station upgrades can stand further from the station." + WhenLoaded);
            UpgradeDistanceFactor = Decimal(Stations, "Upgrade distance", 2f, 1f, 5f, "Multiplies how far from its station an upgrade can stand.");
            HotTubSwitch = Switch(Stations, "Hot tub on and off", "The use key turns the hot tub on and off. It needs no wood.");
            FuelSwitches = Switch(Stations, "Ovens and fires on and off", "Ovens, campfires, hearths, torches and the hot tub never need fuel, and the use key turns them on and off.", false);
            RecipeSearch = OwnSwitch(Stations, "Search in recipes", "A text field above the recipes at workbenches, forges and other stations.");
            RecipeZones = OwnSwitch(Stations, "Recipes by zone", "Sorts the recipes by the zone where you find the ingredients. Click a zone to close or open it.");
            SmoothRecipeScroll = OwnSwitch(Stations, "Smooth scrolling in recipes", "The mouse wheel lets the list glide instead of jumping several recipes at once.");
            RecipesPerScroll = OwnNumber(Stations, "Recipes per wheel step", 12, 1, 40, "How far smooth scrolling moves the list for each step of the mouse wheel.");
            ClosedRecipeZones = Text(Internal, "Closed recipe zones", string.Empty, "Remembers which zones you closed at the crafting stations.");
        }

        private void BindFarming()
        {
            PlantGrid = Switch(Farming, "Plant in rows", "A menu to plant several at once with the right distance. Places where nothing can grow are skipped.");
            PlantColumns = OwnNumber(Farming, "Plants across", 5, 1, 10, "The width of the rows.");
            PlantRows = OwnNumber(Farming, "Plants in depth", 3, 1, 10, "The number of rows. The field grows away from you and to the right. Scroll to turn it.");
            PlantOutline = OwnSwitch(Farming, "Line around the field", "Shows how large the field is while you plant in rows.");
            RemovePlants = Switch(Farming, "Remove plants", "Shift + E takes up a plant that is still growing and gives back what it cost.");
            HarvestArea = Switch(Farming, "Harvest an area", "Hold Shift while picking to pick everything of the same type nearby.");
            HarvestRadius = Decimal(Farming, "Harvest radius", 6f, 1f, 20f, "How far around you the harvest reaches, in metres.");
            AnimalStatus = OwnSwitch(Farming, "Show animal status", "Taming, hunger and breeding when you look at an animal.");
            CalmTaming = Switch(Farming, "Calm taming", "An animal that has begun to be tamed is no longer scared of you or angry with you, unless you hurt it.");
            AnimalsEatFromChests = Switch(Farming, "Animals eat from chests", "Hungry animals eat from nearby chests, as long as there is room for more animals.");
            LargerPens = Switch(Farming, "More animals in a pen", "Tame animals keep breeding until there are as many as the number below." + WhenLoaded);
            AnimalsPerPen = Number(Farming, "Animals in a pen", 10, 1, 30, "How many of one kind can be close together before they stop breeding, young ones and eggs included. Never less than in the normal game.");
        }

        private void BindPlayer()
        {
            SwimWithTools = Switch(Players, "Keep equipment while swimming", "Use hammers and weapons while swimming.");
            EquipAfterSwim = OwnSwitch(Players, "Equip again after swimming", "Takes out what you held before the swim. Only used when the setting above is off.");
            Diving = Switch(Players, "Diving", "Dive with the dive key and swim where you look. Jump takes you up.");
            BreathAtStart = Number(Players, "Breath at level 0", 30, 5, 600, "Seconds you can hold your breath without swimming skill.");
            BreathAtMost = Number(Players, "Breath at level 100", 180, 5, 1200, "Seconds you can hold your breath with full swimming skill.");
            UnderwaterSight = Decimal(Players, "Sight under water", 22f, 5f, 100f, "How far you see while diving, in metres.");
            WaterSurface = OwnSwitch(Players, "Water surface from below", "Shows the sky, the sun and waves at the surface while you dive, so you can see which way is up.");
            FastSwimming = Switch(Players, "Fast swimming", "Run while swimming or diving to go faster. Uses more stamina.");
            FastSwimmingSpeed = Decimal(Players, "Fast swimming speed", 1.75f, 1f, 4f, "Multiplies the normal swimming speed.");
            FastSwimmingStamina = Decimal(Players, "Fast swimming stamina", 2f, 1f, 5f, "Multiplies the stamina used while swimming fast.");
            SwimmingRest = Switch(Players, "Rest while swimming", "You get stamina back when you lie still in the water.");
            SwimmingRestDelay = Decimal(Players, "Seconds before rest in water", 2f, 1f, 10f, "How long you must lie still first. On land it is 1.");
            SwimmingRestSpeed = Decimal(Players, "Rest speed in water", 0.5f, 0.05f, 1f, "0.5 is half as fast as on land.");
            WalkOverweight = Switch(Players, "Walk with too much weight", "You walk a little slower than normal and use no stamina for it. You still cannot run or jump, and get no stamina back.");
            OverweightSpeed = Decimal(Players, "Speed with too much weight", 0.75f, 0.3f, 1f, "Used by the setting above. 0.75 is 25 % slower than normal.");
            FreshFood = Switch(Players, "Food keeps its strength", "Food gives its full health, stamina and eitr until it runs out.");
            ToolWheel = OwnSwitch(Players, "Tool menu", "Choose a tool by scrolling while you hold the key. The right tools for a tree or rock in front of you come first.");
            ToolWheelAnywhere = OwnSwitch(Players, "Tool menu anywhere", "The menu also opens when you do not look at a tree, rock or ore.");
            GraveHelp = Switch(Players, "Gravestone help", "Shows the way to your gravestone, and a key empties it.");
            LowCrouch = Switch(Players, "Lower crouching", "You fit under slightly lower things while crouching.");
            CrouchHeight = Decimal(Players, "Height while crouching", 0.8f, 0.5f, 1f, "Compared to the normal height while crouching.");
            AutoShield = OwnSwitch(Players, "Auto shield", "Equips the marked shield together with a one-handed weapon.");
            SlopeCombat = Switch(Players, "Attack where you look", "Weapons hit where you look, also up and down slopes.");
            ToolAim = Switch(Players, "Chop and mine at the mark", "Axes and pickaxes hit the spot under the mark in the middle of the screen.");
            ArrowDisplay = OwnSwitch(Players, "Show arrows", "Shows your arrows beside the boss power while you hold a bow or crossbow.");
            ArrowWheel = OwnSwitch(Players, "Change arrows with the wheel", "Hold the key of the tool menu and scroll while you aim or block with a bow or crossbow, to change between the arrow slots.");
            ArrowRecovery = Switch(Players, "Get arrows back", "Some of the arrows and bolts you shoot can be picked up again.");
            ArrowRecoveryChance = Decimal(Players, "Arrows you get back", 50f, 0f, 100f, "In percent.");
        }

        private void BindSkills()
        {
            KeepLevels = Switch(Skill, "Keep levels on death", "Death only takes the progress towards the next level, never a level.");
            SkillGain = Switch(Skill, "Faster skills", "Uses the two numbers below.");
            SwimGain = Decimal(Skill, "Swimming experience", 3f, 1f, 10f, "Multiplies the experience for swimming.");
            SneakGain = Decimal(Skill, "Sneaking experience", 1.5f, 1f, 10f, "Multiplies the experience for sneaking.");
            SwimStamina = Switch(Skill, "Better swimming stamina", "Each swimming level saves more stamina than normal.");
            PassivePowers = Switch(Skill, "Passive boss powers", "When your chosen power is Eikthyr, The Elder or Moder, it always works and cannot be used by key. Moder at full strength.");
            EikthyrStamina = Decimal(Skill, "Eikthyr saves stamina", 0.15f, 0.05f, 0.6f, "When passive. 0.15 is 15 % less for running, jumping and swimming.");
            ElderDamage = Decimal(Skill, "The Elder chops and mines", 0.2f, 0.05f, 1f, "When passive. 0.2 is 20 % more damage to trees and rocks.");
            ElderHealing = Decimal(Skill, "The Elder heals", 0.1f, 0f, 1f, "When passive. 0.1 is 10 % faster healing.");
        }

        private void BindTravel()
        {
            RoadSpeed = Switch(Travel, "On the road", "You move faster on stone and dirt roads.");
            StoneRoadSpeed = Decimal(Travel, "Speed on stone roads", NewStoneSpeed, 0f, 1f, "0.3 is 30 % faster.");
            DirtRoadSpeed = Decimal(Travel, "Speed on dirt roads", NewDirtSpeed, 0f, 1f, "0.2 is 20 % faster.");
            EasyStairs = Switch(Travel, "Easy stairs", "Walk evenly up and down stairs and ladder stairs.");
            PortalMap = Switch(Travel, "Portal map", "Walking into a portal opens a map with all portals. Click one to go there. All portals light up, whatever their names are.");
            PortalPins = OwnSwitch(Travel, "Portals on the large map", "Shows all portals with their names when you open the map. The portal picture on the right side of the map does the same.");
            VehiclePins = OwnSwitch(Travel, "Boats and carts on the large map", "Shows all boats and carts when you open the map. The boat picture on the right side of the map does the same. On a server of somebody else only those you have been near.", false);
            SmoothPortals = OwnSwitch(Travel, "Smoother portals", "Loads the place behind a portal in smaller steps, so the picture does not stop. The log tells how it went.");
            FastPortals = Switch(Travel, "Shorter portals", "You arrive as soon as the place is ready. The game always waits at least 8 seconds. Not on a server of somebody else.");
            MapDragFix = OwnSwitch(Travel, "Fix the map that follows the mouse", "The game sometimes moves the map as if the left button was held down.");
            WiderExploring = Switch(Travel, "Explore further", "Uncovers more of the map around you.");
            LandExploring = Decimal(Travel, "Exploring on land", 1.5f, 1f, 5f, "Multiplies how far you uncover the map on land.");
            SeaExploring = Decimal(Travel, "Exploring at sea", 3f, 1f, 10f, "Multiplies how far you uncover the map in a boat.");
            Clock = OwnSwitch(Travel, "Clock and day", "Shows the time and the day on the screen.");
            ShareMap = Switch(Travel, "Share map", "A button on the large map sends your explored map and pins to the other players.");
        }

        private void BindWorld()
        {
            EndlessFires = Switch(World, "Fires never need fuel", "Torches, campfires, hearths and similar.");
            ClosingDoors = Switch(World, "Doors close", "Doors, gates and drawbridges close by themselves.");
            DoorDelay = Decimal(World, "Seconds until doors close", 5f, 1f, 60f, "They wait while somebody stands in them.");
            KeepDoorsOpen = Switch(World, "Keep a door open", "Shift with the use key opens a door, gate or drawbridge that then stays open.");
            DoubleDoors = Switch(World, "Double doors", "Both halves of a double door or gate open and close together.");
            SkipIntro = OwnSwitch(World, "Skip the intro", "No logos or film when the game starts, and no flight to the start with a new character.");
            ConsoleHelp = OwnSwitch(World, "Suggestions in the console", "F5 shows matching commands while you write, with what they do and their parameters. Also for commands of other mods.");
            SmallIcons = OwnSwitch(World, "Smaller buff icons", "The icons at the top of the screen.");
            IconSize = OwnDecimal(World, "Buff icon size", 0.75f, 0.4f, 1f, "Compared to the normal size.");
            EndlessOre = Switch(World, "Mine ore from one spot", "Copper and silver give ore while you mine and break when they are empty. Shows how much is left.");
            NoWeatherDamage = Switch(World, "No weather damage", "Rain and water do not wear down buildings.");
            RemoveVehicles = Switch(World, "Take down vehicles", "The hammer removes boats, carts, catapults and battering rams like buildings. You get the materials back, and the cargo is left in boxes.");
            AreaRepair = Switch(World, "Repair an area", "Hold Shift while repairing with the hammer to repair everything nearby.");
            AreaRepairRadius = Decimal(World, "Repair radius", 10f, 2f, 30f, "How far the repair reaches, in metres.");
            BuildAtSpawn = Switch(World, "Build at the start", "Allows building at the stones in the middle of the world.");
            QuickRest = Switch(World, "Quick rest", "You are rested after a short time by a fire, unless you are wet.");
            RestDelay = Decimal(World, "Seconds until rested", 10f, 1f, 60f, "Used by the setting above.");
            ComfortRange = Switch(World, "Comfort further away", "Furniture gives comfort from further away.");
            ComfortRangeFactor = Decimal(World, "Comfort distance", 3f, 1f, 5f, "Multiplies how far away furniture counts.");
            ToolDurability = Switch(World, "Stronger tools", "Hammer, hoe and cultivator last longer." + WhenLoaded);
            ToolDurabilityFactor = Decimal(World, "Tool durability", 2f, 1f, 10f, "Multiplies how long these tools last.");
            MistRange = Switch(World, "Clear more mist", "The Wisplight and wisp torches clear a larger area." + WhenLoaded);
            MistRangeFactor = Decimal(World, "Mist distance", 3f, 1f, 6f, "Multiplies how far the mist is cleared.");
        }

        private void BindStrength()
        {
            StrongerBuildings = Switch(Strength, "Stronger buildings", "Buildings can be higher and reach further out before they fall, by the numbers below. Higher numbers count at once. Lower numbers, or Off, count the next time the world is loaded, and then what is too high or too far out falls down.");
            BuildingMaterials = BuildingMaterial.MakeAll(WoodIncrease, StoneIncrease, IronIncrease);
            foreach (BuildingMaterial material in BuildingMaterials)
            {
                material.Increase = Decimal(Strength, $"{material.Name} strength", material.DefaultIncrease, 0f, 5f, $"{material.Examples} 0 is as in the game, 0.5 is 50 % stronger, 3 is 300 % stronger.");
            }
        }

        private ConfigEntry<KeyCode> Key(string name, KeyCode key, string description) => _config.Bind(Keys, name, key, description);

        private ConfigEntry<bool> Switch(string section, string name, string description, bool isOn = true) => _config.Bind(section, name, isOn, description);

        private ConfigEntry<string> Text(string section, string name, string value, string description) => _config.Bind(section, name, value, description);

        private ConfigEntry<int> Number(string section, string name, int value, int smallest, int largest, string description, params object[] tags)
        {
            return _config.Bind(section, name, value, new ConfigDescription(description, new AcceptableValueRange<int>(smallest, largest), tags));
        }

        private ConfigEntry<float> Decimal(string section, string name, float value, float smallest, float largest, string description, params object[] tags)
        {
            return _config.Bind(section, name, value, new ConfigDescription(description, new AcceptableValueRange<float>(smallest, largest), tags));
        }

        /// <summary>These settings only change what the player sees or how they like to play, so a server does not decide them.</summary>
        private ConfigEntry<bool> OwnSwitch(string section, string name, string description, bool isOn = true)
        {
            return _config.Bind(section, name, isOn, new ConfigDescription(description, null, ServerSettings.OwnChoice));
        }

        private ConfigEntry<int> OwnNumber(string section, string name, int value, int smallest, int largest, string description)
        {
            return Number(section, name, value, smallest, largest, description, ServerSettings.OwnChoice);
        }

        private ConfigEntry<float> OwnDecimal(string section, string name, float value, float smallest, float largest, string description)
        {
            return Decimal(section, name, value, smallest, largest, description, ServerSettings.OwnChoice);
        }
    }
}
