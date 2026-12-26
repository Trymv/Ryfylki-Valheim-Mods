using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans a roof in the chosen style, with an overhang outside the walls.</summary>
    internal static class RoofFiller
    {
        private const float PreviewHeight = 0.08f;
        private const float SamePlaceTolerance = 0.3f;
        private const float SameDirectionTolerance = 5f;
        private const float RoundingTolerance = 0.02f;
        private const float ThinnestThickWall = 0.6f;
        private const float DepthInWall = 0.03f;

        public static BuildPlan Plan(FillRequest request)
        {
            RoofShape roof = request.HeldShape.Roof;
            BuildingSite site = new BuildingSite(request.HeldPiece.position);
            StandingWall targetWall = site.TargetWall(request);
            float? wallTop = site.FindWallTop(targetWall, request.HeldPiece.position.y + roof.LowerEdge.y);
            if (!wallTop.HasValue)
            {
                return BuildPlan.Refused("Look at the top of a wall to build a roof on it.");
            }

            Vector3 origin = request.HeldPiece.position;
            origin.y = wallTop.Value;
            FloorFrame roomFrame = new FloorFrame(origin, Quaternion.identity);
            WalledRoom room = RoomSearch.Find(request, site.WallsWithTopAt(wallTop.Value), roomFrame, targetWall);
            if (room == null)
            {
                return BuildPlan.Refused("No closed room here. The walls must connect all the way around at the same height.");
            }

            List<PreviewFace> outlineFaces = PreviewFaces.ForOutline(room, point => roomFrame.ToWorld(point, PreviewHeight));
            float thickness = site.WallsWithTopAt(wallTop.Value)
                .Where(wall => IsPartOfRoom(wall, room, roomFrame))
                .Select(wall => wall.Shape.Thickness)
                .DefaultIfEmpty(0f)
                .Max();
            float overhang = BuildingToolsPlugin.Instance.RoofOverhang.Value;
            RoofOutline outline = RoofOutline.FromRoom(room.Boundary).MovedOutward(DistanceToOuterEdge(thickness) + overhang);
            if (outline == null)
            {
                return BuildPlan.Refused("This room is too narrow for the overhang of the roof.", outlineFaces);
            }

            int limit = BuildingToolsPlugin.Instance.MaximumPieceCount.Value;
            if (PolygonMath.SignedArea(outline.Corners) > limit * roof.Area.width * roof.Area.height)
            {
                return BuildPlan.Refused(BuildPlan.TooLargeMessage(), outlineFaces);
            }

            // A round room has no ends for a gable roof. Every closed room can have a hip roof.
            List<int> slopingSides = RoofStyles.FindSlopingSides(outline, request.RoofStyle, request.ScrollSteps);
            bool isStylePossible = slopingSides != null && RoofPlanner.CreateSides(outline, slopingSides) != null;
            slopingSides = isStylePossible ? slopingSides : RoofStyles.FindSlopingSides(outline, RoofStyle.Hip, 0);
            List<RoofSide> sides = RoofPlanner.CreateSides(outline, slopingSides);
            if (sides == null)
            {
                return BuildPlan.Refused("The shape of this room is too complicated for a roof.", outlineFaces);
            }

            // The roof rests on the outer edge of the wall, so the overhang ends a bit lower.
            origin.y = wallTop.Value - (overhang * roof.Steepness) - DepthInWall;
            FloorFrame roofFrame = new FloorFrame(origin, Quaternion.identity);
            BuildPlan plan = PlanSides(site, roof, roofFrame, sides, outlineFaces);
            if (plan.Problem != null)
            {
                return plan;
            }

            BuildPlan supported = RoofSupports.AddTo(plan, request, site, room.Boundary, roomFrame);
            return isStylePossible ? supported : supported.WithNote($"A {request.RoofStyle} roof does not fit this room, so it gets a Hip roof");
        }

        /// <summary>A roof that slopes to all sides, on walls that need not be built yet.</summary>
        /// <param name="topFrame">Without rotation, at the top of the walls.</param>
        public static BuildPlan PlanHip(
            BuildingSite site, RoofShape roof, IReadOnlyList<Vector2> boundary, float thickness, float overhang, FloorFrame topFrame)
        {
            RoofOutline outline = RoofOutline.FromRoom(boundary).MovedOutward(DistanceToOuterEdge(thickness) + overhang);
            List<RoofSide> sides = outline == null
                ? null
                : RoofPlanner.CreateSides(outline, RoofStyles.FindSlopingSides(outline, RoofStyle.Hip, 0));
            FloorFrame roofFrame = topFrame.AtHeight(topFrame.Origin.y - (overhang * roof.Steepness) - DepthInWall);
            return sides == null
                ? BuildPlan.Refused("The roof does not fit here.")
                : PlanSides(site, roof, roofFrame, sides, new List<PreviewFace>());
        }

        private static bool IsPartOfRoom(StandingWall wall, WalledRoom room, FloorFrame frame)
        {
            Vector2 middle = frame.ToPlan(wall.Middle);
            return Enumerable.Range(0, room.Boundary.Count).Any(i => PolygonMath.DistanceToSegment(
                room.Boundary[i], room.Boundary[(i + 1) % room.Boundary.Count], middle) < SamePlaceTolerance);
        }

        /// <summary>Thin walls disappear inside the roof. Thick stone walls would stick out through it.</summary>
        private static float DistanceToOuterEdge(float thickness)
        {
            return thickness < ThinnestThickWall ? 0f : thickness * 0.5f;
        }

        private static BuildPlan PlanSides(
            BuildingSite site,
            RoofShape roof,
            FloorFrame roomFrame,
            List<RoofSide> sides,
            List<PreviewFace> outlineFaces)
        {
            List<PlannedPiece> pieces = new List<PlannedPiece>();
            List<PreviewFace> faces = new List<PreviewFace>();
            foreach (RoofSide side in sides)
            {
                (FloorFrame frame, List<PlannedTile> allTiles) = PlanWithFewestPieces(side, roof, roomFrame);
                List<PlannedTile> tiles = allTiles
                    .Where(tile => !IsRoofAt(site, ToWorld(tile, frame), frame.Rotation))
                    .ToList();
                pieces.AddRange(tiles.Select(tile => new PlannedPiece(
                    ToWorld(tile, frame), frame.Rotation, tile.IsWhole ? null : tile.PartsRelativeToPosition())
                {
                    Outlines = tile.Parts.ConvertAll(part => part.Polygon.Points.Select(point =>
                        frame.ToWorld(point, RoofSurface.HeightAt(roof, point))).ToList())
                }));
                faces.AddRange(PreviewFaces.ForTiles(tiles, point =>
                    frame.ToWorld(point, RoofSurface.HeightAt(roof, point) + PreviewHeight)));
            }

            if (pieces.Count == 0)
            {
                return BuildPlan.Refused("These walls already have this roof.", outlineFaces);
            }

            return pieces.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value
                ? BuildPlan.Refused(BuildPlan.TooLargeMessage(), outlineFaces)
                : BuildPlan.Ready(FromLowToHigh(pieces), faces);
        }

        /// <summary>The game removes pieces without support at once, so the lower ones must be there first.</summary>
        private static List<PlannedPiece> FromLowToHigh(List<PlannedPiece> pieces) => pieces.OrderBy(piece => piece.Position.y).ToList();

        /// <summary>
        /// With an overhang the sides of a round roof are slightly wider than a piece. One piece in the middle can
        /// then need more pieces in total than a joint in the middle, or the other way around.
        /// </summary>
        private static (FloorFrame Frame, List<PlannedTile> Tiles) PlanWithFewestPieces(RoofSide side, RoofShape roof, FloorFrame roomFrame)
        {
            return new[] { false, true }
                .Select(isMoved => FrameFor(side, roof, roomFrame, isMoved))
                .Select(frame => (Frame: frame, Tiles: PlanSide(side, roof, roomFrame, frame)))
                .OrderBy(plan => plan.Tiles.Count)
                .First();
        }

        private static List<PlannedTile> PlanSide(RoofSide side, RoofShape roof, FloorFrame roomFrame, FloorFrame frame)
        {
            List<ConvexPolygon> areas = side.Areas.ConvertAll(area => new ConvexPolygon(
                area.Points.Select(point => frame.ToPlan(roomFrame.ToWorld(point))).ToList(), area.EdgeKinds));
            FloorPlanner planner = new FloorPlanner(
                roof.Area, BuildingToolsPlugin.Instance.MaximumPieceCount.Value, roof.Uphill * roof.Steepness);
            return planner.CoverAreas(areas, new List<ConvexPolygon>());
        }

        /// <summary>Turns the piece uphill and centres the row of pieces on the wall.</summary>
        private static FloorFrame FrameFor(RoofSide side, RoofShape roof, FloorFrame roomFrame, bool isMovedHalfPiece)
        {
            Vector3 uphill = new Vector3(roof.Uphill.x, 0f, roof.Uphill.y);
            Vector3 inward = new Vector3(side.Inward.x, 0f, side.Inward.y);
            Quaternion rotation = Quaternion.Euler(0f, Vector3.SignedAngle(uphill, inward, Vector3.up), 0f);
            int columnCount = Mathf.CeilToInt((side.Length / roof.Width) - RoundingTolerance);
            float shift = columnCount % 2 == 0 != isMovedHalfPiece ? roof.Width * 0.5f : 0f;
            Vector2 eave = Vector2.Lerp(side.Start, side.End, 0.5f) + (side.Direction * shift);
            return new FloorFrame(roomFrame.ToWorld(eave) - (rotation * roof.LowerEdge), rotation);
        }

        private static Vector3 ToWorld(PlannedTile tile, FloorFrame frame) => frame.ToWorld(tile.Position, tile.Height);

        private static bool IsRoofAt(BuildingSite site, Vector3 position, Quaternion rotation)
        {
            return site.Pieces.Any(piece => Vector3.Distance(piece.transform.position, position) < SamePlaceTolerance
                && Quaternion.Angle(piece.transform.rotation, rotation) < SameDirectionTolerance
                && PieceShapeCatalog.ShapeOf(piece.gameObject).Roof != null);
        }
    }
}
