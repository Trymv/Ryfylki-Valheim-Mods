using System;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// Sends the explored map and the pins to the other players, in the same form as the cartography table. The others
    /// need this mod too.
    /// </summary>
    internal static class MapSharing
    {
        private const string MessageName = "RyfylkiShareMap";
        private const float SecondsBetweenShares = 10f;
        private const int LargestMessage = 400 * 1024;
        private static float s_nextShare;

        public static void Draw()
        {
            bool canShare = QualityOfLifePlugin.Options.ShareMap.Value && Minimap.IsOpen() && ZNet.instance != null && ZNet.instance.GetNrOfPlayers() > 1;
            if (!canShare)
            {
                return;
            }

            float scale = GuiTools.Scale;
            GUIStyle style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(17f * scale) };
            if (GUI.Button(new Rect(40f * scale, 40f * scale, 260f * scale, 40f * scale), "Share map with everybody", style))
            {
                Share();
            }
        }

        private static void Share()
        {
            Player player = Player.m_localPlayer;
            if (Time.time < s_nextShare)
            {
                player.Message(MessageHud.MessageType.Center, "Wait a moment before you share again");
                return;
            }

            byte[] data = Utils.Compress(Minimap.instance.GetSharedMapData(null));
            if (data.Length > LargestMessage)
            {
                player.Message(MessageHud.MessageType.Center, "The map is too large to send. Use a cartography table.");
                return;
            }

            s_nextShare = Time.time + SecondsBetweenShares;
            ZPackage package = new ZPackage();
            package.Write(player.GetPlayerName());
            package.Write(data);
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, MessageName, package);
            player.Message(MessageHud.MessageType.Center, "Map shared");
        }

        private static void Receive(long sender, ZPackage package)
        {
            bool isFromSelf = sender == ZDOMan.GetSessionID();
            if (isFromSelf || !QualityOfLifePlugin.Options.ShareMap.Value || Player.m_localPlayer == null || Minimap.instance == null)
            {
                return;
            }

            try
            {
                string name = package.ReadString();
                Minimap.instance.AddSharedMapData(Utils.Decompress(package.ReadByteArray()));
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{name} shared their map with you");
            }
            catch (Exception exception)
            {
                QualityOfLifePlugin.Log.LogWarning($"A shared map could not be read: {exception.Message}");
            }
        }

        [HarmonyPatch(typeof(Game), "Start")]
        internal static class RegisterPatch
        {
            private static void Postfix() => ZRoutedRpc.instance.Register<ZPackage>(MessageName, Receive);
        }
    }

    /// <summary>Uncovers more of the map around the player.</summary>
    [HarmonyPatch(typeof(Minimap), "Explore", typeof(Vector3), typeof(float))]
    internal static class WiderExploring
    {
        private static void Prefix(ref float radius)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            if (options.WiderExploring.Value)
            {
                radius *= Ship.GetLocalShip() != null ? options.SeaExploring.Value : options.LandExploring.Value;
            }
        }
    }
}
