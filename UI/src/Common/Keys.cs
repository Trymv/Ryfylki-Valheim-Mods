using System;
using BepInEx.Configuration;
using Ryfylki.Shared;
using UnityEngine;

namespace RyfylkiUI.Common
{
    internal static class Keys
    {
        /// <summary>Quality of Life+ hides the key of its tool menu from other mods while the menu is open, so it is asked first.</summary>
        public static bool IsArrowKeyHeld => ModLinks.Find<Func<bool>>(ModLinks.IsMenuKeyHeld)?.Invoke() ?? IsHeld(UiPlugin.Options.ArrowWheelKey);

        public static bool IsPressed(ConfigEntry<KeyCode> key) => key.Value != KeyCode.None && ZInput.GetKeyDown(key.Value, false);

        /// <summary>False while the player writes, has a window open or cannot act.</summary>
        public static bool CanPlay(Player player) => !UiPlugin.Settings.IsBlockingInput && GameAccess.CanTakeInput(player);

        private static bool IsHeld(ConfigEntry<KeyCode> key) => key.Value != KeyCode.None && ZInput.GetKey(key.Value, false);
    }
}
