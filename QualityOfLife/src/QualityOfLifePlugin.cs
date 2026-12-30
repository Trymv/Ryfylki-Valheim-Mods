using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Ryfylki.Shared;
using RyfylkiQualityOfLife.Animals;
using RyfylkiQualityOfLife.Building;
using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Combat;
using RyfylkiQualityOfLife.Commands;
using RyfylkiQualityOfLife.Common;
using RyfylkiQualityOfLife.Farming;
using RyfylkiQualityOfLife.Sizes;
using RyfylkiQualityOfLife.Slots;
using RyfylkiQualityOfLife.Stands;
using RyfylkiQualityOfLife.Travel;
using RyfylkiQualityOfLife.Water;
using UnityEngine;

namespace RyfylkiQualityOfLife
{
    [BepInPlugin(PluginId, PluginName, PluginVersion)]
    public sealed class QualityOfLifePlugin : BaseUnityPlugin
    {
        public const string PluginId = "trym.valheim.ryfylki.qualityoflife";
        public const string PluginName = "Ryfylki - Quality of Life+";
        public const string PluginVersion = "0.9.0";

        private Harmony _harmony;
        private ServerSettings _serverSettings;

        internal static ManualLogSource Log { get; private set; }

        internal static QualityOptions Options { get; private set; }

        internal static SettingsMenu Settings { get; private set; }

        private void Awake()
        {
            Log = Logger;
            Options = new QualityOptions(Config);
            Settings = new SettingsMenu(PluginName, Config, GameAccess.CanTakeInput);
            Config.SettingChanged += ContainerSizes.OnSettingChanged;
            _serverSettings = new ServerSettings(PluginId, Config, Log, ItemSizes.Refresh);
            SurfaceTextures.Prepare();
            _harmony = new Harmony(PluginId);
            PatchInstaller.PatchAll(_harmony, Log);
            Logger.LogInfo($"{PluginName} {PluginVersion} is ready. Press F7 for the settings.");
        }

        private void Update()
        {
            _serverSettings.Update();
            BuildingStrength.Update();
            Settings.HandleKeys();
            Player player = Player.m_localPlayer;
            StandWindow.Update(player);
            if (player == null || player.IsDead())
            {
                Diving.Stop();
                UnderwaterView.Hide();
                RampWalking.Leave();
                TeleportLoading.Stop();
                return;
            }

            TeleportLoading.Update(player);
            if (player.IsTeleporting())
            {
                UnderwaterView.Hide();
                PortalMap.Update();
            }
            else
            {
                UpdateFeatures(player);
            }
        }

        private static void UpdateFeatures(Player player)
        {
            ContainerSizes.Update();
            StrengthBelt.Update(player);
            ExtraSlots.Update(player);
            InventoryKeys.Update(player);
            SlotKeys.Update(player);
            ChestSearch.Update();
            SharedChest.Update();
            // Before the tool menu, which stays closed while the wheel changes arrows.
            ArrowWheel.Update(player);
            ToolWheel.Update(player);
            PlantGrid.Update();
            PlantMenu.Update(player);
            PlantRemoval.Update(player);
            RoadSpeed.Update(player);
            PassivePowers.Update(player);
            GraveHelper.Update(player);
            Diving.Update(player);
            Breath.Update(player);
            UnderwaterView.Update(player);
            CrouchCollider.Update(player);
            RampWalking.Update();
            PortalMap.Update();
            MapIcons.Update();
        }

        private void OnGUI()
        {
            if (Player.m_localPlayer != null && !Player.m_localPlayer.IsTeleporting())
            {
                UnderwaterView.Draw();
                Breath.Draw();
                ArrowDisplay.Draw();
                PlantMenu.Draw();
                ToolWheel.Draw();
                WorldClock.Draw();
                GraveHelper.Draw();
                ChestSearch.Draw();
                MapSharing.Draw();
                PortalMap.Draw();
            }

            ConsoleHelpBox.Draw();
            Settings.Draw();
        }

        private void OnDestroy()
        {
            _serverSettings?.Dispose();
            Config.SettingChanged -= ContainerSizes.OnSettingChanged;
            Settings?.Dispose();
            _harmony?.UnpatchSelf();
        }
    }
}
