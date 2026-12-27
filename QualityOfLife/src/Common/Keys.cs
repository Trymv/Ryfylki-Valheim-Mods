using BepInEx.Configuration;
using UnityEngine;

namespace RyfylkiQualityOfLife.Common
{
    internal static class Keys
    {
        private const string ShiftButton = "AltPlace";

        public static bool IsShiftHeld => ZInput.GetButton(ShiftButton);

        public static bool IsCtrlHeld => ZInput.GetKey(KeyCode.LeftControl, false) || ZInput.GetKey(KeyCode.RightControl, false);

        public static bool IsPressed(ConfigEntry<KeyCode> key) => key.Value != KeyCode.None && ZInput.GetKeyDown(key.Value, false);

        public static bool IsHeld(ConfigEntry<KeyCode> key) => key.Value != KeyCode.None && ZInput.GetKey(key.Value, false);

        /// <summary>False while the player writes, has a window open or cannot act.</summary>
        public static bool CanPlay(Player player) => !QualityOfLifePlugin.Settings.IsBlockingInput && GameAccess.CanTakeInput(player);
    }
}
