using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>
    /// Pictures of the game's own windows. They are copied out of the large picture that the game keeps them in, because the
    /// styles of a window need a picture of their own.
    /// </summary>
    internal static class WindowArt
    {
        private static readonly Dictionary<string, Art> s_pictures = new Dictionary<string, Art>();
        private static readonly Dictionary<Color, Texture2D> s_plain = new Dictionary<Color, Texture2D>();
        private static readonly Color s_dark = new Color(0.07f, 0.055f, 0.05f, 0.98f);

        /// <summary>Darker and greyer than the original, so text is easy to read on it.</summary>
        public static Art Board => Get("woodpanel_trophys", new Color(0.44f, 0.53f, 0.68f), Color.clear);

        public static Art Panel => Get("panel_interior_bkg_128", Color.white, Color.clear);

        /// <summary>For what lies on top of the window.</summary>
        public static Art SolidPanel => Get("panel_interior_bkg_128", Color.white, s_dark);

        public static Art Button => Get("button", Color.white, Color.clear);

        public static Art HoveredButton => Get("button_highlight", Color.white, Color.clear);

        public static Art PressedButton => Get("button_pressed", Color.white, Color.clear);

        public static Art DangerButton => Get("button", new Color(1.6f, 0.42f, 0.36f), Color.clear);

        public static Art HoveredDangerButton => Get("button_highlight", new Color(1.7f, 0.5f, 0.42f), Color.clear);

        public static Art Tab => Get("button_tab", Color.white, Color.clear);

        public static Art HoveredTab => Get("button_tab_hover", Color.white, Color.clear);

        public static Art ChosenTab => Get("button_tab_selected", Color.white, Color.clear);

        public static Art Field => Get("text_field", Color.white, Color.clear);

        public static Art HoveredField => Get("text_field_highlight", Color.white, Color.clear);

        public static Art Frame => Get("panel_border_128", Color.white, Color.clear);

        public static Art Knob => Get("checkbox", Color.white, Color.clear);

        public static Art Braid => Get("BraidLineHorisontalMedium", Color.white, Color.clear);

        public static Art Star => Get("craft_icon_32", new Color(1.35f, 0.95f, 0.3f), Color.clear);

        public static Art DarkStar => Get("craft_icon_32", new Color(0.3f, 0.28f, 0.27f), Color.clear);

        /// <summary>Copies all pictures. Not while the window is being drawn, as that would disturb the drawing.</summary>
        public static void Load()
        {
            Art[] all =
            {
                Board, Panel, SolidPanel, Button, HoveredButton, PressedButton, DangerButton, HoveredDangerButton, Tab, HoveredTab,
                ChosenTab, Field, HoveredField, Frame, Knob, Braid, Star, DarkStar,
            };
            if (Array.Exists(all, art => !art.IsFromGame))
            {
                SettlersPlugin.Log.LogWarning("Some pictures of the game's windows were not found, so plain ones are used.");
            }
        }

        /// <summary>One colour. Pictures show their colour exactly, while GUI.color is changed by the game's way of drawing.</summary>
        public static Texture2D Plain(Color color)
        {
            if (!s_plain.TryGetValue(color, out Texture2D picture) || picture == null)
            {
                picture = MakePicture(1, 1);
                picture.SetPixel(0, 0, color);
                picture.Apply();
                s_plain[color] = picture;
            }

            return picture;
        }

        private static Art Get(string name, Color tint, Color background)
        {
            string key = $"{name} {tint} {background}";
            if (!s_pictures.TryGetValue(key, out Art art) || art.Picture == null)
            {
                Sprite sprite = GUIManager.Instance.GetSprite(name);
                art = sprite == null ? new Art(Plain(s_dark), new RectOffset(), false) : new Art(Copy(sprite, tint, background), BorderOf(sprite), true);
                s_pictures[key] = art;
            }

            return art;
        }

        private static RectOffset BorderOf(Sprite sprite)
        {
            Vector4 border = sprite.border;
            return new RectOffset(Mathf.RoundToInt(border.x), Mathf.RoundToInt(border.z), Mathf.RoundToInt(border.w), Mathf.RoundToInt(border.y));
        }

        /// <summary>For painting with it.</summary>
        public static Texture2D CopyOf(Sprite sprite) => Copy(sprite, Color.white, Color.clear);

        /// <summary>The original cannot be read directly, but the graphics card can draw it onto something that can.</summary>
        private static Texture2D Copy(Sprite sprite, Color tint, Color background)
        {
            Rect part = sprite.textureRect;
            Texture2D source = sprite.texture;
            int width = Mathf.RoundToInt(part.width);
            int height = Mathf.RoundToInt(part.height);
            RenderTexture before = RenderTexture.active;
            RenderTexture canvas = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Vector2 scale = new Vector2(part.width / source.width, part.height / source.height);
            Graphics.Blit(source, canvas, scale, new Vector2(part.x / source.width, part.y / source.height));
            RenderTexture.active = canvas;
            Texture2D copy = MakePicture(width, height);
            copy.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(canvas);
            copy.SetPixels(Array.ConvertAll(copy.GetPixels(), pixel => Mix(pixel, tint, background)));
            copy.Apply();
            return copy;
        }

        private static Color Mix(Color pixel, Color tint, Color background)
        {
            Color tinted = new Color(Mathf.Min(1f, pixel.r * tint.r), Mathf.Min(1f, pixel.g * tint.g), Mathf.Min(1f, pixel.b * tint.b), pixel.a);
            if (background.a <= 0f)
            {
                return tinted;
            }

            Color mixed = Color.Lerp(background, tinted, pixel.a);
            mixed.a = Mathf.Max(background.a, pixel.a);
            return mixed;
        }

        public static Texture2D MakePicture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        }

        internal sealed class Art
        {
            public Art(Texture2D picture, RectOffset border, bool isFromGame)
            {
                Picture = picture;
                Border = border;
                IsFromGame = isFromGame;
            }

            public Texture2D Picture { get; }

            /// <summary>The edges keep their size when the picture is stretched.</summary>
            public RectOffset Border { get; }

            public bool IsFromGame { get; }
        }
    }
}
