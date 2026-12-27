using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Ryfylki.Shared;
using RyfylkiCreative.InGame;
using RyfylkiCreative.Pages;
using UnityEngine;

namespace RyfylkiCreative
{
    [BepInPlugin(PluginId, PluginName, PluginVersion)]
    public sealed class CreativePlugin : BaseUnityPlugin
    {
        public const string PluginId = "trym.valheim.ryfylki.creative";
        public const string PluginName = "Ryfylki - Creative";
        public const string PluginVersion = "0.1.10";

        private Harmony _harmony;
        private ServerSettings _serverSettings;

        public static CreativePlugin Instance { get; private set; }

        public static ManualLogSource Log => Instance.Logger;

        internal CreativeSettings Options { get; private set; }

        internal WorldControl World { get; private set; }

        internal PlayerCheats Cheats { get; private set; }

        internal Teleporter Teleporter { get; private set; }

        internal MapMenu MapMenu { get; private set; }

        internal MonsterPortraits Portraits { get; } = new MonsterPortraits();

        internal CreativeMenu Menu { get; private set; }

        internal SettingsMenu Settings { get; private set; }

        private void Awake()
        {
            Instance = this;
            Options = new CreativeSettings(Config);
            _serverSettings = new ServerSettings(PluginId, Config, Logger, NothingToRefresh);
            World = new WorldControl();
            Cheats = new PlayerCheats(Options, World);
            Teleporter = new Teleporter();
            MapMenu = new MapMenu(Cheats, Teleporter);
            Menu = new CreativeMenu(this);
            Settings = new SettingsMenu(PluginName, Config, GameAccess.CanTakeInput);
            _harmony = new Harmony(PluginId);
            _harmony.PatchAll();
            Logger.LogInfo($"{PluginName} {PluginVersion} is ready. Open the inventory to find the Creative button.");
        }

        private static void NothingToRefresh()
        {
            // All settings are read when they are needed, so nothing has to be calculated again.
        }

        private void Update()
        {
            _serverSettings.Update();
            Settings.HandleKeys();
            World.Update();
            Cheats.Update();
            Portraits.Update();
        }

        private void LateUpdate() => Menu.Update();

        private void OnGUI()
        {
            Menu.Draw();
            MapMenu.Draw();
            Settings.Draw();
        }

        private void OnDestroy()
        {
            _serverSettings?.Dispose();
            Settings?.Dispose();
            _harmony?.UnpatchSelf();
        }
    }
}
