using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    public sealed class WalledRoom
    {
        public WalledRoom(IReadOnlyList<Vector2> boundary, IReadOnlyList<IReadOnlyList<Vector2>> innerRooms)
        {
            Boundary = boundary;
            InnerRooms = innerRooms;
        }

        public IReadOnlyList<Vector2> Boundary { get; }

        /// <summary>Closed rooms standing inside this one without touching its walls.</summary>
        public IReadOnlyList<IReadOnlyList<Vector2>> InnerRooms { get; }
    }

    public static class RoomFinder
    {
        private const float SmallestRoomArea = 0.1f;

        /// <summary>
        /// Finds the smallest closed room around the first of the positions that is inside one. With a wall
        /// position, only rooms with that wall count, and the smallest of them is used when no position is inside.
        /// </summary>
        public static WalledRoom FindRoomAround(
            IReadOnlyList<WallSegment> walls,
            IEnumerable<Vector2> positions,
            float joinDistance,
            Vector2? positionOnWall = null)
        {
            WallGraph graph = new WallGraph(walls, joinDistance);
            List<List<Vector2>> loops = graph.FindLoops()
                .Select(loop => loop.Select(corner => graph.Corners[corner]).ToList())
                .ToList();
            List<List<Vector2>> rooms = loops
                .Where(loop => PolygonMath.SignedArea(loop) > SmallestRoomArea)
                .Where(loop => !positionOnWall.HasValue || IsOnBoundary(loop, positionOnWall.Value, joinDistance))
                .OrderBy(PolygonMath.SignedArea)
                .ToList();
            List<Vector2> boundary = positions
                .Select(position => rooms.Find(room => PolygonMath.Contains(room, position)))
                .FirstOrDefault(room => room != null);
            if (boundary == null && positionOnWall.HasValue)
            {
                boundary = rooms.FirstOrDefault();
            }

            return boundary == null ? null : new WalledRoom(boundary, FindInnerRooms(boundary, loops));
        }

        private static bool IsOnBoundary(List<Vector2> loop, Vector2 position, float tolerance)
        {
            return Enumerable.Range(0, loop.Count).Any(corner =>
                PolygonMath.DistanceToSegment(loop[corner], loop[(corner + 1) % loop.Count], position) <= tolerance);
        }

        private static List<List<Vector2>> FindInnerRooms(List<Vector2> boundary, List<List<Vector2>> loops)
        {
            return loops
                .Where(loop => PolygonMath.SignedArea(loop) < -SmallestRoomArea)
                .Where(outline => !outline.Any(boundary.Contains) && PolygonMath.Contains(boundary, outline[0]))
                .Select(outline => Enumerable.Reverse(outline).ToList())
                .ToList();
        }
    }
}
