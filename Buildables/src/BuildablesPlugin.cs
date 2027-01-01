using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using Ryfylki.Shared;
using RyfylkiBuildables.Building;
using RyfylkiBuildables.Climbing;
using RyfylkiBuildables.Common;
using RyfylkiBuildables.Pieces;

namespace RyfylkiBuildables
{
    [BepInPlugin(PluginId, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public sealed class BuildablesPlugin : BaseUnityPlugin
    {
        public const string PluginId = "trym.valheim.ryfylki.buildables";
        public const string PluginName = "Ryfylki - Buildables";
        public const string PluginVersion = "0.4.1";

        private Harmony _harmony;
        private ServerSettings _serverSettings;

        internal static ManualLogSource Log { get; private set; }

        internal static BuildableOptions Options { get; private set; }

        internal static SettingsMenu Settings { get; private set; }

        private void Awake()
        {
            Log = Logger;
            Options = new BuildableOptions(Config);
            Settings = new SettingsMenu(PluginName, Config, GameAccess.CanTakeInput);
            Config.SettingChanged += OnSettingChanged;
            _serverSettings = new ServerSettings(PluginId, Config, Log, UpdateCosts);
            PrefabManager.OnVanillaPrefabsAvailable += PieceRegistry.AddAll;
            _harmony = new Harmony(PluginId);
            PatchInstaller.PatchAll(_harmony, Log);
            Logger.LogInfo($"{PluginName} {PluginVersion} is ready. Press F7 for the settings.");
        }

        private void Update()
        {
            _serverSettings.Update();
            AirReach.Update();
            Settings.HandleKeys();
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead() || player.IsTeleporting())
            {
                Climber.Stop();
                TrapdoorPass.Stop();
                ScaffoldMenu.Stop();
                HeightControl.Stop();
                return;
            }

            ScaffoldMenu.Update(player);
            HeightControl.Update(player);
        }

        private void LateUpdate()
        {
            if (Player.m_localPlayer != null)
            {
                ScaffoldMenu.LateUpdate(Player.m_localPlayer);
            }
        }

        private void OnGUI()
        {
            if (Player.m_localPlayer != null)
            {
                ScaffoldMenu.Draw();
                ClimbHint.Draw();
            }

            Settings.Draw();
        }

        private void OnDestroy()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= PieceRegistry.AddAll;
            _serverSettings?.Dispose();
            Config.SettingChanged -= OnSettingChanged;
            Settings?.Dispose();
            _harmony?.UnpatchSelf();
        }

        private static void OnSettingChanged(object sender, SettingChangedEventArgs change) => UpdateCosts();

        private static void UpdateCosts()
        {
            foreach (AdjustableKind kind in Enum.GetValues(typeof(AdjustableKind)))
            {
                PieceRegistry.UpdateCost(kind);
            }
        }
    }
}
