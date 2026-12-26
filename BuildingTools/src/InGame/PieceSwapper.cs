using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans how a whole floor, roof or row of walls changes to the held piece.</summary>
    internal static class PieceSwapper
    {
        private const float SameHeightTolerance = 0.1f;
        private const float SameShapeTolerance = 0.03f;

        public static BuildPlan Plan(FillRequest request)
        {
            Piece target = request.TargetPiece;
            PieceShape targetShape = target == null ? PieceShape.Other : PieceShapeCatalog.ShapeOf(target.gameObject);
            if (request.HeldShape.Floor != null)
            {
                return targetShape.Floor == null ? Refused("floor") : PlanFloor(request, target);
            }

            if (request.HeldShape.Roof != null)
            {
                return targetShape.Roof == null ? Refused("roof") : PlanRoof(request, target);
            }

            return targetShape.Wall == null || targetShape.Wall.IsDoor ? Refused("wall") : WallSwapper.Plan(request);
        }

        public static bool IsHeldKind(FillRequest request, Piece piece)
        {
            return Utils.GetPrefabName(piece.gameObject) == Utils.GetPrefabName(request.HeldPiece.gameObject);
        }

        public static BuildPlan RefusedAsSame() => BuildPlan.Refused("This is already made of the piece in your hand.");

        private static BuildPlan Refused(string kind) => BuildPlan.Refused($"Look at a {kind} to swap all of it for the piece in your hand.");

        private static BuildPlan PlanFloor(FillRequest request, Piece target)
        {
            FloorShape newFloor = request.HeldShape.Floor;
            float height = WalkingHeight(target);
            List<Piece> connected = ConnectedFloors(target);
            if (connected == null)
            {
                return BuildPlan.Refused("Only level floors can be swapped.");
            }

            if (connected.TrueForAll(piece => IsHeldKind(request, piece)))
            {
                return RefusedAsSame();
            }

            if (connected.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value)
            {
                return BuildPlan.Refused(BuildPlan.TooLargeMessage());
            }

            FloorFrame frame = FrameOnGridOf(target, newFloor, height);
            List<ConvexPolygon> areas = FootprintJoiner.Join(connected.SelectMany(piece => FootprintsOf(piece, frame)));
            List<PlannedTile> tiles = new FloorPlanner(newFloor.Area, int.MaxValue).CoverAreas(areas, new List<ConvexPolygon>());
            return Finish(connected, tiles.ConvertAll(tile => FloorFiller.ToPiece(tile, frame)), PreviewFaces.ForTiles(
                tiles, point => frame.ToWorld(point, Mathf.Max(newFloor.Top, height - frame.Origin.y) + 0.1f)).ToList());
        }

        /// <summary>The whole floor of a room. Null for a floor that is not level.</summary>
        public static List<Piece> ConnectedFloors(Piece target)
        {
            BuildingSite site = new BuildingSite(target.transform.position);
            float height = WalkingHeight(target);
            List<Piece> floors = site.Pieces
                .Where(piece => PieceShapeCatalog.ShapeOf(piece.gameObject).Floor != null)
                .Where(piece => piece.transform.up.y > 0.99f && Mathf.Abs(WalkingHeight(piece) - height) < SameHeightTolerance)
                .ToList();
            if (!floors.Contains(target))
            {
                return null;
            }

            List<StandingWall> walls = site.Walls.Where(wall => wall.Bottom < height + 0.5f && wall.Top > height + 0.5f).ToList();
            return ConnectedSurfaces
                .Find(floors.ConvertAll(EdgesOfFloor), floors.IndexOf(target), middle => walls.Exists(wall => IsBelowWall(wall, middle)))
                .ConvertAll(i => floors[i]);
        }

        /// <summary>All sides of the roof that have the same slope and hang together.</summary>
        public static List<RoofSurface> ConnectedRoofs(Piece target)
        {
            RoofShape shape = PieceShapeCatalog.ShapeOf(target.gameObject).Roof;
            List<RoofSurface> roofs = new BuildingSite(target.transform.position).Pieces
                .Select(RoofSurface.Of)
                .Where(roof => roof != null && IsSameShape(shape, roof.Shape))
                .ToList();
            List<IReadOnlyList<SurfaceEdge>> edges = roofs.ConvertAll<IReadOnlyList<SurfaceEdge>>(roof => roof.Outlines.SelectMany(EdgesOf).ToList());
            int first = roofs.FindIndex(roof => roof.Piece == target);
            return first < 0 ? new List<RoofSurface>() : ConnectedSurfaces.Find(edges, first, _ => false).ConvertAll(i => roofs[i]);
        }

        public static BuildPlan Finish(List<Piece> oldPieces, List<PlannedPiece> newPieces, List<PreviewFace> faces)
        {
            if (newPieces.Count == 0)
            {
                return BuildPlan.Refused("There is nothing to swap here.");
            }

            return newPieces.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value
                ? BuildPlan.Refused(BuildPlan.TooLargeMessage(), faces)
                : BuildPlan.Replacing(oldPieces, newPieces, faces);
        }

        private static float WalkingHeight(Piece piece)
        {
            return piece.transform.position.y + PieceShapeCatalog.ShapeOf(piece.gameObject).Floor.SnapHeights.Last();
        }

        private static bool IsBelowWall(StandingWall wall, Vector3 point)
        {
            const float LargestDistance = 0.2f;
            return PolygonMath.DistanceToSegment(
                PieceShapeSource.SeenFromAbove(wall.Start),
                PieceShapeSource.SeenFromAbove(wall.End),
                PieceShapeSource.SeenFromAbove(point)) < LargestDistance;
        }

        /// <summary>The new grid starts at a corner of the old tile, so tiles of the same size need no new cuts.</summary>
        private static FloorFrame FrameOnGridOf(Piece target, FloorShape newFloor, float height)
        {
            CutPiece cutPiece = target.GetComponent<CutPiece>();
            Vector2 modelOffset = cutPiece == null ? Vector2.zero : cutPiece.Parts[0].ModelOffset;
            Vector2 origin = PieceShapeCatalog.ShapeOf(target.gameObject).Floor.Area.min + modelOffset - newFloor.Area.min;
            Vector3 position = target.transform.TransformPoint(new Vector3(origin.x, 0f, origin.y));
            position.y = height - newFloor.SnapHeights.Last();
            return new FloorFrame(position, Quaternion.Euler(0f, target.transform.eulerAngles.y, 0f));
        }

        private static IEnumerable<ConvexPolygon> FootprintsOf(Piece piece, FloorFrame frame)
        {
            return FloorFiller.Footprints(piece, PieceShapeCatalog.ShapeOf(piece.gameObject).Floor, frame);
        }

        private static IReadOnlyList<SurfaceEdge> EdgesOfFloor(Piece piece)
        {
            FloorFrame frame = new FloorFrame(new Vector3(piece.transform.position.x, WalkingHeight(piece), piece.transform.position.z), Quaternion.identity);
            return FootprintsOf(piece, frame)
                .SelectMany(polygon => EdgesOf(polygon.Points.Select(point => frame.ToWorld(point)).ToList()))
                .ToList();
        }

        private static IEnumerable<SurfaceEdge> EdgesOf(List<Vector3> corners)
        {
            return corners.Select((corner, i) => new SurfaceEdge(corner, corners[(i + 1) % corners.Count]));
        }

        private static BuildPlan PlanRoof(FillRequest request, Piece target)
        {
            RoofShape newRoof = request.HeldShape.Roof;
            if (!IsSameShape(newRoof, PieceShapeCatalog.ShapeOf(target.gameObject).Roof))
            {
                return BuildPlan.Refused("The new roof must have the same slope and size as this one.");
            }

            List<RoofSurface> old = ConnectedRoofs(target).FindAll(roof => !IsHeldKind(request, roof.Piece));
            return old.Count == 0
                ? RefusedAsSame()
                : Finish(
                    old.ConvertAll(roof => roof.Piece),
                    old.ConvertAll(roof => WithNewModel(roof, newRoof)),
                    old.SelectMany(roof => roof.Outlines).Select(outline => PreviewFaces.ForSurface(outline, 0.2f)).ToList());
        }

        private static bool IsSameShape(RoofShape first, RoofShape second)
        {
            return Mathf.Abs(first.Steepness - second.Steepness) < SameShapeTolerance
                && Mathf.Abs(first.Width - second.Width) < SameShapeTolerance
                && Mathf.Abs((first.Area.width * first.Area.height) - (second.Area.width * second.Area.height)) < SameShapeTolerance;
        }

        /// <summary>Keeps the cuts of the old piece, also when the new model has its lower edge at another side.</summary>
        private static PlannedPiece WithNewModel(RoofSurface old, RoofShape newRoof)
        {
            Transform transform = old.Piece.transform;
            Vector3 newUphill = new Vector3(newRoof.Uphill.x, 0f, newRoof.Uphill.y);
            Vector3 oldUphill = new Vector3(old.Shape.Uphill.x, 0f, old.Shape.Uphill.y);
            Quaternion turn = Quaternion.Euler(0f, Vector3.SignedAngle(newUphill, oldUphill, Vector3.up), 0f);
            Vector3 shift = old.Shape.LowerEdge - (turn * newRoof.LowerEdge);
            CutPiece cutPiece = old.Piece.GetComponent<CutPiece>();
            if (cutPiece == null)
            {
                return new PlannedPiece(transform.position + (transform.rotation * shift), transform.rotation * turn, (byte[])null);
            }

            Vector2 ToNewModel(Vector2 point) =>
                PieceShapeSource.SeenFromAbove(Quaternion.Inverse(turn) * new Vector3(point.x, 0f, point.y));
            IEnumerable<TilePart> parts = cutPiece.Parts.Select(part => new TilePart(
                new ConvexPolygon(part.Polygon.Points.Select(ToNewModel).ToList(), part.Polygon.EdgeKinds),
                ToNewModel(part.ModelOffset + PieceShapeSource.SeenFromAbove(shift)),
                part.ModelHeight));
            return new PlannedPiece(transform.position + (Vector3.up * shift.y), transform.rotation * turn, parts);
        }
    }
}
