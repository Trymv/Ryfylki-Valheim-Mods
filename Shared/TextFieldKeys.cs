using UnityEngine;

namespace Ryfylki.Shared
{
    /// <summary>Keys that work the same in every text field of the Ryfylki mods.</summary>
    internal static class TextFieldKeys
    {
        /// <summary>Enter ends the writing and gives the keys back to the game. The text stays. Call this from OnGUI.</summary>
        public static void LeaveFieldOnEnter()
        {
            Event current = Event.current;
            bool isEnter = current.type == EventType.KeyDown && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter);
            if (isEnter && GUIUtility.keyboardControl != 0)
            {
                GUIUtility.keyboardControl = 0;
                current.Use();
            }
        }
    }
}
