using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Ryfylki.Shared;
using RyfylkiUI.Common;
using RyfylkiUI.Display;
using RyfylkiUI.Slots;

namespace RyfylkiUI
{
    [BepInPlugin(PluginId, PluginName, PluginVersion)]
    public sealed class UiPlugin : BaseUnityPlugin
    {
        public const string PluginId = "trym.valheim.ryfylki.ui";
        public const string PluginName = "Ryfylki - UI";
        public const string PluginVersion = "0.1.0";

        private Harmony _harmony;

        internal static ManualLogSource Log { get; private set; }

        internal static UiOptions Options { get; private set; }

        internal static SettingsMenu Settings { get; private set; }

        private void Awake()
        {
            Log = Logger;
            Options = new UiOptions(Config);
            Settings = new SettingsMenu(PluginName, Config, GameAccess.CanTakeInput);
            OfferLinks();
            _harmony = new Harmony(PluginId);
            PatchInstaller.PatchAll(_harmony, Log);
            Logger.LogInfo($"{PluginName} {PluginVersion} is ready. Press F7 for the settings.");
        }

        private static void OfferLinks()
        {
            ModLinks.Offer(ModLinks.NormalRows, new Func<Inventory, int>(ExtraSlots.NormalRowsOf));
            ModLinks.Offer(ModLinks.IsInSlot, new Func<ItemDrop.ItemData, bool>(ExtraSlots.IsInExtraSlot));
            ModLinks.Offer(ModLinks.IsDroppingLeftovers, new Func<bool>(() => ExtraSlots.IsDroppingLeftovers));
            ModLinks.Offer(ModLinks.IsBeltWithOwnSlot, new Func<ItemDrop.ItemData, bool>(item => StrengthBelt.IsOn && StrengthBelt.IsBelt(item)));
            ModLinks.Offer(ModLinks.HasBeltSlot, new Func<bool>(() => StrengthBelt.IsOn));
            ModLinks.Offer(ModLinks.IsChangingArrows, new Func<bool>(() => ArrowWheel.IsActive));
        }

        private void Update()
        {
            Settings.HandleKeys();
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead() || player.IsTeleporting())
            {
                return;
            }

            OldQualityOfLife.TellPlayer(player);
            StrengthBelt.Update(player);
            ExtraSlots.Update(player);
            SlotKeys.Update(player);
            ArrowWheel.Update(player);
        }

        /// <summary>After the game has written its own values and places for this frame.</summary>
        private void LateUpdate()
        {
            if (Hud.instance != null && Player.m_localPlayer != null)
            {
                OwnScreen.Update(Hud.instance, Player.m_localPlayer);
            }
        }

        private void OnGUI() => Settings.Draw();

        private void OnDestroy()
        {
            ModLinks.Withdraw(ModLinks.NormalRows, ModLinks.IsInSlot, ModLinks.IsDroppingLeftovers, ModLinks.IsBeltWithOwnSlot, ModLinks.HasBeltSlot, ModLinks.IsChangingArrows);
            Settings?.Dispose();
            _harmony?.UnpatchSelf();
        }
    }
}
