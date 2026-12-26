using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;

namespace RyfylkiCreative.InGame
{
    /// <summary>The players who may use cheats on this server. It is a text file, and changes in it are found while the server runs.</summary>
    internal sealed class WhiteList
    {
        private const string SteamPrefix = "Steam_";

        private readonly SyncedList _list = new SyncedList(
            new FileHelpers.FileLocation(FileHelpers.FileSource.Local, Path.Combine(Paths.ConfigPath, CreativePlugin.PluginId + ".whitelist.txt")),
            "Players who may use the cheats of Ryfylki - Creative. One ID per line, written as in adminlist.txt");

        public bool Contains(string playerId) => GameAccess.ListContains(_list, playerId);

        public void Add(string playerId)
        {
            if (!Contains(playerId))
            {
                _list.Add(playerId);
            }
        }

        public void Remove(string playerId)
        {
            string shortId = Shorten(playerId);
            foreach (string savedId in _list.GetList().Where(id => Shorten(id) == shortId).ToList())
            {
                _list.Remove(savedId);
            }
        }

        public List<string> Without(IEnumerable<string> playerIds)
        {
            HashSet<string> shortIds = new HashSet<string>(playerIds.Select(Shorten));
            return _list.GetList().Where(id => !shortIds.Contains(Shorten(id))).ToList();
        }

        private static string Shorten(string playerId)
        {
            return playerId.StartsWith(SteamPrefix, StringComparison.Ordinal) ? playerId.Substring(SteamPrefix.Length) : playerId;
        }
    }
}
