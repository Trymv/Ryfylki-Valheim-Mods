using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans a floor over the whole room, cut along the middle of the walls.</summary>
    internal static class FloorFiller
    {
        private const float PreviewHeight = 0.03f;
        private const float WallHeightTolerance = 0.3f;
        private const float SameFloorHeightTolerance = 0.2f;
        private const float SameThicknessTolerance = 0.2f;
        private const float LargestSharedThickness = 0.6f;

        // On uneven ground the held piece follows the terrain, so it is lifted to the nearby wall edge.
        private const float LargestSnapToWallHeight = 0.35f;

        public static BuildPlan Plan(FillRequest request)
        {
            FloorShape floor = request.HeldShape.Floor;
            BuildingSite site = new BuildingSite(request.HeldPiece.position);
            (float originHeight, float wallHeight) = FindHeights(site, floor, request.HeldPiece.position.y);
            Vector3 origin = request.HeldPiece.position;
            origin.y = originHeight;
            FloorFrame frame = new FloorFrame(origin, Quaternion.Euler(0f, request.HeldPiece.eulerAngles.y, 0f));
            IEnumerable<StandingWall> walls = site.Walls.Where(wall =>
                wallHeight >= wall.Bottom - WallHeightTolerance && wallHeight <= wall.Top + WallHeightTolerance);
            WalledRoom room = RoomSearch.Find(request, walls, frame, null);
            FloorPlanner planner = new FloorPlanner(floor.Area, BuildingToolsPlugin.Instance.MaximumPieceCount.Value);
            FloorPlan plan = planner.Plan(room, FindExistingFloors(site, floor, frame));

            Vector3 ToPreview(Vector2 point) => frame.ToWorld(point, floor.Top + PreviewHeight);
            return plan.Status == FloorPlanStatus.Ready
                ? BuildPlan.Ready(
                    plan.Tiles.Select(tile => ToPiece(tile, frame)).ToList(),
                    PreviewFaces.ForTiles(plan.Tiles, ToPreview).ToList())
                : BuildPlan.Refused(Explain(plan.Status), PreviewFaces.ForOutline(plan.Room, ToPreview));
        }

        public static PlannedPiece ToPiece(PlannedTile tile, FloorFrame frame)
        {
            return new PlannedPiece(
                frame.ToWorld(tile.Position), frame.Rotation, tile.IsWhole ? null : tile.PartsRelativeToPosition());
        }

        private static string Explain(FloorPlanStatus status)
        {
            switch (status)
            {
                case FloorPlanStatus.NoRoom:
                    return "No closed room here. The walls must connect all the way around.";
                case FloorPlanStatus.TooLarge:
                    return BuildPlan.TooLargeMessage();
                default:
                    return "This room already has a floor.";
            }
        }

        /// <summary>Lines one of the floor's snap heights up with the closest top or bottom of a wall.</summary>
        private static (float OriginHeight, float WallHeight) FindHeights(BuildingSite site, FloorShape floor, float heldHeight)
        {
            float upperSnap = floor.SnapHeights.Last();
            return site.Walls
                .SelectMany(wall => new[] { wall.Bottom, wall.Top })
                .SelectMany(wallHeight => floor.SnapHeights.Select(snap => (OriginHeight: wallHeight - snap, WallHeight: wallHeight)))
                .Where(match => Mathf.Abs(match.OriginHeight - heldHeight) <= LargestSnapToWallHeight)
                .OrderBy(match => Mathf.Abs(match.OriginHeight - heldHeight))
                .DefaultIfEmpty((OriginHeight: heldHeight, WallHeight: heldHeight + upperSnap))
                .First();
        }

        private static List<ConvexPolygon> FindExistingFloors(BuildingSite site, FloorShape newFloor, FloorFrame frame)
        {
            return site.Pieces
                .Select(piece => (Piece: piece, Shape: PieceShapeCatalog.ShapeOf(piece.gameObject).Floor))
                .Where(floor => floor.Shape != null && IsLevel(floor.Piece.transform))
                .Where(floor => IsInTheWay(floor.Piece, floor.Shape, newFloor, frame.Origin.y))
                .SelectMany(floor => Footprints(floor.Piece, floor.Shape, frame))
                .ToList();
        }

        private static bool IsLevel(Transform piece) => Vector3.Dot(piece.up, Vector3.up) > 0.99f;

        /// <summary>A wooden floor lying on a stone floor touches it, but is not in its way.</summary>
        private static bool IsInTheWay(Piece piece, FloorShape shape, FloorShape newFloor, float newHeight)
        {
            float height = piece.transform.position.y;
            float thickness = shape.Top - shape.Bottom;
            float newThickness = newFloor.Top - newFloor.Bottom;
            float shared = Mathf.Min(height + shape.Top, newHeight + newFloor.Top)
                - Mathf.Max(height + shape.Bottom, newHeight + newFloor.Bottom);
            bool isMostlyInside = shared > Mathf.Min(thickness, newThickness) * LargestSharedThickness;
            bool isSameFloor = Mathf.Abs(thickness - newThickness) < SameThicknessTolerance
                && Mathf.Abs(height + shape.Top - newHeight - newFloor.Top) <= SameFloorHeightTolerance;
            return isMostlyInside || isSameFloor;
        }

        public static IEnumerable<ConvexPolygon> Footprints(Piece piece, FloorShape shape, FloorFrame frame)
        {
            CutPiece cutPiece = piece.GetComponent<CutPiece>();
            IEnumerable<ConvexPolygon> outlines = cutPiece != null
                ? cutPiece.Parts.Select(part => part.Polygon)
                : new[] { ConvexPolygon.Rectangle(shape.Area.min, shape.Area.max, EdgeKind.Internal) };
            return outlines.Select(outline => ToPlan(outline, piece.transform, frame));
        }

        private static ConvexPolygon ToPlan(ConvexPolygon outline, Transform piece, FloorFrame frame)
        {
            List<Vector2> points = outline.Points
                .Select(point => frame.ToPlan(piece.TransformPoint(new Vector3(point.x, 0f, point.y))))
                .ToList();
            return new ConvexPolygon(points, outline.Points.Select(_ => EdgeKind.Internal).ToList());
        }
    }
}
