using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using RyfylkiBuildables.Common;

namespace RyfylkiBuildables.Building
{
    /// <summary>Asks Ryfylki - Building Tools whether its precise rotation is on, as that uses the same keys. Works without that mod.</summary>
    internal static class BuildingTools
    {
        private const string PluginId = "trym.valheim.ryfylki.buildingtools";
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

            object plugin = info.Instance;
            PropertyInfo rotation = AccessTools.Property(plugin.GetType(), "Rotating");
            PropertyInfo isInUse = rotation == null ? null : AccessTools.Property(rotation.PropertyType, "IsInUse");
            if (isInUse == null)
            {
                BuildablesPlugin.Log.LogWarning("This version of Building Tools does not tell whether precise rotation is on.");
                return () => false;
            }

            return () => rotation.GetValue(plugin) is object current && (bool)isInUse.GetValue(current);
        }
    }
}
