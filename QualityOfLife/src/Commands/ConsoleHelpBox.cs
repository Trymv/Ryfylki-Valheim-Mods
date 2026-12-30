using System.Collections.Generic;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Commands
{
    /// <summary>Draws the suggestions beside the text field of the console.</summary>
    internal static class ConsoleHelpBox
    {
        private const float Width = 1000f;
        private const float Padding = 10f;
        private const float Gap = 6f;
        private const float LineHeight = 24f;
        private const float NameWidth = 300f;
        private const int TextSize = 17;
        private const int MostRows = 10;
        private const string KeysText = "Tab uses the marked one, up and down choose";
        private static readonly Color s_background = new Color(0.05f, 0.05f, 0.05f, 0.95f);
        private static readonly Color s_marked = new Color(1f, 0.8f, 0.4f, 0.25f);
        private static readonly Color s_soft = new Color(0.72f, 0.72f, 0.72f);

        private static Terminal Terminal => Console.instance;

        public static void Draw()
        {
            if (Event.current.type != EventType.Repaint || !ConsoleHelp.IsOpen)
            {
                return;
            }

            string description = DescribeCommand();
            string parameter = DescribeParameter();
            float width = Mathf.Min(Width, GuiTools.Width - 2f * Padding);
            float innerWidth = width - 2f * Padding;
            float descriptionHeight = HeightOf(description, innerWidth);
            float parameterHeight = HeightOf(parameter, innerWidth);
            int rowCount = Mathf.Min(MostRows, ConsoleHelp.Suggestions.Count);
            float rowsHeight = rowCount == 0 ? 0f : Gap + (rowCount + 1) * LineHeight;
            float height = 2f * Padding + LineHeight + descriptionHeight + parameterHeight + rowsHeight;

            Rect box = Place(width, height);
            GuiTools.Fill(box, s_background);
            Rect line = new Rect(box.x + Padding, box.y + Padding, innerWidth, LineHeight);
            DrawSignature(line);
            line.y += LineHeight;
            DrawText(new Rect(line.x, line.y, innerWidth, descriptionHeight), description, s_soft, true);
            line.y += descriptionHeight;
            DrawText(new Rect(line.x, line.y, innerWidth, parameterHeight), parameter, GuiTools.Orange, true);
            line.y += parameterHeight + Gap;
            if (rowCount > 0)
            {
                DrawRows(line, rowCount);
            }
        }

        private static string DescribeCommand()
        {
            string description = ConsoleHelp.Text.Description;
            return CommandList.IsWaitingForCheats(ConsoleHelp.CommandName, Terminal) ? $"{description} Write devcommands first to use this.".TrimStart() : description;
        }

        private static string DescribeParameter()
        {
            CommandParameter parameter = ConsoleHelp.Text.ParameterAt(ConsoleHelp.WordIndex);
            if (parameter == null)
            {
                return string.Empty;
            }

            string optional = parameter.IsOptional ? " (not needed)" : string.Empty;
            return parameter.Description.Length == 0 ? parameter.Name + optional : $"{parameter.Name}{optional}: {parameter.Description}";
        }

        /// <summary>The command with all its parameters, and the one that is being written in orange.</summary>
        private static void DrawSignature(Rect line)
        {
            float x = line.x + DrawWord(line, ConsoleHelp.CommandName, ConsoleHelp.WordIndex == 0 ? GuiTools.Orange : Color.white);
            for (int i = 0; i < ConsoleHelp.Text.Parameters.Count; i++)
            {
                CommandParameter parameter = ConsoleHelp.Text.Parameters[i];
                string word = parameter.IsOptional ? $"[{parameter.Name}]" : $"<{parameter.Name}>";
                x += DrawWord(new Rect(x, line.y, line.xMax - x, line.height), word, ConsoleHelp.WordIndex == i + 1 ? GuiTools.Orange : s_soft);
            }
        }

        /// <returns>The width it took, with the space behind it.</returns>
        private static float DrawWord(Rect place, string word, Color color)
        {
            DrawText(place, word, color, false);
            return (MakeStyle(false).CalcSize(new GUIContent(word)).x / GuiTools.Scale) + Padding;
        }

        private static void DrawRows(Rect line, int rowCount)
        {
            IReadOnlyList<string> suggestions = ConsoleHelp.Suggestions;
            int first = Mathf.Clamp(ConsoleHelp.Selected - (rowCount / 2), 0, suggestions.Count - rowCount);
            for (int i = first; i < first + rowCount; i++)
            {
                DrawRow(line, suggestions[i], i == ConsoleHelp.Selected);
                line.y += LineHeight;
            }

            DrawText(line, $"{ConsoleHelp.Selected + 1} of {suggestions.Count}. {KeysText}", s_soft, false);
        }

        private static void DrawRow(Rect line, string name, bool isMarked)
        {
            if (isMarked)
            {
                GuiTools.Fill(line, s_marked);
            }

            if (ConsoleHelp.WordIndex > 0)
            {
                DrawText(line, name, Color.white, false);
                return;
            }

            bool isUsable = !CommandList.IsWaitingForCheats(name, Terminal);
            DrawText(new Rect(line.x, line.y, NameWidth - Padding, line.height), name, isUsable ? Color.white : s_soft, false);
            DrawText(new Rect(line.x + NameWidth, line.y, line.width - NameWidth, line.height), CommandList.FindText(name).Description, s_soft, false);
        }

        /// <summary>Below the text field when there is room, otherwise above it.</summary>
        private static Rect Place(float width, float height)
        {
            Vector3[] corners = new Vector3[4];
            ConsoleHelp.Field.GetWorldCorners(corners);
            Canvas canvas = ConsoleHelp.Field.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 lowest = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 highest = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            float below = ((Screen.height - lowest.y) / GuiTools.Scale) + Gap;
            float above = ((Screen.height - highest.y) / GuiTools.Scale) - Gap - height;
            float x = Mathf.Clamp(lowest.x / GuiTools.Scale, 0f, GuiTools.Width - width);
            return new Rect(x, below + height <= GuiTools.DesignHeight ? below : Mathf.Max(0f, above), width, height);
        }

        private static float HeightOf(string text, float width)
        {
            return text.Length == 0 ? 0f : MakeStyle(true).CalcHeight(new GUIContent(text), width * GuiTools.Scale) / GuiTools.Scale;
        }

        private static void DrawText(Rect area, string text, Color color, bool isWrapped)
        {
            GUIStyle style = MakeStyle(isWrapped);
            style.normal.textColor = color.gamma;
            GUI.Label(new Rect(area.x * GuiTools.Scale, area.y * GuiTools.Scale, area.width * GuiTools.Scale, area.height * GuiTools.Scale), text, style);
        }

        private static GUIStyle MakeStyle(bool isWrapped)
        {
            GUIStyle style = GuiTools.Label(TextSize, isWrapped ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            style.wordWrap = isWrapped;
            style.clipping = TextClipping.Clip;
            style.richText = false;
            style.padding = new RectOffset();
            return style;
        }
    }
}
