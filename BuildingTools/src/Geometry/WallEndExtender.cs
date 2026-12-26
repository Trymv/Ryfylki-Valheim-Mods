using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// The end of a wall often rests against the side of a thick wall, half a metre from its centre line.
    /// This makes such walls longer, so that their centre lines meet.
    /// </summary>
    public static class WallEndExtender
    {
        public static List<WallSegment> Extend(IReadOnlyList<WallSegment> walls, float joinDistance)
        {
            return walls
                .Select(wall => new WallSegment(
                    ExtendEnd(wall.End, wall.Start, walls, joinDistance),
                    ExtendEnd(wall.Start, wall.End, walls, joinDistance),
                    wall.HalfThickness))
                .ToList();
        }

        private static Vector2 ExtendEnd(
            Vector2 otherEnd,
            Vector2 end,
            IReadOnlyList<WallSegment> walls,
            float joinDistance)
        {
            Vector2 direction = (end - otherEnd).normalized;
            float shortestDistance = walls
                .Select(wall => DistanceToWall(end, direction, wall, joinDistance))
                .DefaultIfEmpty(float.PositiveInfinity)
                .Min();
            return float.IsPositiveInfinity(shortestDistance) ? end : end + (direction * shortestDistance);
        }

        private static float DistanceToWall(Vector2 end, Vector2 direction, WallSegment wall, float joinDistance)
        {
            Vector2 wallVector = wall.End - wall.Start;
            float wallLength = wallVector.magnitude;
            Vector2 wallDirection = wallVector / wallLength;
            float divisor = PolygonMath.Cross(direction, wallDirection);

            // Walls that continue in nearly the same direction join at their ends instead.
            if (wall.HalfThickness <= 0f || Mathf.Abs(divisor) < 0.5f)
            {
                return float.PositiveInfinity;
            }

            float distance = PolygonMath.Cross(wall.Start - end, wallDirection) / divisor;
            float positionOnWall = PolygonMath.Cross(wall.Start - end, direction) / divisor;
            bool isOnWall = positionOnWall >= -joinDistance && positionOnWall <= wallLength + joinDistance;
            bool isCloseEnough = distance > 0f && distance <= wall.HalfThickness + joinDistance;
            return isOnWall && isCloseEnough ? distance : float.PositiveInfinity;
        }
    }
}
