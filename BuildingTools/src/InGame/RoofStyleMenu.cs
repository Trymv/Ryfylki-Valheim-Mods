using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Shows a picture of every roof style, with the chosen one marked.</summary>
    internal sealed class RoofStyleMenu : IDisposable
    {
        private const int PictureWidth = 112;
        private const int PictureHeight = 84;
        private const float PixelsPerMetre = 14f;

        private static readonly RoofStyle[] Styles = (RoofStyle[])Enum.GetValues(typeof(RoofStyle));
        private static readonly Color ThatchColor = new Color(0.78f, 0.62f, 0.36f);

        private readonly Dictionary<RoofStyle, Texture2D> _pictures = new Dictionary<RoofStyle, Texture2D>();
        private GUIStyle _textStyle;

        public static RoofStyle StyleAfter(RoofStyle current, int steps)
        {
            // The list goes downwards, and scrolling up gives positive steps.
            return Styles[(int)Mathf.Repeat(Array.IndexOf(Styles, current) - steps, Styles.Length)];
        }

        public void Draw(RoofStyle chosen)
        {
            float scale = Screen.height / 1080f;
            float cardWidth = PictureWidth * 1.35f * scale;
            float cardHeight = PictureHeight * 1.35f * scale;
            float textHeight = 28f * scale;
            float gap = 12f * scale;
            float panelHeight = ((cardHeight + textHeight + gap) * Styles.Length) + (textHeight * 2f) + (gap * 2f);
            float panelWidth = cardWidth + (gap * 8f);
            Rect panel = new Rect(
                Screen.width - panelWidth - (40f * scale), (Screen.height - panelHeight) * 0.55f, panelWidth, panelHeight);
            GuiPainter.Fill(panel, GuiPainter.PanelColor);
            PrepareText(scale);
            float y = panel.y + gap;
            foreach (RoofStyle style in Styles)
            {
                Rect card = new Rect(panel.x + ((panelWidth - cardWidth) * 0.5f), y, cardWidth, cardHeight + textHeight);
                DrawCard(card, style, style == chosen, textHeight);
                y += card.height + gap;
            }

            GUI.Label(new Rect(panel.x, y, panelWidth, textHeight), "Shift + scroll: style", _textStyle);
            GUI.Label(new Rect(panel.x, y + textHeight, panelWidth, textHeight), "Scroll: turn", _textStyle);
        }

        public void Dispose()
        {
            foreach (Texture2D picture in _pictures.Values)
            {
                Object.Destroy(picture);
            }
        }

        private void DrawCard(Rect card, RoofStyle style, bool isChosen, float textHeight)
        {
            if (isChosen)
            {
                const float FrameWidth = 4f;
                GuiPainter.Fill(new Rect(
                    card.x - FrameWidth, card.y - FrameWidth, card.width + (FrameWidth * 2f), card.height + FrameWidth), GuiPainter.ChosenColor);
                GuiPainter.Fill(card, new Color(0.12f, 0.1f, 0.08f, 1f));
            }

            GUI.DrawTexture(new Rect(card.x, card.y, card.width, card.height - textHeight), PictureOf(style));
            GUI.Label(new Rect(card.x, card.yMax - textHeight, card.width, textHeight), style.ToString(), _textStyle);
        }

        private void PrepareText(float scale)
        {
            _textStyle = _textStyle ?? new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            _textStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(18f * scale));
            _textStyle.normal.textColor = Color.white;
        }

        private Texture2D PictureOf(RoofStyle style)
        {
            if (!_pictures.TryGetValue(style, out Texture2D picture) || picture == null)
            {
                picture = CreatePicture(style);
                _pictures[style] = picture;
            }

            return picture;
        }

        /// <summary>A small house seen from above, planned in the same way as the real roofs.</summary>
        private static Texture2D CreatePicture(RoofStyle style)
        {
            Vector2[] house = new[] { new Vector2(0.5f, 0.75f), new Vector2(7.5f, 0.75f), new Vector2(7.5f, 5.25f), new Vector2(0.5f, 5.25f) };
            RoofOutline outline = RoofOutline.FromRoom(house);
            List<RoofSide> sides = RoofPlanner.CreateSides(outline, RoofStyles.FindSlopingSides(outline, style, 0));
            Texture2D picture = new Texture2D(PictureWidth, PictureHeight, TextureFormat.RGBA32, false);
            Color[] pixels = Enumerable.Range(0, PictureWidth * PictureHeight)
                .Select(i => new Vector2((i % PictureWidth) + 0.5f, (i / PictureWidth) + 0.5f) / PixelsPerMetre)
                .Select(point => ColorAt(sides, point))
                .ToArray();
            picture.SetPixels(pixels);
            picture.Apply();
            return picture;
        }

        private static Color ColorAt(List<RoofSide> sides, Vector2 point)
        {
            RoofSide side = sides.Find(candidate =>
                candidate.Areas.Exists(area => PolygonMath.Contains(area.Points, point)));
            if (side == null)
            {
                return Color.clear;
            }

            // Light from the upper left, brighter towards the ridge, and a dark line between the rows of thatch.
            float height = Vector2.Dot(point - side.Start, side.Inward);
            float light = 0.72f - (Vector2.Dot(side.Inward, new Vector2(-0.55f, 0.83f)) * 0.24f) + (height * 0.03f);
            float rowShade = Mathf.Repeat(height, 0.75f) < 0.09f ? 0.75f : 1f;
            Color color = ThatchColor * (light * rowShade);
            color.a = 1f;
            return color;
        }
    }
}
