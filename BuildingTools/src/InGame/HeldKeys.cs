using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal static class HeldKeys
    {
        public static bool IsBuildKeyHeld => ZInput.GetKey(BuildingToolsPlugin.Instance.SimKey.Value, false);

        public static bool IsRemoveSpawnKeyHeld => ZInput.GetKey(BuildingToolsPlugin.Instance.RemoveSpawnKey.Value, false);

        public static bool IsShiftHeld => ZInput.GetKey(KeyCode.LeftShift, false) || ZInput.GetKey(KeyCode.RightShift, false);

        public static bool IsControlHeld => ZInput.GetKey(KeyCode.LeftControl, false) || ZInput.GetKey(KeyCode.RightControl, false);
    }

    /// <summary>
    /// Ctrl is also the key for crouching. While it can be used with the scroll wheel, crouching waits until the key
    /// is released, and only happens when the wheel was not used.
    /// </summary>
    internal sealed class CrouchDelay
    {
        private bool _isWaiting;
        private bool _isWheelUsed;

        public void OnWheelUsed() => _isWheelUsed = true;

        /// <summary>Gets what the game wants to do, and returns what it should do.</summary>
        public bool Filter(bool wantsToCrouch, bool isControlUsedForWheel)
        {
            if (wantsToCrouch && isControlUsedForWheel && HeldKeys.IsControlHeld)
            {
                _isWaiting = true;
                _isWheelUsed = false;
                return false;
            }

            if (_isWaiting && !HeldKeys.IsControlHeld)
            {
                _isWaiting = false;
                return !_isWheelUsed;
            }

            return wantsToCrouch;
        }
    }
}
