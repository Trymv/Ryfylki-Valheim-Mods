using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using RyfylkiUI.Slots;

namespace RyfylkiUI
{
    /// <summary>Takes over what the player chose while these features were in Quality of Life+. Only for the first start.</summary>
    internal static class OldSettings
    {
        public static void TakeOver(UiOptions options)
        {
            string file = Path.Combine(Paths.ConfigPath, OldQualityOfLife.PluginId + ".cfg");
            if (!File.Exists(file))
            {
                return;
            }

            try
            {
                Apply(options, ReadValues(File.ReadAllLines(file)));
            }
            catch (IOException exception)
            {
                UiPlugin.Log.LogWarning($"Could not read the old settings, so the normal ones are used: {exception.Message}");
            }
        }

        private static void Apply(UiOptions options, Dictionary<string, string> values)
        {
            for (int i = 0; i < options.PotionKeys.Length; i++)
            {
                Set(options.PotionKeys[i], values, $"Potion {i + 1}");
                Set(options.ArrowKeys[i], values, $"Arrows {i + 1}");
            }

            Set(options.ArrowWheelKey, values, "Tool menu");
            Set(options.ArmourSlots, values, "Armour slots");
            Set(options.BeltSlot, values, "Own slot for the strength belt");
            Set(options.PotionSlots, values, "Potion slots");
            Set(options.ArrowSlots, values, "Arrow slots");
            Set(options.PlayerPicture, values, "Picture of you");
            Set(options.ArrowWheel, values, "Change arrows with the wheel");
            Set(options.BuffIconSize, values, "Buff icon size");
        }

        /// <summary>The names are different in all sections of that file, so the section does not matter.</summary>
        private static Dictionary<string, string> ReadValues(IEnumerable<string> lines)
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            foreach (string line in lines)
            {
                int equalSign = line.IndexOf('=');
                if (equalSign > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                {
                    values[line.Substring(0, equalSign).Trim()] = line.Substring(equalSign + 1).Trim();
                }
            }

            return values;
        }

        private static void Set(ConfigEntryBase entry, Dictionary<string, string> values, string oldName)
        {
            if (values.TryGetValue(oldName, out string value))
            {
                entry.SetSerializedValue(value);
            }
        }
    }
}
