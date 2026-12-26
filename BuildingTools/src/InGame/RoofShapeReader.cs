using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal static class RoofShapeReader
    {
        private const float SameHeightTolerance = 0.1f;
        private const float SmallestRise = 0.3f;
        private const float SmallestSide = 0.4f;
        private const float LargestSkew = 0.1f;

        /// <summary>Returns null for ridges, corners and everything else that is not a simple sloping rectangle.</summary>
        public static RoofShape Read(PieceShapeSource source)
        {
            if (source.SnapPoints.Count < 4)
            {
                return null;
            }

            float lowest = source.SnapPoints.Min(point => point.y);
            float highest = source.SnapPoints.Max(point => point.y);
            (Vector3 Start, Vector3 End) lower = EdgeAtHeight(source.SnapPoints, lowest);
            (Vector3 Start, Vector3 End) upper = EdgeAtHeight(source.SnapPoints, highest);
            Vector2 lowerCentre = PieceShapeSource.SeenFromAbove((lower.Start + lower.End) * 0.5f);
            Vector2 upperCentre = PieceShapeSource.SeenFromAbove((upper.Start + upper.End) * 0.5f);
            Vector2 lowerEdge = PieceShapeSource.SeenFromAbove(lower.End - lower.Start);
            float upperWidth = PieceShapeSource.SeenFromAbove(upper.End - upper.Start).magnitude;
            Vector2 climb = upperCentre - lowerCentre;
            bool isLargeEnough = highest - lowest > SmallestRise
                && lowerEdge.magnitude > SmallestSide
                && climb.magnitude > SmallestSide;
            if (!isLargeEnough || !IsRectangle(lowerEdge, upperWidth, climb))
            {
                return null;
            }

            return new RoofShape
            {
                Area = AreaBetween(lowerCentre, upperCentre, lowerEdge),
                LowerEdge = (lower.Start + lower.End) * 0.5f,
                Uphill = climb.normalized,
                Steepness = (highest - lowest) / climb.magnitude,
                Width = lowerEdge.magnitude
            };
        }

        private static bool IsRectangle(Vector2 lowerEdge, float upperWidth, Vector2 climb)
        {
            bool isStraight = Mathf.Abs(Vector2.Dot(lowerEdge.normalized, climb.normalized)) < LargestSkew;
            bool isAlongAxis = Mathf.Min(Mathf.Abs(climb.x), Mathf.Abs(climb.y)) < LargestSkew;
            return isStraight && isAlongAxis && Mathf.Abs(lowerEdge.magnitude - upperWidth) < LargestSkew;
        }

        private static (Vector3 Start, Vector3 End) EdgeAtHeight(List<Vector3> snapPoints, float height)
        {
            List<Vector3> edge = snapPoints.FindAll(point => Mathf.Abs(point.y - height) < SameHeightTolerance);
            return edge
                .SelectMany(start => edge.Select(end => (start, end)))
                .OrderByDescending(pair => Vector3.Distance(pair.start, pair.end))
                .First();
        }

        private static Rect AreaBetween(Vector2 lowerCentre, Vector2 upperCentre, Vector2 lowerEdge)
        {
            Vector2 half = lowerEdge * 0.5f;
            Vector2[] corners = new[] { lowerCentre - half, lowerCentre + half, upperCentre - half, upperCentre + half };
            return Rect.MinMaxRect(
                corners.Min(corner => corner.x),
                corners.Min(corner => corner.y),
                corners.Max(corner => corner.x),
                corners.Max(corner => corner.y));
        }
    }
}
