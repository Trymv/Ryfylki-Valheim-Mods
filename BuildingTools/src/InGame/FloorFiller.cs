using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans a floor over the whole room, cut along the middle of the walls.</summary>
    internal static class FloorFiller
    {
        /// <summary>A floor or trapdoor that is built already.</summary>
        private sealed class StandingFloor
        {
            public StandingFloor(Piece piece, FloorShape shape)
            {
                Piece = piece;
                Shape = shape;
            }

            public Piece Piece { get; }

            public FloorShape Shape { get; }

            public float Bottom => Piece.transform.position.y + Shape.Bottom;

            public float Top => Piece.transform.position.y + Shape.Top;
        }

        private const float PreviewHeight = 0.03f;
        private const float WallHeightTolerance = 0.3f;
        private const float SameFloorHeightTolerance = 0.2f;
        private const float SameThicknessTolerance = 0.2f;
        private const float LargestSharedThickness = 0.6f;

        // On uneven ground the held piece follows the terrain, so it is lifted to the nearby floor or wall edge.
        private const float LargestHeightChange = 0.35f;
        private const float SnappedHeightTolerance = 0.01f;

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
            List<StandingFloor> standingFloors = FindStandingFloors(site);
            FloorFrame level = frame.AtHeight(FindFloorHeight(standingFloors, floor, frame, room) ?? originHeight);
            List<StandingFloor> inTheWay = standingFloors.FindAll(standing => IsInTheWay(standing, floor, level.Origin.y));
            FittedFloor plan = new FloorFitter(floor.Area, BuildingToolsPlugin.Instance.MaximumPieceCount.Value).Plan(
                room,
                inTheWay.SelectMany(standing => Footprints(standing.Piece, standing.Shape, level)).ToList(),
                inTheWay.ConvertAll(standing => OutlineBeforeCutting(standing, level)));
            return plan.Status == FloorPlanStatus.Ready
                ? ToBuildPlan(plan, floor, level)
                : BuildPlan.Refused(
                    Explain(plan.Status),
                    PreviewFaces.ForOutline(plan.Room, point => level.ToWorld(point, floor.Top + PreviewHeight)));
        }

        private static BuildPlan ToBuildPlan(FittedFloor plan, FloorShape floor, FloorFrame level)
        {
            List<PlannedPiece> pieces = new List<PlannedPiece>();
            List<PreviewFace> faces = new List<PreviewFace>();
            foreach (FittedTiles group in plan.Groups)
            {
                FloorFrame gridFrame = level.OnGrid(group.Grid);
                pieces.AddRange(group.Tiles.Select(tile => ToPiece(tile, gridFrame)));
                faces.AddRange(PreviewFaces.ForTiles(
                    group.Tiles, point => gridFrame.ToWorld(point, floor.Top + PreviewHeight)));
            }

            return BuildPlan.Ready(pieces, faces);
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
                .Where(match => Mathf.Abs(match.OriginHeight - heldHeight) <= LargestHeightChange)
                .OrderBy(match => Mathf.Abs(match.OriginHeight - heldHeight))
                .DefaultIfEmpty((OriginHeight: heldHeight, WallHeight: heldHeight + upperSnap))
                .First();
        }

        /// <summary>
        /// The height that lines the new floor up with the floor the room has already. A wall edge can be close to that
        /// floor without being level with it. Null when the room has no such floor.
        /// </summary>
        private static float? FindFloorHeight(
            List<StandingFloor> standingFloors, FloorShape newFloor, FloorFrame frame, WalledRoom room)
        {
            if (room == null)
            {
                return null;
            }

            List<float> heights = standingFloors
                .Where(standing => Mathf.Abs(standing.Top - standing.Bottom - newFloor.Top + newFloor.Bottom) < SameThicknessTolerance)
                .Where(standing => Mathf.Abs(standing.Top - newFloor.Top - frame.Origin.y) <= LargestHeightChange)
                .Where(standing => PolygonMath.Contains(room.Boundary, OutlineBeforeCutting(standing, frame).Centroid()))
                .Select(standing => standing.Top - newFloor.Top)
                .ToList();
            return heights
                .OrderBy(height => Mathf.Abs(height - frame.Origin.y) > SnappedHeightTolerance)
                .ThenByDescending(height => heights.Count(other => Mathf.Abs(other - height) < SnappedHeightTolerance))
                .Select(height => (float?)height)
                .FirstOrDefault();
        }

        private static List<StandingFloor> FindStandingFloors(BuildingSite site)
        {
            return site.Pieces
                .Select(piece => (Piece: piece, Shape: PieceShapeCatalog.ShapeOf(piece.gameObject)))
                .Where(standing => standing.Shape.Floor != null || standing.Shape.Trapdoor != null)
                .Where(standing => IsLevel(standing.Piece.transform))
                .Select(standing => new StandingFloor(standing.Piece, standing.Shape.Floor ?? standing.Shape.Trapdoor))
                .ToList();
        }

        private static bool IsLevel(Transform piece) => Vector3.Dot(piece.up, Vector3.up) > 0.99f;

        /// <summary>A wooden floor lying on a stone floor touches it, but is not in its way.</summary>
        private static bool IsInTheWay(StandingFloor standing, FloorShape newFloor, float newHeight)
        {
            float thickness = standing.Top - standing.Bottom;
            float newThickness = newFloor.Top - newFloor.Bottom;
            float shared = Mathf.Min(standing.Top, newHeight + newFloor.Top)
                - Mathf.Max(standing.Bottom, newHeight + newFloor.Bottom);
            bool isMostlyInside = shared > Mathf.Min(thickness, newThickness) * LargestSharedThickness;
            bool isSameFloor = Mathf.Abs(thickness - newThickness) < SameThicknessTolerance
                && Mathf.Abs(standing.Top - newHeight - newFloor.Top) <= SameFloorHeightTolerance;
            return isMostlyInside || isSameFloor;
        }

        /// <summary>The whole rectangle of a floor, also when only a part of it is left.</summary>
        private static ConvexPolygon OutlineBeforeCutting(StandingFloor standing, FloorFrame frame)
        {
            CutPiece cutPiece = standing.Piece.GetComponent<CutPiece>();
            Vector2 offset = cutPiece == null || cutPiece.Parts.Count == 0 ? Vector2.zero : cutPiece.Parts[0].ModelOffset;
            Rect area = standing.Shape.Area;
            ConvexPolygon outline = ConvexPolygon.Rectangle(area.min + offset, area.max + offset, EdgeKind.Internal);
            return ToPlan(outline, standing.Piece.transform, frame);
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
