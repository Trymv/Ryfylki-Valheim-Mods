using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal static class WallShapeReader
    {
        private const float ShortestWall = 0.4f;
        private const float LargestDistanceFromLine = 0.15f;
        private const float SmallestSurface = 0.1f;
        private const float LargestCornerDistance = 0.1f;

        public static WallShape Read(PieceShapeSource source)
        {
            WallShape shape = source.SnapPoints.Count >= 3 ? ReadFromSnapPoints(source.SnapPoints) : null;
            bool canUseBounds = (source.IsTaggedWall || source.IsTaggedDoor) && source.SolidBounds.HasValue;
            if (shape == null && canUseBounds)
            {
                shape = ReadFromBounds(source.SolidBounds.Value);
            }

            if (shape != null)
            {
                shape.IsDoor = source.IsTaggedDoor;
                shape.Thickness = ThicknessAcross(shape, source.SolidBounds);
            }

            return shape;
        }

        private static WallShape ReadFromSnapPoints(List<Vector3> snapPoints)
        {
            (Vector3 start, Vector3 end) = snapPoints
                .SelectMany(first => snapPoints.Select(second => (first, second)))
                .OrderByDescending(pair => FlatDistance(pair.first, pair.second))
                .First();
            Vector2 flatStart = PieceShapeSource.SeenFromAbove(start);
            Vector2 flatEnd = PieceShapeSource.SeenFromAbove(end);
            bool isOnOneLine = snapPoints.TrueForAll(point =>
                PolygonMath.DistanceToSegment(flatStart, flatEnd, PieceShapeSource.SeenFromAbove(point)) < LargestDistanceFromLine);
            bool isUpright = snapPoints.Exists(point =>
                Vector3.Cross(end - start, point - start).magnitude > SmallestSurface);
            if (FlatDistance(start, end) < ShortestWall || !isOnOneLine || !isUpright)
            {
                return null;
            }

            WallShape shape = CreateWall(start, end, snapPoints.Min(point => point.y), snapPoints.Max(point => point.y));
            shape.IsRectangular = HasAllCorners(shape, snapPoints);
            return shape;
        }

        private static bool HasAllCorners(WallShape shape, List<Vector3> snapPoints)
        {
            Vector3[] corners = new[]
            {
                shape.Start + (Vector3.up * shape.Bottom),
                shape.Start + (Vector3.up * shape.Top),
                shape.End + (Vector3.up * shape.Bottom),
                shape.End + (Vector3.up * shape.Top)
            };
            return corners.All(corner => snapPoints.Exists(point => Vector3.Distance(corner, point) < LargestCornerDistance));
        }

        private static float FlatDistance(Vector3 first, Vector3 second)
        {
            return Vector2.Distance(PieceShapeSource.SeenFromAbove(first), PieceShapeSource.SeenFromAbove(second));
        }

        private static WallShape ReadFromBounds(Bounds bounds)
        {
            bool isAlongX = bounds.size.x >= bounds.size.z;
            Vector3 halfLength = isAlongX ? Vector3.right * bounds.extents.x : Vector3.forward * bounds.extents.z;
            if (halfLength.magnitude * 2f < ShortestWall)
            {
                return null;
            }

            WallShape shape = CreateWall(
                bounds.center - halfLength, bounds.center + halfLength, bounds.min.y, bounds.max.y);
            shape.IsRectangular = true;
            return shape;
        }

        private static WallShape CreateWall(Vector3 start, Vector3 end, float bottom, float top)
        {
            start.y = 0f;
            end.y = 0f;
            return new WallShape { Start = start, End = end, Bottom = bottom, Top = top };
        }

        private static float ThicknessAcross(WallShape shape, Bounds? solidBounds)
        {
            Vector3 direction = shape.End - shape.Start;
            bool isAlongX = Mathf.Abs(direction.x) >= Mathf.Abs(direction.z);
            Vector3 size = solidBounds?.size ?? Vector3.zero;
            return isAlongX ? size.z : size.x;
        }
    }
}
