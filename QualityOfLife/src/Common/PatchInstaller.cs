using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>
    /// Installs each group of patches by itself. After an update of the game, one feature that no longer fits must not
    /// take all the others with it.
    /// </summary>
    internal static class PatchInstaller
    {
        public static void PatchAll(Harmony harmony, ManualLogSource log)
        {
            IEnumerable<Type> patchClasses = Assembly.GetExecutingAssembly().GetTypes().Where(type => type.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0);
            foreach (Type patchClass in patchClasses)
            {
                TryPatch(harmony, patchClass, log);
            }
        }

        private static void TryPatch(Harmony harmony, Type patchClass, ManualLogSource log)
        {
            try
            {
                harmony.CreateClassProcessor(patchClass).Patch();
            }
            catch (Exception exception)
            {
                log.LogError($"{patchClass.Name} does not fit this version of the game and is left out: {exception}");
            }
        }
    }
}
