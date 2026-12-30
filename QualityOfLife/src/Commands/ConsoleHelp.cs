using System.Collections.Generic;
using System.Linq;
using GUIFramework;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Commands
{
    /// <summary>
    /// Suggestions while writing in the console (F5). Tab uses the marked one, and the arrow keys choose. As long as the line
    /// is empty or comes from the history, the arrow keys go through the history as in the game.
    /// </summary>
    internal static class ConsoleHelp
    {
        private static List<string> s_suggestions = new List<string>();
        private static CommandLine s_line;
        private static string s_text = string.Empty;
        private static string s_textFromHistory;
        private static int s_caret;
        private static bool s_wasArrowHeld;

        public static bool IsOpen => IsOn && Console.IsVisible() && s_text.Length > 0 && Text != null;

        public static IReadOnlyList<string> Suggestions => s_suggestions;

        public static int Selected { get; private set; }

        /// <summary>The written command, or the marked one while its name is still being written.</summary>
        public static CommandText Text { get; private set; }

        public static string CommandName { get; private set; }

        public static int WordIndex => s_line.WordIndex;

        public static RectTransform Field => (RectTransform)Console.instance.m_input.transform;

        private static bool IsOn => QualityOfLifePlugin.Options.ConsoleHelp.Value;

        private static bool IsSuggestionMarked => Selected < s_suggestions.Count;

        private static bool IsChoosing => s_suggestions.Count > 1 && s_text != s_textFromHistory;

        /// <returns>True when a key was used here, so the game must not use it too.</returns>
        private static bool HandleInput(Terminal terminal)
        {
            GuiInputField field = terminal.m_input;
            KeepCaret(field);
            if (field.text != s_text || field.caretPosition != s_caret)
            {
                Read(terminal, field.text, field.caretPosition);
            }

            if (s_text.Length == 0 || field.IsCompositionActive() || ZInput.GetButton("JoyButtonX") || ZInput.GetButton("JoyButtonY"))
            {
                return false;
            }

            if (ZInput.GetKeyDown(KeyCode.Tab, false) || ZInput.GetButtonDown("JoyDPadRight"))
            {
                UseSuggestion(terminal, field);
                return true;
            }

            int step = ReadStep();
            if (step == 0 || !IsChoosing)
            {
                return false;
            }

            Select((Selected + step + s_suggestions.Count) % s_suggestions.Count);
            return true;
        }

        /// <summary>The text field moves its caret to the start or end with the arrow keys, sometimes a frame later.</summary>
        private static void KeepCaret(GuiInputField field)
        {
            bool isArrowHeld = ZInput.GetButton("ChatUp") || ZInput.GetButton("ChatDown");
            if ((isArrowHeld || s_wasArrowHeld) && IsChoosing && field.text == s_text)
            {
                field.caretPosition = s_caret;
            }

            s_wasArrowHeld = isArrowHeld;
        }

        private static int ReadStep()
        {
            if (ZInput.GetButtonDown("ChatUp") || ZInput.GetButtonDown("JoyDPadUp"))
            {
                return -1;
            }

            return ZInput.GetButtonDown("ChatDown") || ZInput.GetButtonDown("JoyDPadDown") ? 1 : 0;
        }

        private static void Read(Terminal terminal, string text, int caret)
        {
            s_textFromHistory = text == s_textFromHistory ? text : null;
            s_text = text;
            s_caret = caret;
            s_line = CommandLine.Read(text, caret);
            if (s_line.WordIndex == 0)
            {
                s_suggestions = s_line.Word.Length == 0 ? new List<string>() : SuggestionFilter.Find(CommandList.Names(terminal), s_line.Word);
                Select(0);
                return;
            }

            CommandName = s_line.Command;
            Text = CommandList.FindText(CommandName);
            s_suggestions = Text == null ? new List<string>() : FindValues(terminal);
            Select(0);
        }

        private static List<string> FindValues(Terminal terminal)
        {
            int restIndex = Text.Parameters.ToList().FindIndex(parameter => parameter.IsRestOfLine) + 1;
            if (restIndex > 0)
            {
                s_line = s_line.WithRestFrom(restIndex);
            }

            CommandParameter current = Text.ParameterAt(s_line.WordIndex);
            if (current == null && s_line.WordIndex == 1)
            {
                // The help of the command names no parameters, but it may still offer values.
                current = new CommandParameter("value", string.Empty, source: ValueSource.Command);
            }

            return current == null ? new List<string>() : SuggestionFilter.Find(CommandList.FindValues(CommandName, current, terminal), s_line.Word);
        }

        private static void Select(int index)
        {
            Selected = index;
            if (s_line.WordIndex > 0)
            {
                return;
            }

            CommandName = IsSuggestionMarked ? s_suggestions[index] : null;
            Text = CommandName == null ? null : CommandList.FindText(CommandName);
        }

        private static void UseSuggestion(Terminal terminal, GuiInputField field)
        {
            if (!IsSuggestionMarked)
            {
                return;
            }

            bool isMoreExpected = Text != null && s_line.WordIndex < Text.Parameters.Count;
            (string text, int caret) = s_line.Replace(s_suggestions[Selected], isMoreExpected);
            field.text = text;
            field.caretPosition = caret;
            Read(terminal, text, caret);
        }

        [HarmonyPatch(typeof(Terminal), "UpdateInput")]
        internal static class InputPatch
        {
            private static bool Prefix(Terminal __instance) => !IsOn || !(__instance is Console) || !HandleInput(__instance);

            private static void Postfix(Terminal __instance, bool __runOriginal)
            {
                if (!(__instance is Console))
                {
                    return;
                }

                if (__runOriginal && ReadStep() != 0)
                {
                    s_textFromHistory = __instance.m_input.text;
                }

                // The game writes its own suggestions here, without explanations.
                if (__instance.m_search != null && __instance.m_search.enabled == IsOn)
                {
                    __instance.m_search.enabled = !IsOn;
                }
            }
        }
    }
}
