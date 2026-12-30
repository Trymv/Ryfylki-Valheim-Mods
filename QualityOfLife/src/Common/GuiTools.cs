using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>Text and boxes on the screen, in the font of the game. Sizes are for a screen that is 1080 high.</summary>
    internal static class GuiTools
    {
        public const float DesignHeight = 1080f;
        private static Font s_font;
        private static bool s_isFontSearched;

        public static float Scale => Screen.height / DesignHeight;

        public static float Width => Screen.width / Scale;

        public static Color Orange { get; } = new Color(1f, 0.8f, 0.4f);

        public static void Fill(Rect area, Color color)
        {
            Color normalColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(Scaled(area), Texture2D.whiteTexture);
            GUI.color = normalColor;
        }

        /// <summary>With a dark shadow, so it can be read on any background.</summary>
        public static void DrawText(Rect area, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            GUIStyle style = Label(size, anchor);
            Rect place = Scaled(area);
            style.normal.textColor = new Color(0f, 0f, 0f, 0.85f * color.a);
            GUI.Label(new Rect(place.x + 1.5f, place.y + 1.5f, place.width, place.height), text, style);
            style.normal.textColor = color.gamma;
            GUI.Label(place, text, style);
        }

        public static void DrawSprite(Rect area, Sprite sprite, Color color)
        {
            if (sprite == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Vector2[] corners = sprite.uv;
            Rect coordinates = Rect.MinMaxRect(corners.Min(corner => corner.x), corners.Min(corner => corner.y), corners.Max(corner => corner.x), corners.Max(corner => corner.y));
            Color normalColor = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(Scaled(area), sprite.texture, coordinates);
            GUI.color = normalColor;
        }

        /// <summary>The place on the screen of a point in the world, or false when it is behind the camera.</summary>
        public static bool TryFindOnScreen(Vector3 worldPoint, out Vector2 place)
        {
            place = Vector2.zero;
            Camera camera = Utils.GetMainCamera();
            if (camera == null)
            {
                return false;
            }

            Vector3 screenPoint = camera.WorldToScreenPoint(worldPoint);
            place = new Vector2(screenPoint.x, Screen.height - screenPoint.y) / Scale;
            return screenPoint.z > 0f;
        }

        public static GUIStyle Label(int size, TextAnchor anchor)
        {
            if (!s_isFontSearched && Player.m_localPlayer != null)
            {
                // This looks through everything that is loaded, so never more than once, and not before the game has loaded its fonts.
                s_isFontSearched = true;
                s_font = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(font => font.name == "AveriaSerifLibre-Bold");
            }

            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(8, Mathf.RoundToInt(size * Scale)), alignment = anchor, wordWrap = false, clipping = TextClipping.Overflow };
            style.font = s_font == null ? style.font : s_font;
            return style;
        }

        private static Rect Scaled(Rect area) => new Rect(area.x * Scale, area.y * Scale, area.width * Scale, area.height * Scale);
    }
}
