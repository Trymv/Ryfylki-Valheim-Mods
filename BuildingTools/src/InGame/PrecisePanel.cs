using System;
using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>One line in the panel: the keys to use, what they do and the value now.</summary>
    internal sealed class PanelLine
    {
        public PanelLine(string text, string value, params PanelKey[] keys)
        {
            Text = text;
            Value = value;
            Keys = keys;
        }

        public string Text { get; }

        public string Value { get; }

        public IReadOnlyList<PanelKey> Keys { get; }

        /// <summary>True when the wheel changes this now, because exactly these keys are held.</summary>
        public bool IsChosen { get; set; }

        /// <summary>The color of the arrow that shows this direction, or null.</summary>
        public Color? Color { get; set; }
    }

    internal sealed class PanelKey
    {
        public PanelKey(string name, bool isPressed)
        {
            Name = name;
            IsPressed = isPressed;
        }

        public string Name { get; }

        public bool IsPressed { get; }
    }

    /// <summary>The panel of precise rotation and moving. The keys look like keys, and light up while they are pressed.</summary>
    internal sealed class PrecisePanel
    {
        private const float Width = 500f;
        private const float LineHeight = 36f;
        private const float KeyHeight = 27f;
        private const float KeyDepth = 4f;
        private const float Margin = 12f;

        // Wide enough for the longest line: Left Alt + Shift + Scroll.
        private const float KeysWidth = 252f;

        private static readonly Color KeySide = new Color(0.28f, 0.28f, 0.3f, 1f);
        private static readonly Color KeyTop = new Color(0.86f, 0.86f, 0.88f, 1f);
        private static readonly Color PressedSide = new Color(0.6f, 0.36f, 0.05f, 1f);
        private static readonly Color PressedTop = new Color(1f, 0.7f, 0.25f, 1f);
        private static readonly Color ChosenLine = new Color(1f, 1f, 1f, 0.14f);
        private static readonly Color OtherTab = new Color(1f, 1f, 1f, 0.12f);

        private readonly GuiPainter _painter = new GuiPainter();

        public static string NameOf(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftAlt:
                    return "Left Alt";
                case KeyCode.RightAlt:
                    return "Right Alt";
                default:
                    return key.ToString();
            }
        }

        public void Draw(IReadOnlyList<string> tabs, int chosenTab, IReadOnlyList<PanelLine> lines, string hint)
        {
            float scale = GuiPainter.Scale;
            float lineHeight = LineHeight * scale;
            Rect panel = new Rect(40f * scale, Screen.height * 0.32f, Width * scale, (lineHeight * (lines.Count + (hint.Length > 0 ? 2 : 1))) + (Margin * scale));
            GuiPainter.Fill(panel, GuiPainter.PanelColor);
            DrawTabs(new Rect(panel.x, panel.y, panel.width, lineHeight), tabs, chosenTab);
            for (int i = 0; i < lines.Count; i++)
            {
                DrawLine(new Rect(panel.x, panel.y + ((i + 1) * lineHeight) + (Margin * 0.5f * scale), panel.width, lineHeight), lines[i], scale);
            }

            if (hint.Length > 0)
            {
                _painter.Text(new Rect(panel.x, panel.yMax - lineHeight, panel.width, lineHeight), hint, GuiPainter.HintColor, 17);
            }
        }

        private void DrawTabs(Rect area, IReadOnlyList<string> tabs, int chosenTab)
        {
            float width = area.width / tabs.Count;
            for (int i = 0; i < tabs.Count; i++)
            {
                Rect tab = new Rect(area.x + (i * width), area.y, width, area.height);
                GuiPainter.Fill(tab, i == chosenTab ? GuiPainter.ChosenColor : OtherTab);
                _painter.Text(tab, tabs[i], i == chosenTab ? Color.black : Color.white, 20);
            }
        }

        private void DrawLine(Rect area, PanelLine line, float scale)
        {
            if (line.IsChosen)
            {
                GuiPainter.Fill(area, ChosenLine);
            }

            float margin = Margin * scale;
            float left = area.x + margin;
            for (int i = 0; i < line.Keys.Count; i++)
            {
                left = DrawKey(left, area, line.Keys[i], scale) + (6f * scale);
            }

            float textStart = area.x + margin + (KeysWidth * scale);
            if (line.Color.HasValue)
            {
                float size = 12f * scale;
                GuiPainter.Fill(new Rect(textStart, area.center.y - (size * 0.5f), size, size), line.Color.Value);
                textStart += size + (6f * scale);
            }

            Rect text = new Rect(textStart, area.y, area.xMax - margin - textStart, area.height);
            _painter.Text(text, line.Text, Color.white, 18, TextAnchor.MiddleLeft);
            _painter.Text(text, line.Value, Color.white, 18, TextAnchor.MiddleRight);
        }

        /// <summary>Returns where the key ends. A pressed key is pushed down.</summary>
        private float DrawKey(float left, Rect line, PanelKey key, float scale)
        {
            float width = Math.Max(KeyHeight, 18f + (key.Name.Length * 9f)) * scale;
            float depth = KeyDepth * scale;
            Rect whole = new Rect(left, line.center.y - (KeyHeight * 0.5f * scale), width, KeyHeight * scale);
            float pushed = key.IsPressed ? depth * 0.75f : 0f;
            GuiPainter.Fill(new Rect(whole.x, whole.y + pushed, whole.width, whole.height - pushed), key.IsPressed ? PressedSide : KeySide);
            float edge = 1.5f * scale;
            Rect top = new Rect(whole.x + edge, whole.y + edge + pushed, whole.width - (edge * 2f), whole.height - depth - edge);
            GuiPainter.Fill(top, key.IsPressed ? PressedTop : KeyTop);

            // Text has some empty space around it, and would be cut off in an area as low as a key.
            float space = 6f * scale;
            _painter.Text(new Rect(top.x, top.y - space, top.width, top.height + (space * 2f)), key.Name, Color.black, 16);
            return whole.xMax;
        }
    }
}
