using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>Tiles that follow the same grid. Their positions are relative to that grid.</summary>
    public sealed class FittedTiles
    {
        public FittedTiles(FloorGrid grid, IReadOnlyList<PlannedTile> tiles)
        {
            Grid = grid;
            Tiles = tiles;
        }

        public FloorGrid Grid { get; }

        public IReadOnlyList<PlannedTile> Tiles { get; }
    }

    public sealed class FittedFloor
    {
        public FittedFloor(FloorPlanStatus status, WalledRoom room, IReadOnlyList<FittedTiles> groups)
        {
            Status = status;
            Room = room;
            Groups = groups;
        }

        public FloorPlanStatus Status { get; }

        public WalledRoom Room { get; }

        public IReadOnlyList<FittedTiles> Groups { get; }
    }

    /// <summary>
    /// Fills a room that has some floor already. Every hole gets the grid that needs the fewest pieces, so a hole with
    /// the size of one piece gets one whole piece, wherever the held piece is.
    /// </summary>
    public sealed class FloorFitter
    {
        private const float SmallestArea = 0.0005f;

        // About 10 x 10 cm. Nobody should pay for a piece to close a crack between two crooked floors.
        private const float SmallestHoleArea = 0.01f;
        private const float ShortestSharedSide = 0.05f;
        private const float LargestDistanceToNeighbour = 0.1f;

        // Trying a grid takes longer for a large hole, where it also matters less.
        private const float TilesToTry = 200f;
        private const int FewestGrids = 3;
        private const int MostGrids = 16;

        // The middle of a wall is rarely exactly on the grid. A whole piece may end this far inside the wall.
        private const float LargestOverlapWithWall = 0.12f;
        private const float SmallestShareInRoom = 0.88f;
        private const float LargestShareOnOtherFloor = 0.01f;

        private readonly Rect _tile;
        private readonly int _maximumTileCount;
        private readonly FloorPlanner _planner;

        public FloorFitter(Rect tile, int maximumTileCount)
        {
            _tile = tile;
            _maximumTileCount = maximumTileCount;
            _planner = new FloorPlanner(tile, maximumTileCount);
        }

        private float TileArea => _tile.width * _tile.height;

        /// <param name="room">The room to fill, or null.</param>
        /// <param name="blockedAreas">What the floors in the room cover.</param>
        /// <param name="floorOutlines">The rectangles of these floors before they were cut, which show their grids.</param>
        public FittedFloor Plan(
            WalledRoom room, IReadOnlyList<ConvexPolygon> blockedAreas, IReadOnlyList<ConvexPolygon> floorOutlines)
        {
            FloorPlan plan = _planner.Plan(room, blockedAreas);
            if (plan.Status != FloorPlanStatus.Ready || floorOutlines.Count == 0)
            {
                return new FittedFloor(plan.Status, room, new[] { new FittedTiles(FloorGrid.OfHeldPiece, plan.Tiles) });
            }

            List<FittedTiles> groups = FindHoles(FloorPlanner.FindUncoveredAreas(room, blockedAreas))
                .Where(hole => hole.Sum(area => area.Area) >= SmallestHoleArea)
                .Select(hole => FillHole(hole, blockedAreas, floorOutlines))
                .Where(group => group.Tiles.Count > 0)
                .ToList();
            int tileCount = groups.Sum(group => group.Tiles.Count);
            return tileCount > _maximumTileCount
                ? new FittedFloor(FloorPlanStatus.TooLarge, room, new List<FittedTiles>())
                : new FittedFloor(tileCount == 0 ? FloorPlanStatus.AlreadyCovered : FloorPlanStatus.Ready, room, groups);
        }

        /// <summary>Puts areas that touch each other together.</summary>
        private static List<List<ConvexPolygon>> FindHoles(List<ConvexPolygon> areas)
        {
            List<List<ConvexPolygon>> holes = new List<List<ConvexPolygon>>();
            HashSet<ConvexPolygon> remaining = new HashSet<ConvexPolygon>(areas);
            while (remaining.Count > 0)
            {
                List<ConvexPolygon> hole = new List<ConvexPolygon> { remaining.First() };
                remaining.Remove(hole[0]);
                for (int i = 0; i < hole.Count; i++)
                {
                    ConvexPolygon current = hole[i];
                    List<ConvexPolygon> neighbours = remaining
                        .Where(other => other.IsNear(current, SmallestArea))
                        .Where(other => FloorPlanner.SharedSideLength(current, other) > ShortestSharedSide)
                        .ToList();
                    hole.AddRange(neighbours);
                    remaining.ExceptWith(neighbours);
                }

                holes.Add(hole);
            }

            return holes;
        }

        private FittedTiles FillHole(
            List<ConvexPolygon> hole, IReadOnlyList<ConvexPolygon> blockedAreas, IReadOnlyList<ConvexPolygon> floorOutlines)
        {
            List<ConvexPolygon> neighbours = floorOutlines
                .Where(outline => hole.Exists(area => area.IsNear(outline, LargestDistanceToNeighbour)))
                .ToList();
            List<ConvexPolygon> closeBlockedAreas = blockedAreas
                .Where(blocked => hole.Exists(area => area.IsNear(blocked, Mathf.Max(_tile.width, _tile.height))))
                .ToList();
            return FindGrids(hole, neighbours)
                .Select(grid => FillHole(hole, closeBlockedAreas, grid))
                .OrderBy(group => group.Tiles.Count)
                .ThenBy(group => group.Tiles.Count(tile => !tile.IsWhole))
                .First();
        }

        private FittedTiles FillHole(List<ConvexPolygon> hole, List<ConvexPolygon> blockedAreas, FloorGrid grid)
        {
            List<ConvexPolygon> blockedInGrid = blockedAreas.ConvertAll(grid.ToGrid);
            List<PlannedTile> tiles = _planner.CoverAreas(hole.ConvertAll(grid.ToGrid), new List<ConvexPolygon>());
            return new FittedTiles(grid, tiles.ConvertAll(tile => WholeIfItFits(tile, blockedInGrid)));
        }

        /// <summary>The best grids first, because the first one wins when others need as many pieces.</summary>
        private List<FloorGrid> FindGrids(List<ConvexPolygon> hole, List<ConvexPolygon> neighbours)
        {
            float tilesInHole = hole.Sum(area => area.Area) / TileArea;
            int largestCount = Mathf.Clamp((int)(TilesToTry / tilesInHole), FewestGrids, MostGrids);
            List<FloorGrid> ofNeighbours = WithoutRepeats(neighbours.SelectMany(GridsAtCorners));
            IEnumerable<FloorGrid> ofHole = ofNeighbours
                .Select(grid => grid.Right)
                .Take(1)
                .SelectMany(side => hole.SelectMany(area => area.Points)
                    .Select(corner => FloorGrid.WithCornerAt(corner, side, _tile)));
            bool isHeldPieceLinedUp = ofNeighbours.Exists(grid => grid.IsSameAs(FloorGrid.OfHeldPiece, _tile));
            FloorGrid[] ofHeldPiece = new[] { FloorGrid.OfHeldPiece };
            return isHeldPieceLinedUp
                ? WithoutRepeats(ofHeldPiece.Concat(ofNeighbours).Concat(ofHole)).Take(largestCount).ToList()
                : WithoutRepeats(ofNeighbours.Concat(ofHole)).Take(largestCount).Concat(ofHeldPiece).ToList();
        }

        private IEnumerable<FloorGrid> GridsAtCorners(ConvexPolygon outline)
        {
            return outline.Points.Select((corner, i) =>
                FloorGrid.WithCornerAt(corner, outline.PointAfter(i) - corner, _tile));
        }

        private List<FloorGrid> WithoutRepeats(IEnumerable<FloorGrid> grids)
        {
            List<FloorGrid> different = new List<FloorGrid>();
            foreach (FloorGrid grid in grids)
            {
                if (!different.Exists(earlier => earlier.IsSameAs(grid, _tile)))
                {
                    different.Add(grid);
                }
            }

            return different;
        }

        private PlannedTile WholeIfItFits(PlannedTile tile, List<ConvexPolygon> blockedAreas)
        {
            Vector2 offset = tile.Parts[0].ModelOffset;
            bool isFromOneTile = tile.Parts.TrueForAll(part => part.ModelOffset == offset);
            if (tile.IsWhole || !isFromOneTile || tile.Area < TileArea * SmallestShareInRoom)
            {
                return tile;
            }

            ConvexPolygon whole = ConvexPolygon.Rectangle(_tile.min + offset, _tile.max + offset, EdgeKind.TileBorder);
            bool isEndingInsideWalls = whole.Points.All(corner =>
                tile.Parts.Exists(part => DistanceTo(part.Polygon, corner) <= LargestOverlapWithWall));
            float areaOnOtherFloors = blockedAreas.Sum(blocked => blocked.IntersectedWith(whole)?.Area ?? 0f);
            return isEndingInsideWalls && areaOnOtherFloors <= TileArea * LargestShareOnOtherFloor
                ? new PlannedTile(new[] { new TilePart(whole, offset) }, true, Vector2.zero)
                : tile;
        }

        private static float DistanceTo(ConvexPolygon polygon, Vector2 position)
        {
            return PolygonMath.Contains(polygon.Points, position)
                ? 0f
                : Enumerable.Range(0, polygon.Points.Count)
                    .Min(i => PolygonMath.DistanceToSegment(polygon.Points[i], polygon.PointAfter(i), position));
        }
    }
}
