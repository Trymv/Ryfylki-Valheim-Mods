using System;
using UnityEngine;

namespace RyfylkiUI.Common
{
    /// <summary>Small pictures that the game does not have, drawn by the mod: forged edges for bars and diamonds, and a bin.</summary>
    internal static class Drawings
    {
        private const int SmallDiamondSize = 96;
        private const int LargeDiamondSize = 320;
        private const int FrameSize = 32;
        private const int FrameBorder = 8;
        private const int BinSize = 64;
        private const float FrameCornerRadius = 4f;
        private static readonly Color s_outline = new Color(0.05f, 0.03f, 0.02f, 1f);
        private static readonly Color s_lightMetal = new Color(0.9f, 0.73f, 0.45f, 1f);
        private static readonly Color s_darkMetal = new Color(0.42f, 0.27f, 0.13f, 1f);

        private static Sprite s_diamond;
        private static Sprite s_diamondEdge;
        private static Sprite s_largeDiamond;
        private static Sprite s_largeDiamondEdge;
        private static Sprite s_plate;
        private static Sprite s_frame;
        private static Sprite s_bin;

        public static Sprite Diamond => Get(ref s_diamond, () => DrawDiamond(SmallDiamondSize, false));

        public static Sprite DiamondEdge => Get(ref s_diamondEdge, () => DrawDiamond(SmallDiamondSize, true));

        public static Sprite LargeDiamond => Get(ref s_largeDiamond, () => DrawDiamond(LargeDiamondSize, false));

        public static Sprite LargeDiamondEdge => Get(ref s_largeDiamondEdge, () => DrawDiamond(LargeDiamondSize, true));

        /// <summary>A filled rectangle with slightly round corners, for any size and colour.</summary>
        public static Sprite Plate => Get(ref s_plate, () => DrawFrame(false));

        /// <summary>The edge for <see cref="Plate"/>.</summary>
        public static Sprite Frame => Get(ref s_frame, () => DrawFrame(true));

        public static Sprite Bin => Get(ref s_bin, DrawBin);

        private static Sprite Get(ref Sprite sprite, Func<Sprite> draw)
        {
            if (sprite == null)
            {
                sprite = draw();
            }

            return sprite;
        }

        private static Sprite DrawDiamond(int size, bool isEdge)
        {
            float middle = (size - 1) * 0.5f;
            float DistanceInside(float x, float y) => (middle - 1f - Mathf.Abs(x - middle) - Mathf.Abs(y - middle)) / Mathf.Sqrt(2f);
            return Draw(size, 0, (x, y) => isEdge ? ColorOfEdge(DistanceInside(x, y), y / size) : new Color(1f, 1f, 1f, Mathf.Clamp01(DistanceInside(x, y))));
        }

        private static Sprite DrawFrame(bool isEdge)
        {
            float middle = (FrameSize - 1) * 0.5f;
            float DistanceInside(float x, float y)
            {
                Vector2 pastCorner = new Vector2(Mathf.Abs(x - middle), Mathf.Abs(y - middle)) - (Vector2.one * (middle - FrameCornerRadius));
                float outside = new Vector2(Mathf.Max(0f, pastCorner.x), Mathf.Max(0f, pastCorner.y)).magnitude + Mathf.Min(0f, Mathf.Max(pastCorner.x, pastCorner.y));
                return FrameCornerRadius - outside;
            }

            return Draw(FrameSize, FrameBorder, (x, y) => isEdge ? ColorOfEdge(DistanceInside(x, y), y / FrameSize) : new Color(1f, 1f, 1f, Mathf.Clamp01(DistanceInside(x, y))));
        }

        /// <summary>From outside to inside: a dark line, metal that is lighter at the top, and a thin dark line again.</summary>
        private static Color ColorOfEdge(float distanceInside, float height)
        {
            const float OutlineWidth = 1.2f;
            const float MetalWidth = 3f;
            const float InnerLineWidth = 1.2f;
            float metalPart = (distanceInside - OutlineWidth) / MetalWidth;
            Color metal = Color.Lerp(s_darkMetal, s_lightMetal, Mathf.Clamp01((height * 0.75f) + 0.35f - (Mathf.Abs(metalPart - 0.4f) * 0.7f)));
            Color color = metalPart < 0f || metalPart > 1f ? s_outline : metal;
            float end = OutlineWidth + MetalWidth + InnerLineWidth;
            color.a = Mathf.Clamp01(distanceInside) * Mathf.Clamp01(end - distanceInside + 0.5f);
            return color;
        }

        private static Sprite DrawBin()
        {
            return Draw(BinSize, 0, (x, y) => IsBin(x / BinSize, y / BinSize) ? Color.white : Color.clear);
        }

        /// <summary>A handle, a lid and a bin that is narrower at the bottom, with three lines. Both numbers go from 0 to 1, from the lower left.</summary>
        private static bool IsBin(float x, float y)
        {
            float side = Mathf.Abs(x - 0.5f);
            bool isHandle = side < 0.13f && y > 0.84f && y < 0.94f && !(side < 0.07f && y < 0.88f);
            bool isLid = side < 0.36f && y > 0.74f && y < 0.84f;
            bool isBody = y > 0.08f && y < 0.69f && side < 0.22f + (y * 0.1f);
            bool isLine = y > 0.17f && y < 0.6f && (side < 0.025f || Mathf.Abs(side - 0.13f) < 0.025f);
            return isHandle || isLid || (isBody && !isLine);
        }

        private static Sprite Draw(int size, int border, Func<float, float, Color> colorAt)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "RyfylkiDrawing", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            Color[] colors = new Color[size * size];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = colorAt(i % size, i / size);
            }

            texture.SetPixels(colors);
            texture.Apply(true, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }
    }
}
