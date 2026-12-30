using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Ryfylki.Shared;
using RyfylkiBuildingTools.Geometry;
using RyfylkiBuildingTools.InGame;
using UnityEngine;

namespace RyfylkiBuildingTools
{
    [BepInPlugin(PluginId, PluginName, PluginVersion)]
    public sealed class BuildingToolsPlugin : BaseUnityPlugin
    {
        public const string PluginId = "trym.valheim.ryfylki.buildingtools";
        public const string PluginName = "Ryfylki - Building Tools";
        public const string PluginVersion = "0.9.24";

        private const string KeySection = "1. Keys";
        private const string FeatureSection = "2. Features";
        private const string BuildingSection = "3. Building";
        private const string HoeSection = "4. Hoe";
        private const string PickupSection = "5. Pick up";

        private const int DefaultUndoSteps = 50;
        private const int DefaultMaximumPieces = 400;
        private const int MostCopiedPieces = 2000;
        private const int CurrentSettingsVersion = 2;
        private const string InternalSection = "9. Internal";
        private const string SettingsVersionName = "Settings version";
        private const string CopiedPiecesName = "Maximum copied pieces";

        private Harmony _harmony;
        private ServerSettings _serverSettings;

        public static BuildingToolsPlugin Instance { get; private set; }

        public static ManualLogSource Log => Instance.Logger;

        public ConfigEntry<KeyCode> SimKey { get; private set; }

        public ConfigEntry<KeyCode> UndoKey { get; private set; }

        public ConfigEntry<KeyCode> RotationKey { get; private set; }

        public ConfigEntry<KeyCode> GridKey { get; private set; }

        public ConfigEntry<KeyCode> CornerKey { get; private set; }

        public ConfigEntry<KeyCode> MoveBoxKey { get; private set; }

        public ConfigEntry<KeyCode> RemoveSpawnKey { get; private set; }

        public ConfigEntry<KeyCode> PickPieceKey { get; private set; }

        public ConfigEntry<bool> HasGrid { get; private set; }

        public ConfigEntry<int> GridSize { get; private set; }

        public ConfigEntry<float> GridRotation { get; private set; }

        public ConfigEntry<bool> HasFloors { get; private set; }

        public ConfigEntry<bool> HasRoofs { get; private set; }

        public ConfigEntry<bool> HasWallRows { get; private set; }

        public ConfigEntry<bool> HasGableWalls { get; private set; }

        public ConfigEntry<bool> HasPoles { get; private set; }

        public ConfigEntry<bool> HasSwap { get; private set; }

        public ConfigEntry<bool> HasDrawRoom { get; private set; }

        public ConfigEntry<bool> HasChimney { get; private set; }

        public ConfigEntry<float> ChimneyHeight { get; private set; }

        public ConfigEntry<bool> HasFoundation { get; private set; }

        public ConfigEntry<bool> HasSupports { get; private set; }

        public ConfigEntry<bool> HasAutomaticSupports { get; private set; }

        public ConfigEntry<bool> HasCopyRoom { get; private set; }

        public ConfigEntry<bool> HasHammerMenu { get; private set; }

        public ConfigEntry<bool> HasPiecePicker { get; private set; }

        public ConfigEntry<bool> HasDoors { get; private set; }

        public ConfigEntry<bool> HasRemover { get; private set; }

        public ConfigEntry<bool> HasPreciseRotation { get; private set; }

        public ConfigEntry<float> RotationStep { get; private set; }

        public ConfigEntry<float> MoveStep { get; private set; }

        public ConfigEntry<bool> IsAlwaysShowingHeldPiece { get; private set; }

        public ConfigEntry<bool> IsIgnoringCollisions { get; private set; }

        public ConfigEntry<bool> HasNoBlinking { get; private set; }

        public ConfigEntry<float> LargestHeightChange { get; private set; }

        public ConfigEntry<bool> HasHoeTools { get; private set; }

        public ConfigEntry<bool> HasPickupTools { get; private set; }

        public ConfigEntry<float> PickupRadius { get; private set; }

        public ConfigEntry<bool> IsHoeSquare { get; private set; }

        public ConfigEntry<float> StonePerCubicMetre { get; private set; }

        public ConfigEntry<bool> HasUndo { get; private set; }

        public ConfigEntry<float> UndoDistance { get; private set; }

        public ConfigEntry<int> UndoLimit { get; private set; }

        public ConfigEntry<int> MaximumPieceCount { get; private set; }

        public ConfigEntry<int> MaximumCopiedPieceCount { get; private set; }

        public ConfigEntry<RoofStyle> RoofStyle { get; private set; }

        public ConfigEntry<float> RoofOverhang { get; private set; }

        public ConfigEntry<float> SupportReach { get; private set; }

        public ConfigEntry<float> WallJoinDistance { get; private set; }

        public ConfigEntry<bool> IsLoggingDetails { get; private set; }

        internal BuildRunner Runner { get; } = new BuildRunner();

        internal FillController Filling { get; private set; }

        internal HammerController Hammer { get; private set; }

        internal PiecePicker Picker { get; private set; }

        internal CopyClipboard Clipboard { get; } = new CopyClipboard();

        internal HoeController Hoe { get; private set; }

        internal PreciseMode Precise { get; private set; }

        internal WorldGrid Grid { get; private set; }

        internal SettingsMenu Settings { get; private set; }

        internal OverlapShifter Overlaps { get; private set; }

        internal CrouchDelay Crouching { get; } = new CrouchDelay();

        private void Awake()
        {
            Instance = this;
            string oldSettings = File.Exists(Config.ConfigFilePath) ? File.ReadAllText(Config.ConfigFilePath) : string.Empty;
            bool hasOldSettings = oldSettings.Length > 0 && !oldSettings.Contains(SettingsVersionName);
            BindKeys();
            BindFeatures();
            BindBuildingSettings();
            BindHoeAndPickupSettings();
            ConfigEntry<int> settingsVersion = Config.Bind(InternalSection, SettingsVersionName, CurrentSettingsVersion, "Do not change this.");
            if (hasOldSettings)
            {
                RaiseOldLimits();
            }

            if (hasOldSettings || settingsVersion.Value < CurrentSettingsVersion)
            {
                // The limit was half as high before. Files from before there was a limit have just got the new one.
                bool hasOldLimit = oldSettings.Contains(CopiedPiecesName);
                MaximumCopiedPieceCount.Value = Mathf.Min(MaximumCopiedPieceCount.Value * (hasOldLimit ? 2 : 1), MostCopiedPieces);
                settingsVersion.Value = CurrentSettingsVersion;
            }

            Filling = new FillController(this, Runner);
            Hammer = new HammerController(this, Runner);
            Picker = new PiecePicker(this, Runner);
            Hoe = new HoeController(this);
            Precise = new PreciseMode(this, Runner);
            Grid = new WorldGrid(this);
            Overlaps = new OverlapShifter(this);
            TerrainLimit.Set(LargestHeightChange.Value);
            LargestHeightChange.SettingChanged += (_, __) => TerrainLimit.Set(LargestHeightChange.Value);
            HasHoeTools.SettingChanged += (_, __) => HoePieces.ShowOrHide();
            Settings = new SettingsMenu(PluginName, Config, FillController.CanTakeInput);
            _serverSettings = new ServerSettings(PluginId, Config, Logger, HoePieces.ShowOrHide);
            _harmony = new Harmony(PluginId);
            _harmony.PatchAll();
            Logger.LogInfo($"{PluginName} {PluginVersion} is ready. Hold {SimKey.Value} with a building piece selected. F7 opens the settings, unless you changed the key.");
        }

        /// <summary>The first settings files have the old defaults written in them, which are too low now.</summary>
        private void RaiseOldLimits()
        {
            const int OldUndoSteps = 5;
            const int OldMaximumPieces = 200;
            UndoLimit.Value = UndoLimit.Value == OldUndoSteps ? DefaultUndoSteps : UndoLimit.Value;
            MaximumPieceCount.Value = MaximumPieceCount.Value == OldMaximumPieces ? DefaultMaximumPieces : MaximumPieceCount.Value;
        }

        /// <summary>True while the scroll wheel does something for this mod, so it should not zoom.</summary>
        internal bool IsUsingWheel(Player player) => Filling.IsUsingWheel(player) || Hammer.IsUsingWheel(player) || (player == Player.m_localPlayer && (Hoe.IsUsingWheel || Precise.IsUsingWheel));

        internal bool CanUseControlWithWheel(Player player) => player.InPlaceMode();

        private void BindKeys()
        {
            SimKey = Config.Bind(KeySection, "Build key", KeyCode.LeftAlt, "Hold this key to use the building tools.");
            UndoKey = Config.Bind(KeySection, "Undo", KeyCode.Z, "Together with the build key: undo. With Shift as well: redo.");
            RotationKey = Config.Bind(KeySection, "Precise rotation", KeyCode.H, "With the hammer in hand: turns the ghost piece in small steps, and switches between turning and moving. With Repair chosen, or together with the build key, it is for the built piece you look at. Esc ends it.");
            GridKey = Config.Bind(KeySection, "World grid", KeyCode.G, "Together with the build key, with the hammer or hoe in hand: shows and hides the grid. With Shift as well, while the grid is on: chooses which points of it pieces snap to, or none.");
            CornerKey = Config.Bind(KeySection, "Show only the corner", KeyCode.N, "While pasting with the hammer: shows only the corner that snaps, or the whole copy again.");
            MoveBoxKey = Config.Bind(KeySection, "Move selection or room", KeyCode.M, "While changing the size of a copy selection, a drawn room or a chimney: picks it up with the size it has, so it can be put down somewhere else.");
            RemoveSpawnKey = Config.Bind(KeySection, "Remove spawn", KeyCode.Delete, "Hold it and press use: picks something up so that it never grows back. With Shift as well: everything close by.");
            PickPieceKey = Config.Bind(KeySection, "Pick piece", KeyCode.C, "With the hammer in hand: selects the same kind of piece as the one you look at. The key does what it normally does in the game when you do not look at a piece.");
        }

        private void BindFeatures()
        {
            HasFloors = BindFeature("Fill floors", "Fills a closed room with floor.");
            HasRoofs = BindFeature("Build roofs", "Builds a whole roof on the walls of a room.");
            HasWallRows = BindFeature("Wall rows", "Builds a new row of walls on top of a room.");
            HasGableWalls = BindFeature("Gable walls", "With a wall in hand: closes the gaps between walls and a sloping roof.");
            HasPoles = BindFeature("Poles down", "Builds poles down to the first thing below.");
            HasSwap = BindFeature("Swap material", "Changes a whole floor, roof or row of walls to another piece.");
            HasDrawRoom = BindFeature("Draw a room", "Builds the walls of a square or round room. Click to start, scroll to change the size, and click to build.");
            HasChimney = BindFeature("Chimney", "With a wall in hand: builds a chimney through the roof, with a small roof on top that keeps the rain out.");
            HasFoundation = BindFeature("Foundation", "Extends walls down to uneven ground, also when a room is drawn.");
            HasSupports = BindFeature("Supports", "With a pole in hand: places poles where a ceiling needs them.");
            HasAutomaticSupports = BindFeature("Supports under new roofs", "Adds poles where a new roof would fall down without them.", ServerSettings.OwnChoice);
            HasCopyRoom = BindFeature("Copy a room", "Copies a room and places it somewhere else.");
            HasHammerMenu = BindFeature("Hammer menu", "With the hammer on Repair: build key + Ctrl + scroll chooses between repairing, copying what is inside a box or circle, and pasting.");
            HasPiecePicker = BindFeature("Pick piece", "With the hammer in hand: C selects the same kind of piece as the one you look at, turned the same way.");
            HasDoors = BindFeature("Doors and windows", "With a door or window in hand: puts it in a wall.");
            HasRemover = BindFeature("Remove tool", "Removes a whole floor, roof or row of walls.");
            HasPreciseRotation = BindFeature("Precise rotation", "Turns and moves the ghost piece, or a piece that is already built, in small steps with the scroll wheel.");
            HasGrid = BindFeature("World grid", "Build key + G shows lines on the ground, or level with the floor you look at. With Shift as well, while the grid is on: chooses which points of it pieces snap to, or none.", ServerSettings.OwnChoice);
            HasHoeTools = BindFeature("Hoe tools", "New choices for the hoe and the cultivator, and another size, shape and angle for everything the hoe and the cultivator do to the ground.");
            HasPickupTools = BindFeature("Pick up tools", "Shift + use picks up everything close by. The remove spawn key (Delete) + use picks something up so that it never grows back.");
            HasUndo = BindFeature("Undo and redo", "Undoes the last builds and gives the materials back. Also what you build and remove one piece at a time.");
        }

        private ConfigEntry<bool> BindFeature(string featureName, string description, params object[] tags)
        {
            return Config.Bind(FeatureSection, featureName, true, new ConfigDescription(description, null, tags));
        }

        private void BindBuildingSettings()
        {
            RoofStyle = Config.Bind(BuildingSection, "Roof style", Geometry.RoofStyle.Hip,
                new ConfigDescription("Easier to choose while building: hold the build key and Shift, and scroll with a roof selected.", null, ServerSettings.OwnChoice));
            RotationStep = Config.Bind(BuildingSection, "Rotation step", 1f,
                new ConfigDescription("Degrees per scroll step in precise rotation. Ctrl + Shift + scroll changes it while building.", new AcceptableValueRange<float>(0.5f, 90f), ServerSettings.OwnChoice));
            MoveStep = Config.Bind(BuildingSection, "Move step", 0.1f,
                new ConfigDescription("Metres per scroll step in precise moving. Ctrl + Shift + scroll changes it while building.", new AcceptableValueRange<float>(0.01f, 2f), ServerSettings.OwnChoice));
            GridSize = Config.Bind(BuildingSection, "Grid size", 2,
                new ConfigDescription("Metres between the lines of the world grid. Every fifth line is yellow.", new AcceptableValueRange<int>(1, 8), ServerSettings.OwnChoice));
            GridRotation = Config.Bind(BuildingSection, "Grid rotation", 0f,
                new ConfigDescription("Degrees that the world grid is turned, in steps of 0.5. Every scroll step of a piece is 22.5 degrees, so that is a good value for a house that is turned one step.",
                    new AcceptableValueRange<float>(0f, 90f), ServerSettings.OwnChoice));
            GridRotation.SettingChanged += (_, __) => RoundGridRotation();
            RoundGridRotation();
            IsAlwaysShowingHeldPiece = Config.Bind(BuildingSection, "Always show the ghost piece", false,
                new ConfigDescription("When this is off, the see-through piece that shows where you would build is hidden while you use a building tool, so it does not cover the preview.", null, ServerSettings.OwnChoice));
            IsIgnoringCollisions = Config.Bind(BuildingSection, "Disable collision checks", false,
                "Pieces can be built through other pieces, players and animals. Be careful not to build yourself into a wall.");
            HasNoBlinking = Config.Bind(BuildingSection, "Stop blinking where pieces overlap", true,
                new ConfigDescription("Walls and floors that are inside each other can blink. This shows one of them a few millimetres to the side. The piece itself does not move, and only you see it.", null, ServerSettings.OwnChoice));
            RoofOverhang = Config.Bind(BuildingSection, "Roof overhang", 0.4f,
                new ConfigDescription("How many metres roofs reach outside the walls.", new AcceptableValueRange<float>(0f, 1.5f), ServerSettings.OwnChoice));
            ChimneyHeight = Config.Bind(BuildingSection, "Chimney height", 0.5f,
                new ConfigDescription("How many metres of a chimney stick out above the roof, below the holes for the smoke.", new AcceptableValueRange<float>(0f, 6f), ServerSettings.OwnChoice));
            SupportReach = Config.Bind(BuildingSection, "Distance between supports", 4f,
                new ConfigDescription("Longest distance in metres from a wall or pole before a new pole is added.", new AcceptableValueRange<float>(2f, 10f), ServerSettings.OwnChoice));
            UndoLimit = Config.Bind(BuildingSection, "Undo steps", DefaultUndoSteps,
                new ConfigDescription("How many builds can be undone. 100 large builds take about 10 MB of memory.", new AcceptableValueRange<int>(1, 200), ServerSettings.OwnChoice));
            UndoDistance = Config.Bind(BuildingSection, "Undo distance", 50f,
                new ConfigDescription("How many metres away you can be from something and still undo it.", new AcceptableValueRange<float>(10f, 60f)));
            MaximumPieceCount = Config.Bind(BuildingSection, "Maximum pieces", DefaultMaximumPieces,
                new ConfigDescription("Largest number of pieces built at once.", new AcceptableValueRange<int>(10, 1000)));
            MaximumCopiedPieceCount = Config.Bind(BuildingSection, CopiedPiecesName, 800,
                new ConfigDescription("Largest number of pieces in a copy.", new AcceptableValueRange<int>(10, MostCopiedPieces)));
            WallJoinDistance = Config.Bind(BuildingSection, "Wall gap", 0.3f,
                new ConfigDescription("Largest gap in metres between two walls that still count as connected.", new AcceptableValueRange<float>(0.05f, 1f), ServerSettings.OwnChoice));
            IsLoggingDetails = Config.Bind(BuildingSection, "Write details to the log", true,
                new ConfigDescription("Writes the shapes of the pieces, and the result of every build, to the log.", null, ServerSettings.OwnChoice));
        }

        /// <summary>The slider in the settings has a pixel for every half degree, but not for smaller steps.</summary>
        private void RoundGridRotation() => GridRotation.Value = Mathf.Round(GridRotation.Value * 2f) * 0.5f;

        private void BindHoeAndPickupSettings()
        {
            IsHoeSquare = Config.Bind(HoeSection, "Square hoe", false,
                new ConfigDescription("Also for the cultivator. Easier to choose while using them: hold the build key and scroll.", null, ServerSettings.OwnChoice));
            LargestHeightChange = Config.Bind(HoeSection, "Largest height change", 20f,
                new ConfigDescription("How many metres the ground can be raised or dug down from its original height. The normal game has 8. Players without this mod see anything beyond 8 m cut off.",
                    new AcceptableValueRange<float>(TerrainLimit.NormalLimit, 100f)));
            StonePerCubicMetre = Config.Bind(HoeSection, "Stone per cubic metre", 1f,
                new ConfigDescription("How much stone 'Flatten with stone' needs.", new AcceptableValueRange<float>(0f, 5f)));
            PickupRadius = Config.Bind(PickupSection, "Pick up distance", 4f,
                new ConfigDescription("How many metres around you Shift + use picks things up.", new AcceptableValueRange<float>(1f, 10f)));
        }

        private void Update()
        {
            _serverSettings.Update();
            Settings.HandleKeys();
            Filling.HandleUndoKeys();
            Picker.HandleKeys();
            CutTimer.Report();
            Precise.HandleKeys();
            Grid.HandleKeys();
            TerrainLimit.RefreshWhenSettled();
            Overlaps.Update();
        }

        private void LateUpdate()
        {
            Filling.UpdatePreview();
            Hammer.UpdatePreview();
            Precise.Update();
            Grid.Update();
            Hoe.UpdatePreview();
        }

        private void OnGUI()
        {
            Filling.DrawLabel();
            Hammer.Draw();
            Hoe.Draw();
            Precise.Draw();
            Settings.Draw();
        }

        private void OnDestroy()
        {
            _serverSettings?.Dispose();
            Settings?.Dispose();
            Filling?.Dispose();
            Hammer?.Dispose();
            Hoe?.Dispose();
            Precise?.Dispose();
            Grid?.Dispose();
            _harmony?.UnpatchSelf();
        }
    }
}
