using System;
using System.Collections.Generic;
using RyfylkiSettlers.Common;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>What the pages of the window are made of.</summary>
    internal static class Controls
    {
        public const float LineHeight = 34f;
        private const float LabelWidth = 130f;
        private const float HeadingHeight = 36f;
        private const float StarSize = 24f;
        private const float TrackHeight = 10f;

        private static readonly Color s_shadow = new Color(0f, 0f, 0f, 0.9f);
        private static readonly Color s_barBackground = new Color(0f, 0f, 0f, 0.7f);
        private static readonly Color s_sliderFill = new Color(0.78f, 0.48f, 0.15f);

        /// <summary>A part of a page, with a name above it.</summary>
        /// <param name="heading">Null for none.</param>
        /// <param name="drawBeside">Draws something to the right of the name.</param>
        public static void DrawPanel(string heading, Action drawContent, Action drawBeside = null)
        {
            GUILayout.BeginVertical(WindowStyles.Panel);
            if (heading != null)
            {
                DrawHeading(heading, drawBeside);
            }

            drawContent();
            GUILayout.EndVertical();
        }

        /// <summary>The name of something, what it is now, and buttons that change it on the right side.</summary>
        public static void DrawLine(string label, string text, Action drawButtons = null) => DrawLine(label, () => DrawWideText(text, Color.white), drawButtons);

        public static void DrawLine(string label, Action drawContent, Action drawButtons = null)
        {
            GUILayout.BeginHorizontal();
            DrawText(label, LabelWidth, WindowStyles.Beige);
            drawContent();
            drawButtons?.Invoke();
            GUILayout.EndHorizontal();
        }

        public static void DrawText(string text, float width, Color color) => DrawColored(text, color, GUILayout.Width(width), GUILayout.Height(LineHeight));

        /// <summary>Only as wide as the text.</summary>
        public static void DrawText(string text, Color color) => DrawColored(text, color, GUILayout.ExpandWidth(false), GUILayout.Height(LineHeight));

        /// <summary>Takes all the room that is left in the line, and is cut off when there is too little.</summary>
        public static void DrawWideText(string text, Color color) => DrawColored(text, color, GUILayout.MinWidth(10f), GUILayout.ExpandWidth(true), GUILayout.Height(LineHeight));

        /// <summary>With a dark edge, as the game's own texts.</summary>
        public static void DrawShadowed(Rect place, string text, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            Color normalColor = GUI.contentColor;
            Color textColor = style.normal.textColor;
            style.normal.textColor = s_shadow;
            style.hover.textColor = s_shadow;
            GUI.contentColor = Color.white;
            GUI.Label(new Rect(place.x + 1.5f, place.y + 1.5f, place.width, place.height), text, style);
            GUI.Label(new Rect(place.x - 1f, place.y - 1f, place.width, place.height), text, style);
            style.normal.textColor = textColor;
            style.hover.textColor = textColor;
            GUI.contentColor = normalColor;
            GUI.Label(place, text, style);
        }

        /// <param name="tooltip">Shown while the mouse is over the button, also when it cannot be pressed.</param>
        public static void DrawButton(string text, float width, Action onPressed, string tooltip = null) => DrawButton(text, width, onPressed, tooltip, WindowStyles.Button);

        /// <summary>Red, for what takes something away.</summary>
        public static void DrawDangerButton(string text, float width, Action onPressed) => DrawButton(text, width, onPressed, null, WindowStyles.DangerButton);

        public static void DrawTab(string text, float width, bool isChosen, Action onPressed) => DrawButton(text, width, onPressed, null, isChosen ? WindowStyles.ChosenTab : WindowStyles.Tab);

        /// <summary>Shows a tooltip while the mouse is over what was drawn last.</summary>
        public static void ExplainLast(string tooltip)
        {
            if (Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
            {
                CityWindow.ShowTooltip(tooltip);
            }
        }

        /// <summary>A small sign that explains something while the mouse is over it. The text is only made then.</summary>
        public static void DrawInfo(Func<string> describe)
        {
            const float size = 22f;
            Rect place = GUILayoutUtility.GetRect(LineHeight, LineHeight, WindowStyles.Text, GUILayout.Width(LineHeight), GUILayout.Height(LineHeight));
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            bool isHovered = place.Contains(Event.current.mousePosition);
            GUI.DrawTexture(Middle(place, size), isHovered ? InfoSign.Hovered : InfoSign.Normal, ScaleMode.ScaleToFit);
            if (isHovered)
            {
                CityWindow.ShowTooltip(describe() ?? "Nobody knows how to make this");
            }
        }

        public static string DrawField(string text, int longest, float width) => GUILayout.TextField(text, longest, WindowStyles.Field, GUILayout.Width(width), GUILayout.Height(LineHeight));

        /// <summary>The picture and number of each thing that must be paid, in red when the player has too little.</summary>
        public static void DrawCost(Player player, IReadOnlyList<(string Item, int Amount)> cost) => DrawCost(cost, part => CityActions.CanPay(player, new[] { part }));

        public static void DrawCost(IReadOnlyList<(string Item, int Amount)> cost, Func<(string Item, int Amount), bool> isPayable)
        {
            foreach ((string Item, int Amount) part in cost)
            {
                bool canPay = isPayable(part);
                ItemDrop.ItemData item = ObjectDB.instance.GetItemPrefab(part.Item).GetComponent<ItemDrop>().m_itemData;
                Rect icon = GUILayoutUtility.GetRect(LineHeight, LineHeight, WindowStyles.Text, GUILayout.Width(LineHeight), GUILayout.Height(LineHeight));
                GuiTools.DrawSpriteUnscaled(icon, item.GetIcon(), Color.white);
                ExplainLast(item.m_shared.m_name);
                DrawText(part.Amount.ToString(), canPay ? Color.white : WindowStyles.Red);
            }

            GUILayout.Space(8f);
        }

        public static void DrawStars(int count, int most)
        {
            for (int i = 0; i < most; i++)
            {
                Rect place = GUILayoutUtility.GetRect(StarSize, LineHeight, WindowStyles.Text, GUILayout.Width(StarSize), GUILayout.Height(LineHeight));
                GUI.DrawTexture(Middle(place, StarSize), (i < count ? WindowArt.Star : WindowArt.DarkStar).Picture, ScaleMode.ScaleToFit);
            }

            GUILayout.Space(10f);
        }

        /// <param name="share">From 0 to 1.</param>
        public static void DrawBar(float share, string text, float width, Color color)
        {
            const float height = 22f;
            const float edge = 3f;
            Rect place = Middle(GUILayoutUtility.GetRect(width, LineHeight, WindowStyles.Text, GUILayout.Width(width), GUILayout.Height(LineHeight)), height);
            ItemPainter.Fill(place, s_barBackground);
            ItemPainter.Fill(new Rect(place.x + edge, place.y + edge, (place.width - edge * 2f) * Mathf.Clamp01(share), place.height - edge * 2f), color);
            GUI.Box(place, GUIContent.none, WindowStyles.Frame);
            DrawShadowed(place, text, WindowStyles.BarText);
        }

        /// <summary>For numbers from 0 to 100.</summary>
        public static int DrawSlider(int value, float width)
        {
            Rect place = GUILayoutUtility.GetRect(width, LineHeight, WindowStyles.Text, GUILayout.Width(width), GUILayout.Height(LineHeight));
            float knob = WindowStyles.Knob.fixedWidth;
            Rect track = Middle(place, TrackHeight);
            ItemPainter.Fill(track, s_barBackground);
            ItemPainter.Fill(new Rect(track.x, track.y, knob * 0.5f + (track.width - knob) * value / 100f, track.height), s_sliderFill);
            GUI.Box(track, GUIContent.none, WindowStyles.Frame);
            return Mathf.RoundToInt(GUI.HorizontalSlider(Middle(place, knob), value, 0f, 100f, GUIStyle.none, WindowStyles.Knob));
        }

        private static void DrawHeading(string heading, Action drawBeside)
        {
            GUILayout.BeginHorizontal();
            DrawShadowed(GUILayoutUtility.GetRect(10f, HeadingHeight, GUILayout.ExpandWidth(true)), heading, WindowStyles.Heading);
            drawBeside?.Invoke();
            GUILayout.EndHorizontal();
        }

        private static void DrawButton(string text, float width, Action onPressed, string tooltip, GUIStyle style)
        {
            bool isPressed = GUILayout.Button(GUIContent.none, style, GUILayout.Width(width), GUILayout.Height(LineHeight));
            if (Event.current.type == EventType.Repaint)
            {
                DrawShadowed(GUILayoutUtility.GetLastRect(), text, style == WindowStyles.DangerButton ? WindowStyles.DangerText : WindowStyles.ButtonText);
            }

            if (tooltip != null)
            {
                ExplainLast(tooltip);
            }

            if (isPressed)
            {
                CityWindow.AfterDrawing(onPressed);
            }
        }

        private static void DrawColored(string text, Color color, params GUILayoutOption[] size)
        {
            Color normalColor = GUI.contentColor;
            GUI.contentColor = color.gamma;
            GUILayout.Label(text, WindowStyles.Text, size);
            GUI.contentColor = normalColor;
        }

        /// <summary>A lower area in the middle of a line.</summary>
        private static Rect Middle(Rect line, float height) => new Rect(line.x, line.y + (line.height - height) * 0.5f, line.width, height);
    }
}
