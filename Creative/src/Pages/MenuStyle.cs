using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>The look of the menu, made to fit with the inventory of the game.</summary>
    internal static class MenuStyle
    {
        public const float RowHeight = 32f;
        public const float Gap = 6f;

        private static readonly Color s_orange = new Color(1f, 0.82f, 0.45f);
        private static readonly Color s_buttonColor = new Color(0.22f, 0.17f, 0.13f);
        private static readonly Color s_hoverColor = new Color(0.34f, 0.26f, 0.19f);
        private static readonly Color s_chosenColor = new Color(1f, 0.74f, 0.3f);
        private static readonly Color s_fieldColor = new Color(0.17f, 0.15f, 0.13f);
        private static readonly Color s_textColor = new Color(1f, 0.98f, 0.94f);
        private static readonly Color s_textOnChosen = new Color(0.08f, 0.05f, 0.02f);

        private static readonly Dictionary<Sprite, Rect> s_coordinates = new Dictionary<Sprite, Rect>();
        private static GUIStyle s_label;

        public static GUIStyle Title { get; private set; }

        public static GUIStyle Heading { get; private set; }

        public static GUIStyle Label => s_label;

        public static GUIStyle Hint { get; private set; }

        public static GUIStyle Button { get; private set; }

        public static GUIStyle ChosenButton { get; private set; }

        public static GUIStyle OnButton { get; private set; }

        public static GUIStyle OffButton { get; private set; }

        public static GUIStyle Field { get; private set; }

        /// <summary>Must be called from OnGUI, because the standard look is not available elsewhere.</summary>
        public static void Prepare()
        {
            // Textures are lost when the game loads another world.
            if (s_label != null && Button.normal.background != null)
            {
                return;
            }

            Font textFont = FindFont("AveriaSerifLibre-Bold");
            Font titleFont = FindFont("Norsebold");
            s_label = MakeText(textFont, 18, s_textColor, TextAnchor.MiddleLeft);
            Title = MakeText(titleFont, 32, s_orange, TextAnchor.MiddleCenter);
            Heading = MakeText(textFont, 21, s_orange, TextAnchor.LowerLeft);
            Hint = MakeText(textFont, 16, new Color(0.94f, 0.9f, 0.82f), TextAnchor.MiddleLeft);
            Texture2D hover = MakeTexture(s_hoverColor);
            Button = MakeButton(textFont, MakeTexture(s_buttonColor), hover, s_textColor);
            ChosenButton = MakeButton(textFont, MakeTexture(s_chosenColor), MakeTexture(s_chosenColor), s_textOnChosen);
            OnButton = MakeButton(textFont, MakeTexture(new Color(0.13f, 0.38f, 0.12f)), MakeTexture(new Color(0.18f, 0.46f, 0.16f)), Color.white);
            OffButton = MakeButton(textFont, MakeTexture(s_buttonColor), hover, s_textColor);
            Field = MakeButton(textFont, MakeTexture(s_fieldColor), MakeTexture(s_fieldColor), Color.white);
            Field.alignment = TextAnchor.MiddleLeft;
            Field.wordWrap = false;
            Field.focused.background = Field.normal.background;
            Field.focused.textColor = Color.white;
            Field.clipping = TextClipping.Clip;
        }

        /// <summary>One line of text, made smaller when it is too long for its place.</summary>
        public static void DrawLine(Rect area, string text, GUIStyle style)
        {
            const int SmallestSize = 9;
            GUIContent content = new GUIContent(text);
            int normalSize = style.fontSize;
            style.wordWrap = false;
            float width = style.CalcSize(content).x;
            style.fontSize = Mathf.Clamp(Mathf.FloorToInt(normalSize * area.width / width), SmallestSize, normalSize);
            GUI.Label(area, content, style);
            style.fontSize = normalSize;
            style.wordWrap = true;
        }

        public static void Fill(Rect area, Color color)
        {
            Color normalColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = normalColor;
        }

        /// <summary>Pictures in the game are parts of larger textures.</summary>
        public static void DrawIcon(Rect area, Sprite icon)
        {
            if (icon == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Rect coordinates = FindCoordinates(icon);
            Texture2D texture = icon.texture;
            Vector2 size = new Vector2(coordinates.width * texture.width, coordinates.height * texture.height);
            size *= Mathf.Min(area.width / size.x, area.height / size.y);
            GUI.DrawTextureWithTexCoords(new Rect(area.center - (size * 0.5f), size), texture, coordinates);
        }

        /// <summary>From the corners of the picture, as its rectangle is not available when it is packed tightly.</summary>
        private static Rect FindCoordinates(Sprite icon)
        {
            if (!s_coordinates.TryGetValue(icon, out Rect coordinates))
            {
                Vector2[] corners = icon.uv;
                coordinates = Rect.MinMaxRect(corners.Min(corner => corner.x), corners.Min(corner => corner.y), corners.Max(corner => corner.x), corners.Max(corner => corner.y));
                s_coordinates[icon] = coordinates;
            }

            return coordinates;
        }

        /// <summary>The game calculates light in linear colours, which makes every text darker than its colour says.</summary>
        private static Color Shown(Color color) => QualitySettings.activeColorSpace == ColorSpace.Linear ? color.gamma : color;

        private static Font FindFont(string name)
        {
            Font font = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(found => string.Equals(found.name, name, StringComparison.OrdinalIgnoreCase));
            if (font == null)
            {
                CreativePlugin.Log.LogInfo($"The font {name} was not found, so the menu uses the standard font.");
            }

            return font;
        }

        private static GUIStyle MakeText(Font font, int size, Color color, TextAnchor anchor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = true, richText = false };
            style.font = font == null ? style.font : font;
            style.normal.textColor = Shown(color);
            return style;
        }

        private static GUIStyle MakeButton(Font font, Texture2D background, Texture2D hover, Color textColor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(6, 6, 3, 3),
                margin = new RectOffset(2, 2, 2, 2),
                clipping = TextClipping.Clip,
                wordWrap = false
            };
            style.font = font == null ? style.font : font;
            textColor = Shown(textColor);
            style.normal.background = background;
            style.normal.textColor = textColor;
            foreach (GUIStyleState state in new[] { style.hover, style.active })
            {
                state.background = hover;
                state.textColor = textColor;
            }

            return style;
        }

        private static Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
