using System;
using BepInEx.Bootstrap;
using Ryfylki.Shared;

namespace RyfylkiUI.Slots
{
    /// <summary>
    /// Quality of Life+ had these slots itself before they came here. An old version together with this mod would move the same
    /// items to two different places, so then the slots here stay off.
    /// </summary>
    internal static class OldQualityOfLife
    {
        public const string PluginId = "trym.valheim.ryfylki.qualityoflife";
        private static bool s_isPlayerTold;

        /// <summary>Only right after all mods have started, which is long before a player appears.</summary>
        public static bool IsInstalled => Chainloader.PluginInfos.ContainsKey(PluginId) && ModLinks.Find<Func<string, bool>>(ModLinks.IsFeatureOn) == null;

        public static void TellPlayer(Player player)
        {
            if (!s_isPlayerTold && IsInstalled)
            {
                s_isPlayerTold = true;
                player.Message(MessageHud.MessageType.Center, "Ryfylki - UI needs a newer version of Ryfylki - Quality of Life+");
                UiPlugin.Log.LogWarning("Quality of Life+ is too old to work together with this mod. The equipment window and the bar above the inventory stay off until it is updated.");
            }
        }
    }
}
