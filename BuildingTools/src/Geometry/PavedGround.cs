using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// How paved road is kept when the ground around it is painted. The game mixes dirt (red), cultivated (green) and
    /// paved (blue) in every square metre. Deep snow is all three at once.
    /// </summary>
    public static class PavedGround
    {
        private const float MostlyPaved = 0.5f;

        /// <summary>0 for no road at all, 1 for solid road.</summary>
        public static float ShareOf(Color paint) => Mathf.Clamp01(paint.b - SnowIn(paint));

        public static bool IsRoad(Color paint) => ShareOf(paint) > MostlyPaved;

        /// <summary>
        /// Dirt, cultivated ground and road are never more than 1 together, so the rest is snow. Snow that is only partly
        /// gone can be less than 1, but is then the same in all three.
        /// </summary>
        private static float SnowIn(Color paint)
        {
            const float SameShare = 0.01f;
            float least = Mathf.Min(paint.r, Mathf.Min(paint.g, paint.b));
            float most = Mathf.Max(paint.r, Mathf.Max(paint.g, paint.b));
            return most - least < SameShare ? least : Mathf.Max(0f, (paint.r + paint.g + paint.b - 1f) * 0.5f);
        }

        /// <summary>What to paint with, so that only the part that is not road changes. Painting many times gives the same road.</summary>
        public static Color PaintBeside(Color ground, Color paint)
        {
            float road = ShareOf(ground);
            return new Color(paint.r * (1f - road), paint.g * (1f - road), Mathf.Lerp(paint.b, 1f, road), paint.a);
        }

        /// <summary>True when the corner belongs to at least one square metre of road. A square has the name of its corner with the lowest numbers.</summary>
        public static bool IsCornerOfAny(ICollection<(int X, int Y)> squares, (int X, int Y) corner)
        {
            return squares.Contains(corner) || squares.Contains((corner.X - 1, corner.Y))
                || squares.Contains((corner.X, corner.Y - 1)) || squares.Contains((corner.X - 1, corner.Y - 1));
        }
    }
}
