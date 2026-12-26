using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    internal enum WorldRequest
    {
        State = 0,
        SetTime = 1,
        FreezeTime = 2,
        SetWeather = 3,
        AllowPlayer = 4,
        RemovePlayer = 5
    }

    /// <summary>
    /// The part that runs on the server, or on the PC of the host. It checks every request itself, because the
    /// player who asks could have changed their mod.
    /// </summary>
    internal sealed class WorldServer
    {
        private readonly WhiteList _whiteList = new WhiteList();
        private bool _isTimeFrozen;
        private float _frozenSun;
        private string _weather = string.Empty;

        /// <returns>True when all players should hear about the change.</returns>
        public bool Handle(long sender, WorldRequest request, string text, float number)
        {
            switch (request)
            {
                case WorldRequest.AllowPlayer when CanEditList(sender) && text.Length > 0:
                    _whiteList.Add(text);
                    LogChange(sender, $"allowed {text} to use cheats");
                    return true;
                case WorldRequest.RemovePlayer when CanEditList(sender):
                    _whiteList.Remove(text);
                    LogChange(sender, $"removed {text} from the white list");
                    return true;
                case WorldRequest.SetTime when IsAllowed(sender) && !float.IsNaN(number):
                    SetTime(Mathf.Repeat(number, 1f));
                    LogChange(sender, $"changed the time to {number:0.00} of the day");
                    return true;
                case WorldRequest.FreezeTime when IsAllowed(sender):
                    _isTimeFrozen = number > 0f;
                    _frozenSun = EnvMan.instance.GetDayFraction();
                    LogChange(sender, _isTimeFrozen ? "stopped the time" : "started the time");
                    return true;
                case WorldRequest.SetWeather when IsAllowed(sender) && IsKnownWeather(text):
                    _weather = text;
                    LogChange(sender, $"changed the weather to '{text}'");
                    return true;
                default:
                    return false;
            }
        }

        public WorldState DescribeFor(long playerId)
        {
            WorldState state = new WorldState
            {
                IsAllowed = IsAllowed(playerId),
                CanEditList = CanEditList(playerId),
                IsTimeFrozen = _isTimeFrozen,
                FrozenSun = _frozenSun,
                Weather = _weather
            };
            if (state.CanEditList)
            {
                state.Players.AddRange(ListPlayers());
            }

            return state;
        }

        private static bool IsHost(long playerId) => playerId == ZNet.GetUID();

        private static bool IsKnownWeather(string name) => name.Length == 0 || EnvMan.instance.m_environments.Exists(weather => weather.m_name == name);

        private static string FindId(long playerId) => ZNet.instance.GetPeer(playerId)?.m_socket.GetHostName();

        private static bool CanEditList(long playerId)
        {
            string id = IsHost(playerId) ? null : FindId(playerId);
            return IsHost(playerId) || (id != null && ZNet.instance.IsAdmin(id));
        }

        private static void LogChange(long sender, string change)
        {
            string name = IsHost(sender) ? "The host" : ZNet.instance.GetPeer(sender)?.m_playerName;
            CreativePlugin.Log.LogInfo($"{name} {change}.");
        }

        private bool IsAllowed(long playerId)
        {
            string id = IsHost(playerId) ? null : FindId(playerId);
            return IsHost(playerId) || (id != null && _whiteList.Contains(id));
        }

        /// <summary>Time only moves forward, or plants and smelters would get into trouble.</summary>
        private void SetTime(float dayFraction)
        {
            if (_isTimeFrozen)
            {
                _frozenSun = GameAccess.SunPosition(dayFraction);
                return;
            }

            double dayLength = EnvMan.instance.m_dayLengthSec;
            double now = ZNet.instance.GetTimeSeconds();
            double wanted = (System.Math.Floor(now / dayLength) + dayFraction) * dayLength;
            ZNet.instance.SetNetTime(wanted < now ? wanted + dayLength : wanted);
        }

        private IEnumerable<ListedPlayer> ListPlayers()
        {
            List<ZNetPeer> peers = ZNet.instance.GetPeers().Where(peer => peer.IsReady()).ToList();
            List<string> onlineIds = peers.Select(peer => peer.m_socket.GetHostName()).ToList();
            return peers.Select(peer => new ListedPlayer(peer.m_socket.GetHostName(), peer.m_playerName, _whiteList.Contains(peer.m_socket.GetHostName())))
                .Concat(_whiteList.Without(onlineIds).Select(id => new ListedPlayer(id, string.Empty, true)));
        }
    }
}
