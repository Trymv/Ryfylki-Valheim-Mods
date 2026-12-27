using UnityEngine;
using UnityEngine.InputSystem;

namespace RyfylkiBuildables.Common
{
    /// <summary>English names of keys. The game takes names such as Space from the language of the keyboard in Windows.</summary>
    internal static class KeyNames
    {
        /// <param name="button">The game's name for what the key does, such as Jump.</param>
        public static string Of(string button)
        {
            string name = Localization.instance.Localize("$KEY_" + button);
            ZInput.ButtonDef definition = ZInput.instance?.GetButtonDef(button);

            // Letters must follow the keyboard, because the English name is for the place of the key.
            if (name.Length <= 1 || definition == null || definition.ButtonAction.bindings.Count == 0 || ZInput.IsGamepadActive())
            {
                return name;
            }

            string path = definition.ButtonAction.bindings[0].effectivePath;
            return string.IsNullOrEmpty(path) ? name : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        public static string Of(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftControl:
                case KeyCode.RightControl:
                    return "Ctrl";
                case KeyCode.LeftAlt:
                case KeyCode.RightAlt:
                    return "Alt";
                case KeyCode.LeftShift:
                case KeyCode.RightShift:
                    return "Shift";
                default:
                    return key.ToString();
            }
        }
    }
}
