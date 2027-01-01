using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using Ryfylki.Shared;
using RyfylkiSettlers.Cheats;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Mining;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Raids;
using RyfylkiSettlers.Thralls;

namespace RyfylkiSettlers
{
    [BepInPlugin(PluginId, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public sealed class SettlersPlugin : BaseUnityPlugin
    {
        public const string PluginId = "trym.valheim.ryfylki.settlers";
        public const string PluginName = "Ryfylki - Settlers";
        public const string PluginVersion = "0.1.0";

        private Harmony _harmony;
        private ServerSettings _serverSettings;

        internal static ManualLogSource Log { get; private set; }

        internal static SettlerOptions Options { get; private set; }

        internal static SettingsMenu Settings { get; private set; }

        private void Awake()
        {
            Log = Logger;
            Options = new SettlerOptions(Config);
            Settings = new SettingsMenu(PluginName, Config, GameAccess.CanTakeInput);
            _serverSettings = new ServerSettings(PluginId, Config, Log, () => { });
            PrefabManager.OnVanillaPrefabsAvailable += AddPrefabs;
            ZoneManager.OnVanillaVegetationAvailable += AddVeins;
            CommandManager.Instance.AddConsoleCommand(new RaidCommand());
            CommandManager.Instance.AddConsoleCommand(new MerchantCommand());
            CommandManager.Instance.AddConsoleCommand(new ResetCommand());
            _harmony = new Harmony(PluginId);
            PatchInstaller.PatchAll(_harmony, Log);
            Logger.LogInfo($"{PluginName} {PluginVersion} is ready. Press F7 for the settings.");
        }

        private void Update()
        {
            _serverSettings.Update();
            Settings.HandleKeys();
            TownZones.Update();
            VeinPlacer.Update();
            MovedTowns.Update();
            MineNews.Update();
            MineList.Update();
            RaidNews.Update();
            RaidPlanner.Update();
            Player player = Player.m_localPlayer;
            Companions.Update(player);
            MinePins.Update(player);
            if (player == null || player.IsDead() || player.IsTeleporting())
            {
                Selections.Stop();
                Reveals.Stop();
                CityWindow.Close();
                HornMenu.Close();
                return;
            }

            Selections.Update(player);
            CityWindow.Update(player);
            Reveals.Update();
            Revival.Update();
            MineHint.Update(player);
            HornMenu.Update(player);
        }

        private void OnGUI()
        {
            if (Player.m_localPlayer != null)
            {
                Selections.DrawHint();
                Reveals.DrawHint();
                MineHint.Draw();
                HornMenu.Draw(Player.m_localPlayer);
                Revival.Draw();
                CityWindow.Draw(Player.m_localPlayer);
            }

            Settings.Draw();
        }

        private void OnDestroy()
        {
            ZoneManager.OnVanillaVegetationAvailable -= AddVeins;
            PrefabManager.OnVanillaPrefabsAvailable -= AddPrefabs;
            _serverSettings?.Dispose();
            Settings?.Dispose();
            _harmony?.UnpatchSelf();
        }

        private static void AddPrefabs()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= AddPrefabs;
            Try(SettlerPrefab.Add);
            Try(MovedTowns.AddPrefab);
            Try(TablePiece.Add);
            Try(CommanderBook.Add);
            Try(ThrallHorn.Add);
            Try(MinePiece.Add);
            Try(BellPiece.Add);
            AddVeins();
        }

        private static void AddVeins() => Try(VeinPrefabs.Add);

        /// <summary>The table must exist even when the settlers fail, or the game deletes the tables that were built.</summary>
        private static void Try(Action addPrefab)
        {
            try
            {
                addPrefab();
            }
            catch (Exception exception)
            {
                Log.LogError($"This does not fit this version of the game: {exception}");
            }
        }
    }
}
