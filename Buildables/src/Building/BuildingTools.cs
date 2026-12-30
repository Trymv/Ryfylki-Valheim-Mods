using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using RyfylkiBuildables.Common;

namespace RyfylkiBuildables.Building
{
    /// <summary>Asks Ryfylki - Building Tools whether its precise rotation is on, as that uses the same keys. Works without that mod.</summary>
    internal static class BuildingTools
    {
        private const string PluginId = "trym.valheim.ryfylki.buildingtools";

        /// <summary>The part of the plugin and its answer. Newer versions first, because the names have changed in 0.9.21.</summary>
        private static readonly (string Part, string Answer)[] s_names = { ("Precise", "IsUsingWheel"), ("Rotating", "IsInUse") };

        private static GuardedQuestion s_isRotating;

        public static bool IsRotating
        {
            get
            {
                s_isRotating = s_isRotating ?? new GuardedQuestion(FindQuestion());
                return s_isRotating.Ask();
            }
        }

        /// <summary>Building Tools reads its keys to answer, and must then see them as they are.</summary>
        public static bool IsAsked => s_isRotating != null && s_isRotating.IsAsking;

        private static Func<bool> FindQuestion()
        {
            if (!Chainloader.PluginInfos.TryGetValue(PluginId, out PluginInfo info) || info.Instance == null)
            {
                return () => false;
            }

            Func<bool> question = s_names.Select(name => FindQuestion(info.Instance, name.Part, name.Answer)).FirstOrDefault(found => found != null);
            if (question == null)
            {
                BuildablesPlugin.Log.LogWarning("This version of Building Tools does not tell whether precise rotation is on.");
                return () => false;
            }

            return question;
        }

        /// <returns>Null when this version has other names.</returns>
        private static Func<bool> FindQuestion(object plugin, string partName, string answerName)
        {
            // Looked up by hand, because AccessTools writes a warning for every name that does not exist.
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo part = plugin.GetType().GetProperty(partName, Any);
            PropertyInfo answer = part?.PropertyType.GetProperty(answerName, Any);
            if (answer == null || answer.PropertyType != typeof(bool))
            {
                return null;
            }

            return () => part.GetValue(plugin) is object current && (bool)answer.GetValue(current);
        }
    }
}
