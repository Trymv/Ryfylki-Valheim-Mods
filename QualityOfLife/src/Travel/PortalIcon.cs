using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>The picture for portals on the map: a wooden ring with thorns around a red whirl, like an active portal.</summary>
    internal static class PortalIcon
    {
        private const int Size = 96;
        private const float FrameOutside = 0.72f;
        private const float FrameInside = 0.55f;
        private const float ThornWidth = 0.2f;
        private const float SoftEdge = 0.03f;
        private const float FullTurn = 2f * Mathf.PI;

        /// <summary>Each with its direction in degrees and its length.</summary>
        private static readonly Vector2[] s_thorns =
        {
            new Vector2(62f, 0.26f), new Vector2(118f, 0.26f), new Vector2(18f, 0.17f), new Vector2(162f, 0.17f), new Vector2(-35f, 0.2f), new Vector2(-145f, 0.2f)
        };

        private static readonly Color s_darkRed = new Color(0.75f, 0.06f, 0.02f);
        private static readonly Color s_orange = new Color(1f, 0.45f, 0.08f);
        private static readonly Color s_middle = new Color(1f, 0.85f, 0.45f);
        private static readonly Color s_darkWood = new Color(0.2f, 0.11f, 0.06f);
        private static readonly Color s_lightWood = new Color(0.5f, 0.31f, 0.17f);
        private static readonly Color s_glow = new Color(1f, 0.25f, 0.05f);

        private static Sprite s_picture;

        public static Sprite Picture => s_picture != null ? s_picture : s_picture = Make();

        private static Sprite Make()
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "RyfylkiPortalIcon", wrapMode = TextureWrapMode.Clamp };
            Color[] pixels = new Color[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = ColorAt(new Vector2((i % Size) + 0.5f, (i / Size) + 0.5f) * (2f / Size) - Vector2.one);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f));
        }

        private static Color ColorAt(Vector2 place)
        {
            float distance = place.magnitude;
            float angle = Mathf.Atan2(place.y, place.x);
            float outside = FrameOutside + ThornAt(angle);
            float frame = Smooth(outside + SoftEdge, outside - SoftEdge, distance) * Smooth(FrameInside - SoftEdge, FrameInside + SoftEdge, distance);
            float whirl = Smooth(FrameInside + 0.02f, FrameInside - SoftEdge, distance);
            float glow = 0.55f * Smooth(1f, 0.62f, distance);

            float solid = Mathf.Max(frame, whirl);
            Color color = Color.Lerp(WhirlAt(angle, distance), WoodAt(angle), frame / (frame + whirl + 0.0001f));
            float alpha = solid + (glow * (1f - solid));
            color = Color.Lerp(s_glow, color, solid / (alpha + 0.0001f));
            color.a = alpha;
            return color;
        }

        private static float ThornAt(float angle)
        {
            float length = 0f;
            foreach (Vector2 thorn in s_thorns)
            {
                float difference = Mathf.Abs(Mathf.Repeat(angle - (thorn.x * Mathf.Deg2Rad) + Mathf.PI, FullTurn) - Mathf.PI);
                length = Mathf.Max(length, thorn.y * Mathf.Max(0f, 1f - (difference / ThornWidth)));
            }

            return length;
        }

        private static Color WhirlAt(float angle, float distance)
        {
            float arm = 0.5f + (0.5f * Mathf.Sin((3f * angle) + (14.4f * distance)));
            return Color.Lerp(s_middle, Color.Lerp(s_darkRed, s_orange, arm * 0.75f), Smooth(0f, 0.34f, distance));
        }

        private static Color WoodAt(float angle) => Color.Lerp(s_darkWood, s_lightWood, 0.5f + (0.5f * Mathf.Sin((2f * angle) + 0.8f)));

        /// <summary>From 0 at the first distance to 1 at the second one.</summary>
        private static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    }
}
