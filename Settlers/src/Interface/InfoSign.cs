using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The letter i in a ring. The game has no such picture.</summary>
    internal static class InfoSign
    {
        private const int Size = 64;

        private static Texture2D s_normal;
        private static Texture2D s_hovered;

        public static Texture2D Normal => s_normal = s_normal == null ? Paint(WindowStyles.Beige) : s_normal;

        public static Texture2D Hovered => s_hovered = s_hovered == null ? Paint(WindowStyles.Orange) : s_hovered;

        private static Texture2D Paint(Color color)
        {
            Color dark = new Color(0.07f, 0.055f, 0.05f);
            Texture2D picture = WindowArt.MakePicture(Size, Size);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    // Measured from the middle, up and to the right.
                    Vector2 place = new Vector2(x + 0.5f, y + 0.5f) - Vector2.one * Size * 0.5f;
                    Color pixel = Color.Lerp(dark, color, InkAt(place));
                    pixel.a = Mathf.Clamp01(Size * 0.5f - place.magnitude);
                    picture.SetPixel(x, y, pixel);
                }
            }

            picture.Apply();
            return picture;
        }

        /// <returns>From 0 for the dark ground to 1 for the ring and the letter, with soft edges.</returns>
        private static float InkAt(Vector2 place)
        {
            const float ring = 27f;
            const float dotHeight = 13f;
            const float dotRadius = 5f;
            const float stemWidth = 4.5f;
            const float stemTop = 4f;
            const float stemBottom = -17f;
            float inRing = place.magnitude - ring;
            float inDot = dotRadius - Vector2.Distance(place, new Vector2(0f, dotHeight));
            float inStem = Mathf.Min(stemWidth - Mathf.Abs(place.x), stemTop - place.y, place.y - stemBottom);
            return Mathf.Clamp01(Mathf.Max(inRing, inDot, inStem) + 0.5f);
        }
    }
}
