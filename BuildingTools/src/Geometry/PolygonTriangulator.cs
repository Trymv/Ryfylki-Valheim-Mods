using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Splits a counter-clockwise polygon of any shape into triangles by cutting off its ears.</summary>
    public static class PolygonTriangulator
    {
        private const float FlatCornerArea = 1e-5f;

        private sealed class Corner
        {
            public Vector2 Position;
            public EdgeKind EdgeToNext;
        }

        public static List<ConvexPolygon> Triangulate(IReadOnlyList<Vector2> boundary, EdgeKind boundaryKind)
        {
            List<ConvexPolygon> triangles = new List<ConvexPolygon>();
            List<Corner> corners = boundary
                .Select(position => new Corner { Position = position, EdgeToNext = boundaryKind })
                .ToList();
            bool hasFoundEar = true;
            while (corners.Count >= 3 && hasFoundEar)
            {
                int earIndex = FindBestEar(corners);
                hasFoundEar = earIndex >= 0;
                if (hasFoundEar)
                {
                    CutOffEar(corners, earIndex, triangles);
                }
            }

            return triangles;
        }

        private static int FindBestEar(List<Corner> corners)
        {
            int bestIndex = -1;
            float bestThickness = float.NegativeInfinity;
            for (int i = 0; i < corners.Count; i++)
            {
                Vector2[] ear = EarPoints(corners, i);
                float area = PolygonMath.SignedArea(ear);
                float thickness = area < FlatCornerArea ? 0f : area / LongestSide(ear);
                bool isWorthChecking = area >= -FlatCornerArea && thickness > bestThickness;
                if (isWorthChecking && !IsAnyCornerInside(corners, ear))
                {
                    bestIndex = i;
                    bestThickness = thickness;
                }
            }

            return bestIndex;
        }

        private static void CutOffEar(List<Corner> corners, int earIndex, List<ConvexPolygon> triangles)
        {
            Corner previous = corners[(earIndex + corners.Count - 1) % corners.Count];
            Vector2[] ear = EarPoints(corners, earIndex);
            bool isFlat = PolygonMath.SignedArea(ear) < FlatCornerArea;
            if (!isFlat)
            {
                EdgeKind closingEdge = corners.Count == 3
                    ? corners[(earIndex + 1) % corners.Count].EdgeToNext
                    : EdgeKind.Internal;
                EdgeKind[] edgeKinds = new[] { previous.EdgeToNext, corners[earIndex].EdgeToNext, closingEdge };
                triangles.Add(new ConvexPolygon(ear, edgeKinds));
                previous.EdgeToNext = EdgeKind.Internal;
            }

            corners.RemoveAt(earIndex);
        }

        private static Vector2[] EarPoints(List<Corner> corners, int index)
        {
            return new[]
            {
                corners[(index + corners.Count - 1) % corners.Count].Position,
                corners[index].Position,
                corners[(index + 1) % corners.Count].Position
            };
        }

        private static float LongestSide(Vector2[] triangle)
        {
            return Mathf.Max(
                Vector2.Distance(triangle[0], triangle[1]),
                Mathf.Max(Vector2.Distance(triangle[1], triangle[2]), Vector2.Distance(triangle[2], triangle[0])));
        }

        private static bool IsAnyCornerInside(List<Corner> corners, Vector2[] triangle)
        {
            return corners.Exists(corner =>
                !triangle.Contains(corner.Position) && IsInsideTriangle(triangle, corner.Position));
        }

        private static bool IsInsideTriangle(Vector2[] triangle, Vector2 candidate)
        {
            return PolygonMath.Cross(triangle[1] - triangle[0], candidate - triangle[0]) >= 0f
                && PolygonMath.Cross(triangle[2] - triangle[1], candidate - triangle[1]) >= 0f
                && PolygonMath.Cross(triangle[0] - triangle[2], candidate - triangle[2]) >= 0f;
        }
    }
}
