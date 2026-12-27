using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;

namespace Ryfylki.Shared
{
    /// <summary>
    /// The settings of every Ryfylki mod that is loaded. This file is compiled into each mod, so no mod needs another
    /// one. The list itself therefore only uses types that all of them share.
    /// </summary>
    internal static class SettingsTabs
    {
        private const string DataName = "Ryfylki.SettingsTabs";
        private const string VersionName = "Ryfylki.SettingsWindowVersion";
        private const string LockedName = "Ryfylki.LockedSettings";
        private const string CollectionName = "Ryfylki - ";

        /// <summary>Raise this when the window changes. The mod with the newest window then draws it for all of them.</summary>
        private const int WindowVersion = 4;

        private static List<KeyValuePair<string, ConfigFile>> Registered
        {
            get
            {
                List<KeyValuePair<string, ConfigFile>> tabs = AppDomain.CurrentDomain.GetData(DataName) as List<KeyValuePair<string, ConfigFile>>;
                if (tabs == null)
                {
                    tabs = new List<KeyValuePair<string, ConfigFile>>();
                    AppDomain.CurrentDomain.SetData(DataName, tabs);
                }

                return tabs;
            }
        }

        /// <summary>The settings that a server decides now, from all mods.</summary>
        private static HashSet<ConfigEntryBase> Locked
        {
            get
            {
                HashSet<ConfigEntryBase> locked = AppDomain.CurrentDomain.GetData(LockedName) as HashSet<ConfigEntryBase>;
                if (locked == null)
                {
                    locked = new HashSet<ConfigEntryBase>();
                    AppDomain.CurrentDomain.SetData(LockedName, locked);
                }

                return locked;
            }
        }

        public static List<KeyValuePair<string, ConfigFile>> InOrder => Registered.OrderBy(tab => tab.Key, StringComparer.Ordinal).ToList();

        public static void Add(string modName, ConfigFile config)
        {
            string tabName = modName.StartsWith(CollectionName, StringComparison.Ordinal) ? modName.Substring(CollectionName.Length) : modName;
            KeyValuePair<string, ConfigFile> tab = new KeyValuePair<string, ConfigFile>(tabName, config);
            if (IsNewestWindow())
            {
                AppDomain.CurrentDomain.SetData(VersionName, WindowVersion);
                Registered.Insert(0, tab);
            }
            else
            {
                Registered.Add(tab);
            }
        }

        public static void Lock(IEnumerable<ConfigEntryBase> entries) => Locked.UnionWith(entries);

        public static void Unlock(IEnumerable<ConfigEntryBase> entries) => Locked.ExceptWith(entries);

        public static bool IsLocked(ConfigEntryBase entry) => Locked.Contains(entry);

        public static bool HasLocked(ConfigFile config) => Locked.Any(entry => entry.ConfigFile == config);

        public static void Remove(ConfigFile config) => Registered.RemoveAll(tab => tab.Value == config);

        /// <summary>The first mod in the list shows the window for all of them.</summary>
        public static bool IsShownBy(ConfigFile config) => Registered.Count > 0 && Registered[0].Value == config;

        private static bool IsNewestWindow() => WindowVersion > (AppDomain.CurrentDomain.GetData(VersionName) as int? ?? 0);
    }
}
