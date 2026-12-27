using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Lays a grid of tiles over a room and cuts them where the walls and existing floors are.</summary>
    public sealed class FloorPlanner
    {
        private const float SmallestPartArea = 0.0005f;
        private const float SmallestPartThickness = 0.004f;
        private const float WholeTileShare = 0.998f;

        // Smaller leftovers join a neighbour, so the player does not pay a full tile for a splinter.
        private const float SplinterShare = 0.25f;
        private const float ShortestSharedSide = 0.05f;

        private readonly Rect _tileRect;
        private readonly int _maximumTileCount;
        private readonly Vector2 _slope;

        /// <param name="slope">How much the surface rises per metre in both directions. Zero for floors.</param>
        public FloorPlanner(Rect tileRect, int maximumTileCount, Vector2 slope = default)
        {
            _slope = slope;
            _tileRect = tileRect;
            _maximumTileCount = maximumTileCount;
        }

        private float TileArea => _tileRect.width * _tileRect.height;

        public FloorPlan Plan(WalledRoom room, IReadOnlyList<ConvexPolygon> existingFloors)
        {
            if (room == null)
            {
                return FloorPlan.WithoutTiles(FloorPlanStatus.NoRoom, null);
            }

            if (PolygonMath.SignedArea(room.Boundary) > _maximumTileCount * TileArea)
            {
                return FloorPlan.WithoutTiles(FloorPlanStatus.TooLarge, room);
            }

            List<PlannedTile> tiles = CoverAreas(TrianglesOf(room), BlockedAreasIn(room, existingFloors));
            FloorPlanStatus status = StatusFor(tiles.Count);
            return status == FloorPlanStatus.Ready
                ? new FloorPlan(status, tiles, room)
                : FloorPlan.WithoutTiles(status, room);
        }

        /// <summary>The parts of the room where no floor lies and no inner room stands.</summary>
        public static List<ConvexPolygon> FindUncoveredAreas(WalledRoom room, IReadOnlyList<ConvexPolygon> existingFloors)
        {
            return BlockedAreasIn(room, existingFloors)
                .Aggregate(TrianglesOf(room), (areas, blocked) =>
                    areas.SelectMany(area => area.Without(blocked, SmallestPartArea)).ToList())
                .FindAll(IsLargeEnough);
        }

        private static List<ConvexPolygon> TrianglesOf(WalledRoom room)
        {
            return PolygonTriangulator.Triangulate(room.Boundary, EdgeKind.RoomBoundary);
        }

        private static List<ConvexPolygon> BlockedAreasIn(WalledRoom room, IReadOnlyList<ConvexPolygon> existingFloors)
        {
            return room.InnerRooms
                .SelectMany(innerRoom => PolygonTriangulator.Triangulate(innerRoom, EdgeKind.Internal))
                .Concat(existingFloors)
                .ToList();
        }

        /// <summary>Covers areas that do not overlap each other, without checking the largest number of tiles.</summary>
        public List<PlannedTile> CoverAreas(List<ConvexPolygon> areas, List<ConvexPolygon> blockedAreas)
        {
            List<Vector2> corners = areas.SelectMany(area => area.Points).ToList();
            return corners.Count == 0
                ? new List<PlannedTile>()
                : MergeSplinters(CreateTiles(corners, areas, blockedAreas));
        }

        private FloorPlanStatus StatusFor(int tileCount)
        {
            if (tileCount == 0)
            {
                return FloorPlanStatus.AlreadyCovered;
            }

            return tileCount > _maximumTileCount ? FloorPlanStatus.TooLarge : FloorPlanStatus.Ready;
        }

        private List<PlannedTile> CreateTiles(
            IReadOnlyList<Vector2> boundary,
            List<ConvexPolygon> roomTriangles,
            List<ConvexPolygon> blockedAreas)
        {
            int firstColumn = Mathf.FloorToInt((boundary.Min(point => point.x) - _tileRect.xMin) / _tileRect.width);
            int lastColumn = Mathf.FloorToInt((boundary.Max(point => point.x) - _tileRect.xMin) / _tileRect.width);
            int firstRow = Mathf.FloorToInt((boundary.Min(point => point.y) - _tileRect.yMin) / _tileRect.height);
            int lastRow = Mathf.FloorToInt((boundary.Max(point => point.y) - _tileRect.yMin) / _tileRect.height);
            List<PlannedTile> tiles = new List<PlannedTile>();
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                for (int row = firstRow; row <= lastRow; row++)
                {
                    PlannedTile tile = CreateTile(column, row, roomTriangles, blockedAreas);
                    if (tile != null)
                    {
                        tiles.Add(tile);
                    }
                }
            }

            return tiles;
        }

        private PlannedTile CreateTile(
            int column,
            int row,
            List<ConvexPolygon> roomTriangles,
            List<ConvexPolygon> blockedAreas)
        {
            Vector2 modelOffset = new Vector2(column * _tileRect.width, row * _tileRect.height);
            float modelHeight = Vector2.Dot(_slope, modelOffset);
            ConvexPolygon wholeTile = ConvexPolygon.Rectangle(
                _tileRect.min + modelOffset, _tileRect.max + modelOffset, EdgeKind.TileBorder);
            IEnumerable<ConvexPolygon> polygons = roomTriangles
                .Select(triangle => triangle.IntersectedWith(wholeTile))
                .Where(polygon => polygon != null)
                .Select(polygon => WithTileBorders(polygon, wholeTile));
            foreach (ConvexPolygon blockedArea in blockedAreas.Where(area => area.IntersectedWith(wholeTile) != null))
            {
                polygons = polygons.SelectMany(polygon => polygon.Without(blockedArea, SmallestPartArea)).ToList();
            }

            List<ConvexPolygon> usablePolygons = polygons.Where(IsLargeEnough).ToList();
            if (usablePolygons.Count == 0)
            {
                return null;
            }

            bool isWhole = usablePolygons.Sum(polygon => polygon.Area) >= TileArea * WholeTileShare;
            return isWhole
                ? new PlannedTile(new[] { new TilePart(wholeTile, modelOffset, modelHeight) }, true, _slope)
                : new PlannedTile(
                    usablePolygons.Select(polygon => new TilePart(polygon, modelOffset, modelHeight)), false, _slope);
        }

        /// <summary>
        /// A seam in the old floor can lie exactly on the border of the new tile, where the model has its own side.
        /// </summary>
        private static ConvexPolygon WithTileBorders(ConvexPolygon polygon, ConvexPolygon tile)
        {
            List<EdgeKind> edgeKinds = polygon.EdgeKinds
                .Select((kind, i) => kind == EdgeKind.Internal && IsOnBorder(polygon.Points[i], polygon.PointAfter(i), tile)
                    ? EdgeKind.TileBorder
                    : kind)
                .ToList();
            return new ConvexPolygon(polygon.Points, edgeKinds);
        }

        private static bool IsOnBorder(Vector2 start, Vector2 end, ConvexPolygon tile)
        {
            const float LargestDistance = 0.005f;
            return Enumerable.Range(0, tile.Points.Count).Any(i =>
                PolygonMath.DistanceToSegment(tile.Points[i], tile.PointAfter(i), start) < LargestDistance
                && PolygonMath.DistanceToSegment(tile.Points[i], tile.PointAfter(i), end) < LargestDistance);
        }

        private static bool IsLargeEnough(ConvexPolygon polygon)
        {
            return polygon.Area > SmallestPartArea && polygon.Thickness() > SmallestPartThickness;
        }

        private List<PlannedTile> MergeSplinters(List<PlannedTile> tiles)
        {
            float splinterArea = TileArea * SplinterShare;
            List<PlannedTile> remainingTiles = new List<PlannedTile>(tiles);
            foreach (PlannedTile splinter in tiles.Where(tile => tile.Area < splinterArea).OrderBy(tile => tile.Area).ToList())
            {
                PlannedTile host = splinter.Area < splinterArea ? FindHost(splinter, remainingTiles) : null;
                if (host != null)
                {
                    host.TakeOver(splinter);
                    remainingTiles.Remove(splinter);
                }
            }

            return remainingTiles;
        }

        private PlannedTile FindHost(PlannedTile splinter, List<PlannedTile> tiles)
        {
            return tiles
                .Where(tile => tile != splinter && AreNeighbours(tile, splinter))
                .Where(tile => SharedSideLength(tile, splinter) > ShortestSharedSide)
                .OrderBy(tile => tile.IsWhole)
                .ThenByDescending(tile => SharedSideLength(tile, splinter))
                .FirstOrDefault();
        }

        private bool AreNeighbours(PlannedTile first, PlannedTile second)
        {
            float longestStep = Mathf.Max(_tileRect.width, _tileRect.height) * 1.01f;
            return first.Parts.Exists(firstPart => second.Parts.Exists(secondPart =>
                Vector2.Distance(firstPart.ModelOffset, secondPart.ModelOffset) <= longestStep));
        }

        private static float SharedSideLength(PlannedTile first, PlannedTile second)
        {
            return first.Parts.Sum(firstPart => second.Parts.Sum(secondPart =>
                SharedSideLength(firstPart.Polygon, secondPart.Polygon)));
        }

        public static float SharedSideLength(ConvexPolygon first, ConvexPolygon second)
        {
            float sharedLength = 0f;
            for (int i = 0; i < first.Points.Count; i++)
            {
                for (int j = 0; j < second.Points.Count; j++)
                {
                    sharedLength += OverlapLength(
                        first.Points[i], first.PointAfter(i), second.Points[j], second.PointAfter(j));
                }
            }

            return sharedLength;
        }

        private static float OverlapLength(Vector2 start, Vector2 end, Vector2 otherStart, Vector2 otherEnd)
        {
            const float LargestDistance = 0.002f;
            Vector2 direction = (end - start).normalized;
            bool isOnSameLine = Mathf.Abs(PolygonMath.Cross(direction, otherStart - start)) < LargestDistance
                && Mathf.Abs(PolygonMath.Cross(direction, otherEnd - start)) < LargestDistance;
            if (!isOnSameLine)
            {
                return 0f;
            }

            float otherFrom = Vector2.Dot(otherStart - start, direction);
            float otherTo = Vector2.Dot(otherEnd - start, direction);
            float overlapStart = Mathf.Max(0f, Mathf.Min(otherFrom, otherTo));
            float overlapEnd = Mathf.Min(Vector2.Distance(start, end), Mathf.Max(otherFrom, otherTo));
            return Mathf.Max(0f, overlapEnd - overlapStart);
        }
    }
}
