using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>
    /// Paints an old, brown leather book that lies a little turned, seen from above. All places are shares of the picture: 0 to 1
    /// from the left and from the bottom.
    /// </summary>
    public static class BookPicture
    {
        private const float TurnDegrees = -11f;
        private const float EdgeOfCover = 0.07f;
        private const float EdgeOfBackCover = 0.9f;
        private const float SpineWidth = 0.085f;
        private const float CornerSize = 0.13f;

        /// <summary>Points checked for each pixel along both sides, for smooth edges.</summary>
        private const int Smoothness = 4;

        private static readonly Vector2 s_lowest = new Vector2(0.15f, 0.17f);
        private static readonly Vector2 s_highest = new Vector2(0.77f, 0.94f);

        /// <summary>From the front cover down to the back cover.</summary>
        private static readonly Vector2 s_thickness = new Vector2(0.075f, -0.095f);
        private static readonly float[] s_bands = { 0.12f, 0.37f, 0.63f, 0.88f };

        private static readonly Color s_leather = new Color(0.40f, 0.24f, 0.13f);
        private static readonly Color s_wornLeather = new Color(0.56f, 0.38f, 0.22f);
        private static readonly Color s_darkLeather = new Color(0.17f, 0.095f, 0.05f);
        private static readonly Color s_pages = new Color(0.80f, 0.71f, 0.53f);
        private static readonly Color s_pageGap = new Color(0.50f, 0.40f, 0.26f);
        private static readonly Color s_metal = new Color(0.52f, 0.43f, 0.27f);

        public static Color PixelAt(int x, int y, int size)
        {
            Color sum = Color.clear;
            for (int part = 0; part < Smoothness * Smoothness; part++)
            {
                float across = (x + (part % Smoothness + 0.5f) / Smoothness) / size;
                float up = (y + (part / Smoothness + 0.5f) / Smoothness) / size;
                Color point = PointAt(Turned(new Vector2(across, up)));
                sum += new Color(point.r * point.a, point.g * point.a, point.b * point.a, point.a);
            }

            const float all = Smoothness * Smoothness;
            return sum.a <= 0f ? Color.clear : new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / all);
        }

        private static Vector2 Turned(Vector2 point)
        {
            float angle = TurnDegrees * Mathf.Deg2Rad;
            Vector2 offset = point - Vector2.one * 0.5f;
            return new Vector2(offset.x * Mathf.Cos(angle) - offset.y * Mathf.Sin(angle), offset.x * Mathf.Sin(angle) + offset.y * Mathf.Cos(angle)) + Vector2.one * 0.5f;
        }

        private static bool IsOnCover(Vector2 point) => point.x >= s_lowest.x && point.x <= s_highest.x && point.y >= s_lowest.y && point.y <= s_highest.y;

        private static Color PointAt(Vector2 point)
        {
            return IsOnCover(point) ? CoverAt(point) : SideAt(point);
        }

        /// <summary>The covers and pages that stick out below the front cover, to the right and at the bottom.</summary>
        private static Color SideAt(Vector2 point)
        {
            // How deep below the front cover this point lies, from the side of the book that hides it last.
            float fromRight = (point.x - s_highest.x) / s_thickness.x;
            float fromBottom = (point.y - s_lowest.y) / s_thickness.y;
            float depth = Mathf.Max(fromRight, fromBottom);
            if (depth < 0f || depth > 1f || !IsOnCover(point - s_thickness * Mathf.Min(1f, depth + 0.001f)))
            {
                return Color.clear;
            }

            if (depth < EdgeOfCover || depth > EdgeOfBackCover)
            {
                return s_darkLeather;
            }

            bool isRight = fromRight > fromBottom;
            float along = isRight ? point.y : point.x;
            float layer = Mathf.Abs(Mathf.Sin(depth * 26f + Noise(new Vector2(along * 9f, depth * 3f)) * 1.6f));
            Color paper = Color.Lerp(s_pageGap, s_pages, 0.35f + 0.65f * layer);
            float shade = (isRight ? 0.95f : 0.72f) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((depth - EdgeOfCover) * 6f));
            return Shaded(paper, shade * (0.85f + 0.2f * Noise(new Vector2(along * 30f, depth * 5f))));
        }

        private static Color CoverAt(Vector2 point)
        {
            Vector2 size = s_highest - s_lowest;
            Vector2 place = point - s_lowest;
            float toEdge = Mathf.Min(Mathf.Min(place.x, size.x - place.x), Mathf.Min(place.y, size.y - place.y));
            float stains = Noise(point * 5f) * 0.6f + Noise(point * 13f + Vector2.one * 7f) * 0.4f;
            float grain = Noise(point * 48f);
            Color leather = Color.Lerp(s_darkLeather, s_leather, 0.45f + 0.75f * stains);
            float wear = Mathf.Clamp01(1f - toEdge / 0.035f) * Noise(point * 22f + Vector2.one * 3f);
            leather = Shaded(Color.Lerp(leather, s_wornLeather, wear), 0.86f + 0.22f * grain);
            if (place.x < SpineWidth)
            {
                return SpineAt(place, size, leather);
            }

            Vector2 toCorner = new Vector2(size.x - place.x, Mathf.Min(place.y, size.y - place.y));
            if (toCorner.x + toCorner.y < CornerSize)
            {
                bool isRim = toCorner.x + toCorner.y > CornerSize - 0.018f;
                return Shaded(s_metal, (isRim ? 0.6f : 0.85f) + 0.4f * Noise(point * 26f));
            }

            return Shaded(leather, PressAt(place, size));
        }

        /// <summary>The rounded back of the book, with the thick bands that hold the pages.</summary>
        private static Color SpineAt(Vector2 place, Vector2 size, Color leather)
        {
            float across = place.x / SpineWidth;
            float roundness = Mathf.Lerp(0.55f, 1.15f, Mathf.Sin(across * Mathf.PI));
            bool isFold = across > 0.88f;
            float toBand = s_bands.Min(band => Mathf.Abs(place.y / size.y - band));
            float raised = toBand < 0.022f ? 1.35f : toBand < 0.036f ? 0.6f : 1f;
            return Shaded(leather, isFold ? 0.45f : roundness * raised);
        }

        /// <summary>A frame and two rings that are pressed into the leather: dark on one side and light on the other.</summary>
        private static float PressAt(Vector2 place, Vector2 size)
        {
            const float line = 0.011f;
            Vector2 middle = new Vector2((SpineWidth + size.x) * 0.5f, size.y * 0.5f);
            Vector2 offset = place - middle;
            float toFrame = Mathf.Max(Mathf.Abs(offset.x) - (size.x - SpineWidth) * 0.5f, Mathf.Abs(offset.y) - size.y * 0.5f) + 0.075f;
            float toRing = offset.magnitude - 0.125f;
            float toInnerRing = offset.magnitude - 0.055f;
            float nearest = Mathf.Min(Mathf.Abs(toFrame), Mathf.Min(Mathf.Abs(toRing), Mathf.Abs(toInnerRing)));
            return nearest < line ? 0.5f : nearest < line * 1.8f ? 1.18f : 1f;
        }

        private static Color Shaded(Color color, float light) => new Color(Mathf.Clamp01(color.r * light), Mathf.Clamp01(color.g * light), Mathf.Clamp01(color.b * light), 1f);

        /// <summary>Soft random spots from 0 to 1. Written out, because the one of Unity only works inside the game.</summary>
        private static float Noise(Vector2 point)
        {
            float left = Mathf.Floor(point.x);
            float bottom = Mathf.Floor(point.y);
            float across = Mathf.SmoothStep(0f, 1f, point.x - left);
            float up = Mathf.SmoothStep(0f, 1f, point.y - bottom);
            float lower = Mathf.Lerp(Roll(left, bottom), Roll(left + 1f, bottom), across);
            float upper = Mathf.Lerp(Roll(left, bottom + 1f), Roll(left + 1f, bottom + 1f), across);
            return Mathf.Lerp(lower, upper, up);
        }

        private static float Roll(float x, float y) => Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.547f, 1f);
    }
}
