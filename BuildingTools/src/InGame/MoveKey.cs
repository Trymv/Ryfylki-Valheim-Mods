using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// The key that picks up a selection or a room again. It is also the key for the map, which must not open then.
    /// </summary>
    internal sealed class MoveKey
    {
        private int _usedFrame = -1;

        public static KeyCode Key => BuildingToolsPlugin.Instance.MoveBoxKey.Value;

        public bool ReadPress()
        {
            bool isPressed = ZInput.GetKeyDown(Key, false);
            _usedFrame = isPressed ? Time.frameCount : _usedFrame;
            return isPressed;
        }

        /// <param name="canMove">True while the key does something for the tool in use.</param>
        public bool IsTakenFromGame(string buttonName, bool canMove)
        {
            // The tool stops using the key when it is pressed, which can be before the game asks for it.
            return buttonName == "Map" && (canMove || Time.frameCount - _usedFrame <= 1) && ZInput.GetKey(Key, false);
        }
    }
}
