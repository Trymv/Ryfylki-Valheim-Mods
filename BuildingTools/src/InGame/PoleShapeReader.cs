using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal static class PoleShapeReader
    {
        private const float LargestWidth = 1.2f;
        private const float ShortestPole = 0.8f;
        private const float SmallestLengthPerWidth = 1.5f;
        private const float LargestSideRatio = 1.6f;
        private const float LargestDistanceFromAxis = 0.75f;

        /// <summary>Returns null when the piece is not much taller than it is wide.</summary>
        public static PoleShape Read(PieceShapeSource source)
        {
            if (source.SnapPoints.Count < 2 || !source.SolidBounds.HasValue)
            {
                return null;
            }

            Bounds bounds = source.SolidBounds.Value;
            float bottom = source.SnapPoints.Min(point => point.y);
            float top = source.SnapPoints.Max(point => point.y);
            float width = Mathf.Max(bounds.size.x, bounds.size.z);
            float depth = Mathf.Min(bounds.size.x, bounds.size.z);
            Vector2 axis = PieceShapeSource.SeenFromAbove(bounds.center);
            bool isPole = width <= LargestWidth
                && width <= depth * LargestSideRatio
                && top - bottom >= Mathf.Max(ShortestPole, width * SmallestLengthPerWidth)
                && source.SnapPoints.TrueForAll(point =>
                    Vector2.Distance(axis, PieceShapeSource.SeenFromAbove(point)) < LargestDistanceFromAxis);
            return isPole ? new PoleShape { Bottom = bottom, Top = top, Axis = axis, Width = width } : null;
        }
    }
}
