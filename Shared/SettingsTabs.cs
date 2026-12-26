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
        private const string CollectionName = "Ryfylki - ";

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

        public static List<KeyValuePair<string, ConfigFile>> InOrder => Registered.OrderBy(tab => tab.Key, StringComparer.Ordinal).ToList();

        public static void Add(string modName, ConfigFile config)
        {
            string tabName = modName.StartsWith(CollectionName, StringComparison.Ordinal) ? modName.Substring(CollectionName.Length) : modName;
            Registered.Add(new KeyValuePair<string, ConfigFile>(tabName, config));
        }

        public static void Remove(ConfigFile config) => Registered.RemoveAll(tab => tab.Value == config);

        /// <summary>The mod that was loaded first shows the window for all of them.</summary>
        public static bool IsShownBy(ConfigFile config) => Registered.Count > 0 && Registered[0].Value == config;
    }
}
