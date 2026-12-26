using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal static class FloorShapeReader
    {
        private const float SameHeightTolerance = 0.1f;
        private const float SmallestSide = 0.4f;
        private const float LargestCornerDistance = 0.1f;
        private const float LargestThickness = 1.2f;

        /// <summary>Returns null when the piece is not a level rectangle.</summary>
        public static FloorShape Read(PieceShapeSource source)
        {
            return source.SnapPoints.Count < 4 ? ReadFromBounds(source.SolidBounds) : ReadFromSnapPoints(source);
        }

        private static FloorShape ReadFromSnapPoints(PieceShapeSource source)
        {
            float lowest = source.SnapPoints.Min(point => point.y);
            float highest = source.SnapPoints.Max(point => point.y);
            Rect area = Rect.MinMaxRect(
                source.SnapPoints.Min(point => point.x),
                source.SnapPoints.Min(point => point.z),
                source.SnapPoints.Max(point => point.x),
                source.SnapPoints.Max(point => point.z));
            bool isThin = highest - lowest < SameHeightTolerance;
            float[] snapHeights = isThin ? new[] { lowest } : new[] { lowest, highest };
            bool isFloor = area.width > SmallestSide
                && area.height > SmallestSide
                && highest - lowest < LargestThickness
                && snapHeights.All(height => HasAllCorners(area, height, source.SnapPoints));
            return isFloor
                ? new FloorShape
                {
                    Area = area,
                    SnapHeights = snapHeights,
                    Bottom = source.SolidBounds?.min.y ?? lowest,
                    Top = source.SolidBounds?.max.y ?? highest
                }
                : null;
        }

        private static bool HasAllCorners(Rect area, float height, List<Vector3> snapPoints)
        {
            Vector3[] corners = new[]
            {
                new Vector3(area.xMin, height, area.yMin),
                new Vector3(area.xMin, height, area.yMax),
                new Vector3(area.xMax, height, area.yMin),
                new Vector3(area.xMax, height, area.yMax)
            };
            return corners.All(corner => snapPoints.Exists(point => Vector3.Distance(corner, point) < LargestCornerDistance));
        }

        private static FloorShape ReadFromBounds(Bounds? solidBounds)
        {
            if (!solidBounds.HasValue)
            {
                return null;
            }

            Bounds bounds = solidBounds.Value;
            Vector2 size = new Vector2(RoundToHalf(bounds.size.x), RoundToHalf(bounds.size.z));
            bool isFloor = size.x > SmallestSide && size.y > SmallestSide && bounds.size.y < SmallestSide;
            return isFloor
                ? new FloorShape
                {
                    Area = new Rect(PieceShapeSource.SeenFromAbove(bounds.center) - (size * 0.5f), size),
                    SnapHeights = new[] { 0f },
                    Bottom = bounds.min.y,
                    Top = bounds.max.y
                }
                : null;
        }

        private static float RoundToHalf(float value) => Mathf.Round(value * 2f) * 0.5f;
    }
}
