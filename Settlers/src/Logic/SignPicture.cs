using System;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Paints the paper on a strike sign: a picture with a red Ø over it. All places are shares of the picture: 0 to 1 from the left and from the bottom.</summary>
    public static class SignPicture
    {
        /// <summary>The free space around the picture of what is missing.</summary>
        private const float IconMargin = 0.17f;
        private const float RingRadius = 0.39f;
        private const float LineWidth = 0.075f;
        private const float RimWidth = 0.022f;
        private const float PaperEdge = 0.035f;

        /// <summary>Points checked for each pixel along both sides, for smooth edges.</summary>
        private const int Smoothness = 3;

        private static readonly Color s_paper = new Color(0.86f, 0.78f, 0.61f);
        private static readonly Color s_edge = new Color(0.45f, 0.34f, 0.21f);
        private static readonly Color s_red = new Color(0.72f, 0.07f, 0.05f);

        /// <param name="iconAt">The colour of the picture of what is missing, from 0 to 1 in both directions.</param>
        public static Color PixelAt(int x, int y, int size, Func<float, float, Color> iconAt)
        {
            Color sum = Color.clear;
            for (int part = 0; part < Smoothness * Smoothness; part++)
            {
                float across = (x + (part % Smoothness + 0.5f) / Smoothness) / size;
                float up = (y + (part / Smoothness + 0.5f) / Smoothness) / size;
                sum += PointAt(new Vector2(across, up), iconAt);
            }

            const float all = Smoothness * Smoothness;
            return new Color(sum.r / all, sum.g / all, sum.b / all, 1f);
        }

        /// <summary>Whether the ring or the line through it covers a point.</summary>
        /// <param name="extra">Makes both wider on each side.</param>
        public static bool IsOnProhibition(Vector2 point, float extra = 0f)
        {
            Vector2 offset = point - Vector2.one * 0.5f;
            float distance = offset.magnitude;
            float half = LineWidth * 0.5f + extra;

            // From the bottom left to the top right, as in the letter.
            float toLine = Mathf.Abs(offset.x - offset.y) * Mathf.Sqrt(0.5f);
            return Mathf.Abs(distance - RingRadius) <= half || (distance < RingRadius && toLine <= half);
        }

        private static Color PointAt(Vector2 point, Func<float, float, Color> iconAt)
        {
            if (IsOnProhibition(point))
            {
                return s_red;
            }

            // A light rim keeps the red apart from a dark or red picture.
            Color paper = PaperAt(point);
            if (IsOnProhibition(point, RimWidth))
            {
                return paper;
            }

            const float iconSize = 1f - IconMargin * 2f;
            float across = (point.x - IconMargin) / iconSize;
            float up = (point.y - IconMargin) / iconSize;
            bool isOnIcon = across >= 0f && across <= 1f && up >= 0f && up <= 1f;
            Color icon = isOnIcon ? iconAt(across, up) : Color.clear;
            return Color.Lerp(paper, new Color(icon.r, icon.g, icon.b, 1f), icon.a);
        }

        private static Color PaperAt(Vector2 point)
        {
            float toEdge = Mathf.Min(Mathf.Min(point.x, 1f - point.x), Mathf.Min(point.y, 1f - point.y));
            return toEdge < PaperEdge ? s_edge : s_paper;
        }
    }
}
