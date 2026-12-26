using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Text and boxes that keep their size compared to the screen.</summary>
    internal sealed class GuiPainter
    {
        public static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color ChosenColor = new Color(1f, 0.7f, 0.25f, 0.95f);

        public static readonly Color HintColor = new Color(1f, 0.87f, 0.6f, 1f);

        private GUIStyle _textStyle;

        public static float Scale => Screen.height / 1080f;

        public static void Fill(Rect area, Color color)
        {
            Color normalColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = normalColor;
        }

        /// <param name="size">Height of the letters on a screen that is 1080 pixels high.</param>
        public void Text(Rect area, string text, Color color, int size, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            _textStyle = _textStyle ?? new GUIStyle(GUI.skin.label) { richText = false };
            _textStyle.alignment = anchor;
            _textStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(size * Scale));
            _textStyle.normal.textColor = color;
            GUI.Label(area, text, _textStyle);
        }

        /// <summary>A list of choices at the left side of the screen.</summary>
        public void DrawMenu(IReadOnlyList<string> choices, int chosen)
        {
            float lineHeight = 34f * Scale;
            Rect panel = new Rect(40f * Scale, Screen.height * 0.36f, 280f * Scale, (lineHeight * (choices.Count + 1)) + (16f * Scale));
            Fill(panel, PanelColor);
            for (int i = 0; i < choices.Count; i++)
            {
                Rect line = new Rect(panel.x, panel.y + (8f * Scale) + (i * lineHeight), panel.width, lineHeight);
                if (i == chosen)
                {
                    Fill(line, ChosenColor);
                }

                Text(line, choices[i], i == chosen ? Color.black : Color.white, 20);
            }

            string hint = choices.Count > 1 ? "Ctrl + scroll: choose" : string.Empty;
            Text(new Rect(panel.x, panel.yMax - lineHeight - (4f * Scale), panel.width, lineHeight), hint, HintColor, 18);
        }

        /// <summary>A bar at the top of the screen for a mode that stays on until Escape.</summary>
        public void DrawMode(string modeName, bool canTurn)
        {
            string turning = canTurn && BuildingToolsPlugin.Instance.HasPreciseRotation.Value
                ? $"    {BuildingToolsPlugin.Instance.RotationKey.Value}: turn and move" : string.Empty;
            float width = 520f * Scale;
            Rect area = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.06f, width, 40f * Scale);
            Fill(area, PanelColor);
            Text(area, $"{modeName}{turning}    Esc: exit", Color.white, 22);
        }

        public void ShadowedText(Rect area, string text, int size)
        {
            Text(new Rect(area.x + 1.5f, area.y + 1.5f, area.width, area.height), text, Color.black, size, TextAnchor.UpperCenter);
            Text(area, text, Color.white, size, TextAnchor.UpperCenter);
        }
    }
}
