using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Fills the open space around a door or window with the wall in hand, such as the corners above an arched door.</summary>
    internal sealed class DoorGapFiller
    {
        private const float LargestDistanceToLine = 0.6f;
        private const float LargestAngleToLine = 6f;
        private const float LargestDistanceToNeighbour = 1.1f;

        private readonly WallShape _wall;
        private readonly StandingWall _door;
        private readonly List<StandingWall> _others;
        private readonly Vector3 _origin;
        private readonly Vector3 _direction;

        private DoorGapFiller(WallShape wall, BuildingSite site, StandingWall door)
        {
            _wall = wall;
            _door = door;
            _origin = door.Middle;
            _origin.y = door.Piece.transform.position.y;
            _direction = Flat(door.End - door.Start);
            _others = site.Walls.Where(other => other != door && IsInLine(other)).ToList();

            // The new pieces go on in the same line, and with the same side out, as the wall around the door.
            StandingWall neighbour = FindNeighbour();
            if (neighbour != null)
            {
                Vector3 along = Flat(neighbour.Piece.transform.right);
                _origin += Vector3.Project(neighbour.Middle - _origin, Vector3.Cross(Vector3.up, _direction));
                _direction = Mathf.Abs(Vector3.Dot(along, _direction)) > 0.5f ? along : _direction;
            }
        }

        private Rect TileRect => Rect.MinMaxRect(
            Mathf.Min(_wall.Start.x, _wall.End.x), _wall.Bottom, Mathf.Max(_wall.Start.x, _wall.End.x), _wall.Top);

        /// <summary>Returns null when there is nothing to fill, so a normal row can be built.</summary>
        public static BuildPlan Plan(FillRequest request, BuildingSite site, StandingWall door)
        {
            WallShape wall = request.HeldShape.Wall;
            return wall.IsDoor ? null : new DoorGapFiller(wall, site, door).Plan();
        }

        private BuildPlan Plan()
        {
            List<ConvexPolygon> walls = _others.SelectMany(OutlinesOf).ToList();
            List<ConvexPolygon> gaps = DoorGaps.Find(OutlineOf(_door), walls);
            if (gaps.Count == 0)
            {
                return null;
            }

            if (!WallRowLayout.CanHaveHoles(_wall))
            {
                return BuildPlan.Refused("This wall piece cannot be cut to fit around a door. Choose another wall.");
            }

            // The first tile starts at the left side of the gaps, and the joints line up with their top.
            Vector2 start = new Vector2(
                gaps.Min(gap => gap.Points.Min(point => point.x)), gaps.Max(gap => gap.Points.Max(point => point.y)));
            Vector2 shift = TileRect.min - start;
            int mostPieces = BuildingToolsPlugin.Instance.MaximumPieceCount.Value;
            List<PlannedTile> tiles = new FloorPlanner(TileRect, mostPieces)
                .CoverAreas(gaps.ConvertAll(gap => gap.Moved(shift)), new List<ConvexPolygon>())
                .SelectMany(LooseTiles)
                .ToList();
            if (tiles.Count == 0)
            {
                return null;
            }

            return tiles.Count > mostPieces
                ? BuildPlan.Refused(BuildPlan.TooLargeMessage())
                : BuildPlan.Ready(tiles.ConvertAll(tile => ToPiece(tile, shift)), FacesOf(tiles, shift), "Fills the gaps around the door");
        }

        /// <summary>The corners on both sides of an arch become two pieces, or the game would not see what they rest on.</summary>
        private static IEnumerable<PlannedTile> LooseTiles(PlannedTile tile)
        {
            const float SmallestPiece = 0.002f;
            if (tile.IsWhole)
            {
                return new[] { tile };
            }

            return DoorGaps.ConnectedParts(tile.Parts.Select(part => part.Polygon))
                .Where(group => group.Sum(polygon => polygon.Area) > SmallestPiece)
                .Select(group => new PlannedTile(tile.Parts.Where(part => group.Contains(part.Polygon)), false, Vector2.zero));
        }

        private PlannedPiece ToPiece(PlannedTile tile, Vector2 shift)
        {
            Quaternion rotation = Quaternion.Euler(0f, Vector3.SignedAngle(Vector3.right, _direction, Vector3.up), 0f);
            Vector3 position = ToWorld(tile.Position - shift) - (rotation * (Vector3.forward * _wall.Start.z));
            return new PlannedPiece(position, rotation, tile.IsWhole ? null : tile.PartsRelativeToPosition(), CutView.Front);
        }

        /// <summary>Shown on both sides of the wall, because the door hides what is in the middle.</summary>
        private List<PreviewFace> FacesOf(List<PlannedTile> tiles, Vector2 shift)
        {
            Vector3 toSide = Vector3.Cross(Vector3.up, _direction) * ((_wall.Thickness * 0.5f) + 0.01f);
            return PreviewFaces.ForTiles(tiles, point => ToWorld(point - shift) + toSide)
                .Concat(PreviewFaces.ForTiles(tiles, point => ToWorld(point - shift) - toSide))
                .ToList();
        }

        private Vector3 ToWorld(Vector2 point) => _origin + (_direction * point.x) + (Vector3.up * point.y);

        private Vector2 ToFront(Vector3 point) => new Vector2(Vector3.Dot(point - _origin, _direction), point.y - _origin.y);

        private DoorOutline OutlineOf(StandingWall door)
        {
            Vector3 along = door.Piece.transform.rotation * (door.Shape.End - door.Shape.Start);
            return DoorOutlineReader.Read(door).Placed(ToFront(door.Piece.transform.position), Vector3.Dot(along, _direction) < 0f);
        }

        private IEnumerable<ConvexPolygon> OutlinesOf(StandingWall wall)
        {
            return wall.Shape.IsDoor
                ? OutlineOf(wall).Areas()
                : wall.Outlines
                    .Select(outline => PolygonMath.ConvexHull(outline.Select(ToFront)))
                    .Where(hull => hull.Count >= 3)
                    .Select(hull => new ConvexPolygon(hull, hull.ConvertAll(_ => EdgeKind.RoomBoundary)));
        }

        private StandingWall FindNeighbour()
        {
            Rect door = BoxOf(_door);
            return _others.Where(other => !other.Shape.IsDoor)
                .Select(other => (Wall: other, Distance: DistanceBetween(door, BoxOf(other))))
                .Where(other => other.Distance < LargestDistanceToNeighbour)
                .OrderBy(other => other.Distance)
                .Select(other => other.Wall)
                .FirstOrDefault();
        }

        private Rect BoxOf(StandingWall wall)
        {
            float first = ToFront(wall.Start).x;
            float second = ToFront(wall.End).x;
            return Rect.MinMaxRect(Mathf.Min(first, second), wall.Bottom - _origin.y, Mathf.Max(first, second), wall.Top - _origin.y);
        }

        private static float DistanceBetween(Rect first, Rect second)
        {
            float across = Mathf.Max(0f, first.xMin - second.xMax, second.xMin - first.xMax);
            float upwards = Mathf.Max(0f, first.yMin - second.yMax, second.yMin - first.yMax);
            return Mathf.Max(across, upwards);
        }

        private bool IsInLine(StandingWall wall)
        {
            float angle = Vector3.Angle(Flat(wall.End - wall.Start), _direction);
            Vector3 across = Vector3.Cross(Vector3.up, _direction);
            return (angle < LargestAngleToLine || angle > 180f - LargestAngleToLine)
                && Mathf.Abs(Vector3.Dot(wall.Middle - _origin, across)) < LargestDistanceToLine;
        }

        private static Vector3 Flat(Vector3 direction) => new Vector3(direction.x, 0f, direction.z).normalized;
    }
}
