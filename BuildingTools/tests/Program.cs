using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.Tests
{
    internal static class Program
    {
        private const float JoinDistance = 0.3f;
        private static readonly Rect OneMetreTile = new Rect(-0.5f, -0.5f, 1f, 1f);
        private static readonly Rect TwoMetreTile = new Rect(-1f, -1f, 2f, 2f);
        private static readonly object ResultLock = new object();
        private static int _failureCount;
        private static int _unprotectedPoleCount;

        private static int Main(string[] arguments)
        {
            System.IO.Directory.CreateDirectory(arguments[0]);
            List<WallSegment> circle = RegularPolygon(10, 2f, new Vector2(0.37f, 0.21f), 0.13f);
            CheckFill("circle of 10 walls, 1x1", circle, Vector2.zero, OneMetreTile, 30.777f, arguments[0]);
            CheckFill("circle of 10 walls, 2x2", circle, Vector2.zero, TwoMetreTile, 30.777f, arguments[0]);
            CheckFill("circle of 16 walls, 1x1", RegularPolygon(16, 2f, new Vector2(3f, 1f), 0.4f), new Vector2(3f, 1f), OneMetreTile, 80.437f, arguments[0]);
            CheckFill("square 4x4 on the grid", Loop((-.5f, -.5f), (3.5f, -.5f), (3.5f, 3.5f), (-.5f, 3.5f)), Vector2.one, OneMetreTile, 16f, arguments[0]);
            CheckFill("L shape turned 30 degrees", Turned(Loop((0, 0), (6, 0), (6, 2), (2, 2), (2, 6), (0, 6)), 30f), new Vector2(0.5f, 1.2f), OneMetreTile, 20f, arguments[0]);
            CheckFill("walls of 2 m with T wall", Loop((0, 0), (8, 0), (8, 4), (0, 4)).Append(new WallSegment(new Vector2(3, 0), new Vector2(3, 4))).ToList(), Vector2.one, OneMetreTile, 12f, arguments[0]);
            CheckFill("loose wall inside", Loop((0, 0), (4, 0), (4, 4), (0, 4)).Append(new WallSegment(new Vector2(2, 0), new Vector2(2, 2))).ToList(), Vector2.one, OneMetreTile, 16f, arguments[0]);
            CheckFill("room within a room", Loop((0, 0), (8, 0), (8, 8), (0, 8)).Concat(Loop((3, 3), (5, 3), (5, 5), (3, 5))).ToList(), Vector2.one, OneMetreTile, 60f, arguments[0]);
            CheckFill("small gaps between walls", WithGaps(circle, 0.1f), Vector2.zero, OneMetreTile, 30.777f, arguments[0], 1f);
            CheckExistingFloors(circle, arguments[0]);
            CheckOpenCircle(circle);
            CheckTooLarge();
            CheckRandomRooms();
            CheckMeshCutting(circle);
            CheckSerializer(circle);
            CheckOldSavedShape();
            CheckRoundRoofs();
            CheckRoofs(circle, arguments[0]);
            CheckWallCourses(circle, arguments[0]);
            CheckThickCorners();
            CheckFloorSwap(circle, arguments[0]);
            CheckConnectedSurfaces();
            CheckWallSwap();
            CheckGables(arguments[0]);
            CheckSupportSpots();
            CheckStability();
            CheckDrawnRectangle();
            CheckEvenRooms(arguments[0]);
            CheckHiddenFaces();
            CheckPavedGround();
            CheckMoveDirections();
            CheckGridSnapping();
            CheckChimney();
            CheckSelectionVolume();
            CheckCopyCorners();
            CheckCapTexture();
            CheckSlopedBrush();
            CheckBrushShapes();
            CheckHoleForDoor();
            CheckCutViews();
            CheckDoorGaps(arguments[0]);
            CheckTurnedBoxes();
            CheckTurnedWalls();
            CheckFillUpToWalls();
            CheckRaisingWithSmallSquares();
            CheckHolesInFloor(arguments[0]);
            CheckRandomHoles();
            Console.WriteLine(_failureCount == 0 ? "ALL PASSED" : _failureCount + " FAILED");
            return _failureCount;
        }

        private static void CheckFill(string name, List<WallSegment> walls, Vector2 aim, Rect tile, float expectedArea, string outputFolder, float tolerance = 0.05f)
        {
            WalledRoom room = RoomFinder.FindRoomAround(walls, new[] { aim }, JoinDistance);
            FloorPlan plan = new FloorPlanner(tile, 200).Plan(room, new List<ConvexPolygon>());
            Expect(name + ": ready", plan.Status == FloorPlanStatus.Ready);
            Expect($"{name}: area {plan.Tiles.Sum(t => t.Area):F3} of {expectedArea}", Mathf.Abs(plan.Tiles.Sum(t => t.Area) - expectedArea) < tolerance);
            Expect(name + ": no overlap", !HasOverlap(plan));
            Console.WriteLine($"     {plan.Tiles.Count} tiles, {plan.Tiles.Count(t => t.IsWhole)} whole");
            Draw(System.IO.Path.Combine(outputFolder, name.Replace(' ', '_').Replace(",", "") + ".png"), walls, plan, new List<ConvexPolygon>());
        }

        private static void CheckExistingFloors(List<WallSegment> circle, string outputFolder)
        {
            WalledRoom room = RoomFinder.FindRoomAround(circle, new[] { Vector2.zero }, JoinDistance);
            List<ConvexPolygon> existing = new List<ConvexPolygon>
            {
                Square(new Vector2(-1f, 0f), 1f, 0f), Square(new Vector2(1.3f, 1.4f), 2f, 25f), Square(new Vector2(1.9f, 0.2f), 1f, 50f)
            };
            FloorPlan plan = new FloorPlanner(OneMetreTile, 200).Plan(room, existing);
            bool touchesExisting = plan.Tiles.SelectMany(t => t.Parts).Any(part => existing.Any(floor => (part.Polygon.IntersectedWith(floor)?.Area ?? 0f) > 0.001f));
            Expect("existing floors: not overlapped", plan.Status == FloorPlanStatus.Ready && !touchesExisting && !HasOverlap(plan));
            Draw(System.IO.Path.Combine(outputFolder, "existing_floors.png"), circle, plan, existing);

            List<ConvexPolygon> filled = plan.Tiles.SelectMany(t => t.Parts).Select(part => part.Polygon).Concat(existing).ToList();
            FloorPlan second = new FloorPlanner(OneMetreTile, 200).Plan(room, filled);
            Expect($"second fill finds nothing to do ({second.Status}, {second.Tiles.Sum(t => t.Area):F4})", second.Status == FloorPlanStatus.AlreadyCovered);
        }

        /// <summary>A house of 6 x 6 m with floors of 2 x 2 m, seen from a held piece that is not lined up with it.</summary>
        private static void CheckHolesInFloor(string outputFolder)
        {
            List<Vector2> grid = (from x in new[] { 1f, 3f, 5f } from y in new[] { 1f, 3f, 5f } select new Vector2(x, y)).ToList();
            Vector2[] holes = new[] { new Vector2(1f, 5f), new Vector2(5f, 3f) };
            List<ConvexPolygon> floors = grid.Except(holes).Select(place => Square(place, 2f, 0f)).ToList();
            foreach (float angle in new[] { 0f, 22.5f, 90f, 200f })
            {
                FittedFloor plan = PlanHouse(6f, floors, floors, TwoMetreTile, angle);
                Expect($"two holes of 2x2, turned {angle}: {CountOf(plan)} pieces", CountOf(plan) == 2 && TilesOf(plan).All(tile => tile.IsWhole));
                Expect($"two holes of 2x2, turned {angle}: closest quarter turn", plan.Groups.All(group => group.Grid.Right.x > 0.7f));
            }

            FittedFloor smallPieces = PlanHouse(6f, floors, floors, OneMetreTile, 22.5f);
            Expect($"two holes of 2x2 with 1x1: {CountOf(smallPieces)} pieces", CountOf(smallPieces) == 8 && TilesOf(smallPieces).All(tile => tile.IsWhole));

            // The holes are half a piece apart from each other, so one grid cannot fit both.
            List<ConvexPolygon> shifted = new List<ConvexPolygon>
            {
                Square(new Vector2(1f, 1f), 2f, 0f), Square(new Vector2(1f, 3f), 2f, 0f), Square(new Vector2(3f, 1f), 2f, 0f), Square(new Vector2(5f, 5f), 2f, 0f),
                Square(new Vector2(3f, 4f), 2f, 0f), Square(new Vector2(2.5f, 5.5f), 1f, 0f), Square(new Vector2(3.5f, 5.5f), 1f, 0f), Square(new Vector2(2.5f, 2.5f), 1f, 0f),
                Square(new Vector2(3.5f, 2.5f), 1f, 0f), Square(new Vector2(4.5f, 0.5f), 1f, 0f), Square(new Vector2(5.5f, 0.5f), 1f, 0f), Square(new Vector2(4.5f, 3.5f), 1f, 0f), Square(new Vector2(5.5f, 3.5f), 1f, 0f)
            };
            FittedFloor differentGrids = PlanHouse(6f, shifted, shifted, TwoMetreTile, 10f);
            Expect($"holes on different grids: {CountOf(differentGrids)} pieces", CountOf(differentGrids) == 2 && TilesOf(differentGrids).All(tile => tile.IsWhole));

            FittedFloor thinHouse = PlanHouse(5.92f, floors, floors, TwoMetreTile, 22.5f);
            Expect($"walls 8 cm off the grid: {CountOf(thinHouse)} pieces", CountOf(thinHouse) == 2 && TilesOf(thinHouse).All(tile => tile.IsWhole));

            List<ConvexPolygon> withTrapdoor = floors.Append(Square(new Vector2(0.5f, 5.5f), 1f, 0f)).ToList();
            FittedFloor aroundTrapdoor = PlanHouse(6f, withTrapdoor, withTrapdoor, TwoMetreTile, 22.5f);
            Expect($"trapdoor stays free: {TilesOf(aroundTrapdoor).Sum(tile => tile.Area):F2} of 7.00", Mathf.Abs(TilesOf(aroundTrapdoor).Sum(tile => tile.Area) - 7f) < 0.02f);
            Expect($"around a trapdoor: {CountOf(aroundTrapdoor)} pieces", CountOf(aroundTrapdoor) == 2);
            List<ConvexPolygon> filled = withTrapdoor.Concat(holes.Select(hole => Square(hole, 2f, 0f))).ToList();
            Expect("holes are filled only once", PlanHouse(6f, filled, filled, TwoMetreTile, 22.5f).Status == FloorPlanStatus.AlreadyCovered);
        }

        private static FittedFloor PlanHouse(float size, List<ConvexPolygon> blocked, List<ConvexPolygon> outlines, Rect tile, float heldAngle)
        {
            ConvexPolygon ToHeld(ConvexPolygon polygon) => new ConvexPolygon(polygon.Points.Select(point => TurnedPoint(point - new Vector2(2.63f, 3.41f), heldAngle)).ToList(), polygon.EdgeKinds);
            List<WallSegment> walls = Loop((0, 0), (size, 0), (size, size), (0, size))
                .ConvertAll(wall => new WallSegment(TurnedPoint(wall.Start - new Vector2(2.63f, 3.41f), heldAngle), TurnedPoint(wall.End - new Vector2(2.63f, 3.41f), heldAngle)));
            WalledRoom room = RoomFinder.FindRoomAround(walls, new[] { Vector2.zero }, JoinDistance);
            return new FloorFitter(tile, 200).Plan(room, blocked.ConvertAll(ToHeld), outlines.ConvertAll(ToHeld));
        }

        private static Vector2 TurnedPoint(Vector2 point, float degrees)
        {
            float angle = degrees * Mathf.PI / 180f;
            return new Vector2((point.x * Mathf.Cos(angle)) - (point.y * Mathf.Sin(angle)), (point.x * Mathf.Sin(angle)) + (point.y * Mathf.Cos(angle)));
        }

        private static IEnumerable<PlannedTile> TilesOf(FittedFloor plan) => plan.Groups.SelectMany(group => group.Tiles);

        private static int CountOf(FittedFloor plan) => TilesOf(plan).Count();

        private static List<ConvexPolygon> PolygonsInPlan(FittedFloor plan)
        {
            return plan.Groups.SelectMany(group => group.Tiles.SelectMany(tile => tile.Parts)
                .Select(part => new ConvexPolygon(part.Polygon.Points.Select(group.Grid.ToPlan).ToList(), part.Polygon.EdgeKinds))).ToList();
        }

        /// <summary>Without holes of their own, one piece could be spread over two holes that do not touch each other.</summary>
        private static int LoosePartsOf(PlannedTile tile)
        {
            List<ConvexPolygon> remaining = tile.Parts.ConvertAll(part => part.Polygon);
            int count = 0;
            while (remaining.Count > 0)
            {
                List<ConvexPolygon> connected = new List<ConvexPolygon> { remaining[0] };
                for (int i = 0; i < connected.Count; i++)
                {
                    connected.AddRange(remaining.Where(other => !connected.Contains(other) && FloorPlanner.SharedSideLength(connected[i], other) > 0.05f).ToList());
                }

                remaining.RemoveAll(connected.Contains);
                count++;
            }

            return count;
        }

        private static void CheckRandomHoles()
        {
            System.Random random = new System.Random(11);
            int wrongCount = 0;
            int worseCount = 0;
            for (int i = 0; i < 200; i++)
            {
                List<WallSegment> walls = RegularPolygon(random.Next(4, 14), 2f, Vector2.zero, (float)random.NextDouble());
                WalledRoom room = RoomFinder.FindRoomAround(walls, new[] { Vector2.zero }, JoinDistance);
                List<ConvexPolygon> floors = Enumerable.Range(0, random.Next(1, 6))
                    .Select(_ => Square(new Vector2(random.Next(-2, 3), random.Next(-2, 3)) * 0.75f, 1f, random.Next(3) * 30f)).ToList();
                FittedFloor plan = new FloorFitter(TwoMetreTile, 200).Plan(room, floors, floors);
                FloorPlan heldOnly = new FloorPlanner(TwoMetreTile, 200).Plan(room, floors);
                List<ConvexPolygon> built = PolygonsInPlan(plan);
                float overlap = built.Sum(part => floors.Sum(floor => part.IntersectedWith(floor)?.Area ?? 0f));
                float expected = heldOnly.Tiles.Sum(tile => tile.Area);
                bool isRight = plan.Status == heldOnly.Status && overlap < 0.05f && Mathf.Abs(built.Sum(part => part.Area) - expected) < 0.05f + (0.12f * CountOf(plan));
                wrongCount += isRight ? 0 : 1;
                worseCount += CountOf(plan) > heldOnly.Tiles.Sum(LoosePartsOf) ? 1 : 0;
            }

            Expect($"200 random rooms with floors, {wrongCount} wrong", wrongCount == 0);
            Expect($"200 random rooms with floors, {worseCount} with more pieces than on the grid of the held piece", worseCount == 0);
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            List<ConvexPolygon> large = (from x in Enumerable.Range(0, 10) from y in Enumerable.Range(0, 10) where (x + y) % 3 != 0 select Square(new Vector2(1f + (2f * x), 1f + (2f * y)), 2f, 0f)).ToList();
            FittedFloor many = PlanHouse(20f, large, large, TwoMetreTile, 22.5f);
            Console.WriteLine($"     hall of 20 x 20 m with 34 holes: {CountOf(many)} pieces, {watch.ElapsedMilliseconds} ms");
            Expect("hall with many holes: whole pieces only", CountOf(many) == 34 && TilesOf(many).All(tile => tile.IsWhole));
        }

        private static void CheckOpenCircle(List<WallSegment> circle)
        {
            WalledRoom room = RoomFinder.FindRoomAround(circle.Skip(1).ToList(), new[] { Vector2.zero }, JoinDistance);
            Expect("circle with a missing wall is no room", room == null);
            Expect("aiming outside is no room", RoomFinder.FindRoomAround(circle, new[] { new Vector2(9, 9) }, JoinDistance) == null);
        }

        private static void CheckTooLarge()
        {
            WalledRoom room = RoomFinder.FindRoomAround(Loop((0, 0), (40, 0), (40, 40), (0, 40)), new[] { Vector2.one }, JoinDistance);
            Expect("large room refused", new FloorPlanner(OneMetreTile, 200).Plan(room, new List<ConvexPolygon>()).Status == FloorPlanStatus.TooLarge);
        }

        private static void CheckRandomRooms()
        {
            System.Random random = new System.Random(4);
            int wrongCount = 0;
            for (int i = 0; i < 400; i++)
            {
                int cornerCount = random.Next(3, 24);
                List<Vector2> corners = Enumerable.Range(0, cornerCount).Select(c =>
                {
                    float angle = (c + (0.6f * (float)random.NextDouble())) * 2f * Mathf.PI / cornerCount;
                    return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (3f + (4f * (float)random.NextDouble()));
                }).ToList();
                List<WallSegment> walls = corners.Select((corner, c) => new WallSegment(corner, corners[(c + 1) % cornerCount])).ToList();
                WalledRoom room = RoomFinder.FindRoomAround(walls, new[] { new Vector2(0.01f, 0.02f) }, 0.05f);
                FloorPlan plan = new FloorPlanner(OneMetreTile, 400).Plan(room, new List<ConvexPolygon>());
                bool isExpectedEmpty = !PolygonMath.Contains(corners, new Vector2(0.01f, 0.02f));
                float area = plan.Tiles.Sum(t => t.Area);
                bool isRight = isExpectedEmpty || (Mathf.Abs(area - PolygonMath.SignedArea(room.Boundary)) < 0.05f && !HasOverlap(plan));
                wrongCount += isRight ? 0 : 1;
            }

            Expect($"400 random rooms, {wrongCount} wrong", wrongCount == 0);
        }

        private static void CheckMeshCutting(List<WallSegment> circle)
        {
            WalledRoom room = RoomFinder.FindRoomAround(circle, new[] { Vector2.zero }, JoinDistance);
            FloorPlan plan = new FloorPlanner(OneMetreTile, 200).Plan(room, new List<ConvexPolygon>());
            MeshData box = Box(0.5f, 0.1f);
            float topArea = 0f;
            float volume = 0f;
            foreach (PlannedTile tile in plan.Tiles)
            {
                MeshData cut = MeshCutter.Cut(box, tile.PartsRelativeToPosition());
                topArea += UpwardArea(cut);
                volume += Volume(cut);
            }

            Expect($"cut models: top surface {topArea:F3} of 30.777", Mathf.Abs(topArea - 30.777f) < 0.05f);
            Expect($"cut models: closed on all sides, volume {volume:F3} of 6.155", Mathf.Abs(volume - 6.155f) < 0.05f);
        }

        private static void CheckSerializer(List<WallSegment> circle)
        {
            WalledRoom room = RoomFinder.FindRoomAround(circle, new[] { Vector2.zero }, JoinDistance);
            PlannedTile tile = new FloorPlanner(OneMetreTile, 200).Plan(room, new List<ConvexPolygon>()).Tiles.First(t => !t.IsWhole);
            List<TilePart> parts = tile.PartsRelativeToPosition().ToList();
            byte[] data = FloorShapeSerializer.Serialize(parts);
            List<TilePart> loaded = FloorShapeSerializer.Deserialize(data, out _);
            bool isSame = loaded.Count == parts.Count && loaded.Zip(parts, (l, p) => l.ModelOffset == p.ModelOffset && l.Polygon.Points.SequenceEqual(p.Polygon.Points) && l.Polygon.EdgeKinds.SequenceEqual(p.Polygon.EdgeKinds)).All(same => same);
            Expect($"saved shape loads the same ({data.Length} bytes)", isSame);
            Expect("damaged data is refused", FloorShapeSerializer.Deserialize(data.Take(20).ToArray(), out _) == null);
            const int PlaceOfFirstPointCount = 15;
            byte[] impossible = data.ToArray();
            impossible[PlaceOfFirstPointCount] = 200;
            Expect("an impossible number of corners is refused", FloorShapeSerializer.Deserialize(impossible, out _) == null);
        }

        private static void CheckOldSavedShape()
        {
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream())
            using (System.IO.BinaryWriter writer = new System.IO.BinaryWriter(stream))
            {
                writer.Write((byte)1);
                writer.Write((ushort)1);
                writer.Write(0.25f);
                writer.Write(-0.5f);
                writer.Write((byte)3);
                foreach (Vector2 point in new[] { Vector2.zero, Vector2.right, Vector2.one })
                {
                    writer.Write(point.x);
                    writer.Write(point.y);
                    writer.Write((byte)2);
                }

                List<TilePart> parts = FloorShapeSerializer.Deserialize(stream.ToArray(), out _);
                Expect("floors saved by version 0.1.0 still load", parts != null && parts[0].Polygon.Points[2] == Vector2.one && parts[0].ModelOffset == new Vector2(0.25f, -0.5f));
            }
        }

        private static void CheckRoofs(List<WallSegment> circle, string outputFolder)
        {
            List<WallSegment> lShape = Loop((0, 0), (6, 0), (6, 2), (2, 2), (2, 6), (0, 6));
            List<WallSegment> uShape = Loop((0, 0), (12, 0), (12, 8), (8, 8), (8, 4), (4, 4), (4, 9), (0, 9));
            List<WallSegment> tShape = Loop((4, 0), (8, 0), (8, 6), (12, 6), (12, 10), (0, 10), (0, 6), (4, 6));
            List<WallSegment> plus = Loop((4, 0), (8, 0), (8, 4), (12, 4), (12, 8), (8, 8), (8, 12), (4, 12), (4, 8), (0, 8), (0, 4), (4, 4));
            CheckRoof("roof of circle", circle, Vector2.zero, 30.777f, 10, outputFolder);
            CheckRoof("roof of 6x4 rectangle", Loop((0, 0), (6, 0), (6, 4), (0, 4)), Vector2.one, 24f, 4, outputFolder);
            CheckRoof("roof of 7x5 rectangle turned", Turned(Loop((0, 0), (7, 0), (7, 5), (0, 5)), 20f), new Vector2(1f, 2f), 35f, 4, outputFolder);
            CheckRoof("roof of large circle", RegularPolygon(16, 2f, Vector2.zero, 0f), Vector2.zero, 80.437f, 16, outputFolder);
            CheckRoof("roof of L", lShape, Vector2.one, 20f, 6, outputFolder);
            CheckRoof("roof of L turned", Turned(lShape, 33f), new Vector2(0.4f, 1.2f), 20f, 6, outputFolder);
            CheckRoof("roof of U", uShape, Vector2.one, 84f, 8, outputFolder);
            CheckRoof("roof of T", tShape, new Vector2(5f, 1f), 72f, 8, outputFolder);
            CheckRoof("roof of plus", plus, new Vector2(5f, 1f), 80f, 12, outputFolder);
            CheckRoof("gable on rectangle", Loop((0, 0), (8, 0), (8, 6), (0, 6)), Vector2.one, 48f, 2, outputFolder, RoofStyle.Gable);
            CheckRoof("gable on rectangle other way", Loop((0, 0), (8, 0), (8, 6), (0, 6)), Vector2.one, 48f, 2, outputFolder, RoofStyle.Gable, 1);
            CheckRoof("gable on L", lShape, Vector2.one, 20f, 4, outputFolder, RoofStyle.Gable);
            CheckRoof("gable on T", tShape, new Vector2(5f, 1f), 72f, 5, outputFolder, RoofStyle.Gable);
            CheckRoof("shed on rectangle", Loop((0, 0), (8, 0), (8, 6), (0, 6)), Vector2.one, 48f, 1, outputFolder, RoofStyle.Shed);
            CheckRoof("shed on L", lShape, Vector2.one, 20f, 1, outputFolder, RoofStyle.Shed, 1);
            RoofOutline round = OutlineOf(circle, Vector2.zero);
            Expect("no gable on a circle", RoofStyles.FindSlopingSides(round, RoofStyle.Gable, 0) == null);
            float corner = Vector2.Distance(round.MovedOutward(0.9f).Corners[0], new Vector2(0.37f, 0.21f)) * Mathf.Cos(Mathf.PI / 10f);
            Expect("overhang moves every side outward", Mathf.Abs(corner - 3.0777f - 0.9f) < 0.001f);
            CheckRandomRoofs();
        }

        private static RoofOutline OutlineOf(List<WallSegment> walls, Vector2 aim)
        {
            return RoofOutline.FromRoom(RoomFinder.FindRoomAround(walls, new[] { aim }, JoinDistance).Boundary);
        }

        /// <summary>Random houses made of blocks: complete, and never a step in the height.</summary>
        private static void CheckRandomRoofs()
        {
            System.Random random = new System.Random(5);
            int refused = 0;
            int wrong = 0;
            int checkedCount = 0;
            for (int round = 0; round < 300; round++)
            {
                List<Vector2> corners = RandomHouse(random, round % 3 == 0);
                RoofOutline outline = RoofOutline.FromRoom(corners);
                foreach (RoofStyle style in new[] { RoofStyle.Hip, RoofStyle.Gable, RoofStyle.Shed })
                {
                    List<int> slopingSides = RoofStyles.FindSlopingSides(outline, style, round);
                    if (slopingSides != null)
                    {
                        checkedCount++;
                        List<RoofSide> sides = RoofPlanner.CreateSides(outline, slopingSides);
                        refused += sides == null ? 1 : 0;
                        bool isWrong = sides != null && LargestStep(outline, sides, random) > 0.03f;
                        wrong += isWrong ? 1 : 0;
                        if (isWrong || sides == null)
                        {
                            Console.WriteLine($"     house {round} {style}: {(sides == null ? "refused" : "step")} {string.Join(" ", outline.Corners.Select(c => $"({c.x:F1};{c.y:F1})"))}");
                        }
                    }
                }
            }

            Expect($"{checkedCount} random roofs: {refused} refused, {wrong} with a step", wrong == 0 && refused < checkedCount / 50);
        }

        /// <summary>A block with wings of different length on one side, sometimes with a slanted end.</summary>
        private static List<Vector2> RandomHouse(System.Random random, bool isSlanted)
        {
            List<Vector2> corners = new List<Vector2> { new Vector2(0f, 0f) };
            float x = 0f;
            int columns = random.Next(2, 6);
            List<float> heights = Enumerable.Range(0, columns).Select(_ => 2f + (random.Next(0, 9))).ToList();
            List<float> widths = Enumerable.Range(0, columns).Select(_ => 1f + random.Next(1, 5)).ToList();
            corners.Add(new Vector2(widths.Sum(), 0f));
            x = widths.Sum();
            for (int i = columns - 1; i >= 0; i--)
            {
                float slant = isSlanted ? (float)random.NextDouble() * 0.9f : 0f;
                corners.Add(new Vector2(x, heights[i] + slant));
                x -= widths[i];
                corners.Add(new Vector2(x, heights[i]));
            }

            return corners.Where((c, i) => Vector2.Distance(c, corners[(i + 1) % corners.Count]) > 0.05f).ToList();
        }

        private static float LargestStep(RoofOutline outline, List<RoofSide> sides, System.Random random)
        {
            const float StepLength = 0.01f;
            float largest = 0f;
            for (int i = 0; i < 1500; i++)
            {
                Vector2 point = new Vector2((float)random.NextDouble() * 25f, (float)random.NextDouble() * 12f);
                float angle = (float)random.NextDouble() * 6.28f;
                Vector2 next = point + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * StepLength);
                float? height = HeightAt(sides, point);
                float? nextHeight = HeightAt(sides, next);
                if (height.HasValue && nextHeight.HasValue)
                {
                    largest = Mathf.Max(largest, Mathf.Abs(height.Value - nextHeight.Value));
                }
                else if (!height.HasValue && PolygonMath.Contains(outline.Corners, point))
                {
                    largest = Mathf.Max(largest, IsNearBoundary(outline, point) ? 0f : 9f);
                }
            }

            return largest;
        }

        private static bool IsNearBoundary(RoofOutline outline, Vector2 point)
        {
            return Enumerable.Range(0, outline.Count).Any(i => PolygonMath.DistanceToSegment(outline.StartOf(i), outline.EndOf(i), point) < 0.02f);
        }

        private static float? HeightAt(List<RoofSide> sides, Vector2 point)
        {
            RoofSide side = sides.Find(s => s.Areas.Exists(a => PolygonMath.Contains(a.Points, point)));
            return side == null ? (float?)null : Vector2.Dot(point - side.Start, side.Inward);
        }

        private static void CheckRoof(string name, List<WallSegment> walls, Vector2 aim, float expectedArea, int expectedSides, string outputFolder, RoofStyle style = RoofStyle.Hip, int direction = 0)
        {
            WalledRoom room = RoomFinder.FindRoomAround(walls, new[] { aim }, JoinDistance);
            RoofOutline outline = RoofOutline.FromRoom(room.Boundary);
            List<RoofSide> sides = RoofPlanner.CreateSides(outline, RoofStyles.FindSlopingSides(outline, style, direction));
            if (sides == null)
            {
                Expect($"{name}: possible", false);
                return;
            }

            Expect($"{name}: {sides.Count} sides, step {LargestStep(outline, sides, new System.Random(1)):F3}", sides.Count == expectedSides && LargestStep(outline, sides, new System.Random(1)) < 0.03f);
            Vector2 slope = new Vector2(0f, 1f);
            List<PlannedTile> allTiles = new List<PlannedTile>();
            float surface = 0f;
            float lowest = float.MaxValue;
            float highestGap = 0f;
            MeshData slab = SlopedSheet();
            foreach (RoofSide side in sides)
            {
                float shift = Mathf.CeilToInt((side.Length / 2f) - 0.02f) % 2 == 0 ? 1f : 0f;
                Vector2 origin = Vector2.Lerp(side.Start, side.End, 0.5f) + (side.Direction * shift);
                Vector2 ToSide(Vector2 p) => new Vector2(Vector2.Dot(p - origin, side.Direction), Vector2.Dot(p - origin, side.Inward));
                Vector2 ToRoom(Vector2 p) => origin + (side.Direction * p.x) + (side.Inward * p.y);
                List<ConvexPolygon> areas = side.Areas.ConvertAll(area => new ConvexPolygon(area.Points.Select(ToSide).ToList(), area.EdgeKinds));
                List<PlannedTile> tiles = new FloorPlanner(new Rect(-1f, 0f, 2f, 2f), 200, slope).CoverAreas(areas, new List<ConvexPolygon>());
                foreach (PlannedTile tile in tiles)
                {
                    MeshData cut = MeshCutter.Cut(slab, tile.PartsRelativeToPosition());
                    surface += UpwardArea(cut, 0.6f) * Mathf.Cos(Mathf.PI / 4f);
                    foreach (MeshVertex vertex in cut.Vertices)
                    {
                        float height = vertex.PiecePosition.y + tile.Height;
                        highestGap = Mathf.Max(highestGap, Mathf.Abs(height - (vertex.PiecePosition.z + tile.Position.y)));
                        lowest = Mathf.Min(lowest, height);
                    }
                }

                allTiles.AddRange(tiles.Select(tile => new PlannedTile(tile.Parts.Select(part => new TilePart(new ConvexPolygon(part.Polygon.Points.Select(ToRoom).ToList(), part.Polygon.EdgeKinds), part.ModelOffset)), tile.IsWhole, Vector2.zero)));
            }

            FloorPlan plan = new FloorPlan(FloorPlanStatus.Ready, allTiles, room);
            Expect($"{name}: covers {surface:F3} of {expectedArea}", Mathf.Abs(surface - expectedArea) < 0.08f);
            Expect($"{name}: one smooth slope (off by {highestGap:F4}), no overlap", highestGap < 0.002f && lowest > -0.002f && !HasOverlap(plan));
            Console.WriteLine($"     {allTiles.Count} pieces, {allTiles.Count(t => t.IsWhole)} whole");
            Draw(System.IO.Path.Combine(outputFolder, name.Replace(' ', '_') + ".png"), walls, plan, new List<ConvexPolygon>());
        }

        private static MeshData SlopedSheet()
        {
            MeshData mesh = new MeshData();
            mesh.Submeshes.Add(new List<int> { 0, 2, 1, 0, 3, 2 });
            foreach (Vector3 position in new[] { new Vector3(-1, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 2, 2), new Vector3(-1, 2, 2) })
            {
                mesh.Vertices.Add(new MeshVertex { Position = position, PiecePosition = position });
            }

            return mesh;
        }

        private static void CheckWallCourses(List<WallSegment> circle, string outputFolder)
        {
            List<Vector2> round = RoomFinder.FindRoomAround(circle, new[] { Vector2.zero }, JoinDistance).Boundary.ToList();
            List<CoursePiece> same = WallCoursePlanner.Plan(round, new CourseSettings { PieceLength = 2f, CornerThickness = 1f });
            List<CoursePiece> turned = WallCoursePlanner.Plan(round, new CourseSettings { PieceLength = 2f, CornerThickness = 1f, Shift = 1f });
            Vector2 centre = new Vector2(0.37f, 0.21f);
            Expect($"row on circle: {same.Count} whole pieces", same.Count == 10 && same.All(p => Mathf.Abs(p.Length - 2f) < 0.001f));
            Expect("row on circle: stands exactly on the wall below", same.All(p => circle.Any(w => Vector2.Distance(p.Centre, (w.Start + w.End) * 0.5f) < 0.01f)));
            Expect("turned row: whole pieces at the same distance from the centre", turned.Count == 10 && turned.All(p => Mathf.Abs(Vector2.Distance(p.Centre, centre) - 3.0777f) < 0.01f));
            Expect("turned row: middle of each piece above a joint", turned.All(p => circle.Any(w => Vector2.Angle(p.Centre - centre, w.Start - centre) < 0.5f)));
            DrawCourse(outputFolder, "row_on_circle_turned", circle, turned, 1f);

            List<WallSegment> square = Loop((0, 0), (8, 0), (8, 6), (0, 6));
            List<Vector2> corners = RoomFinder.FindRoomAround(square, new[] { Vector2.one }, JoinDistance).Boundary.ToList();
            foreach (bool isSwapped in new[] { false, true })
            {
                List<CoursePiece> row = WallCoursePlanner.Plan(corners, new CourseSettings { PieceLength = 2f, CornerThickness = 1f, IsCornerSwapped = isSwapped });
                Expect($"stone row on 8x6, corners swapped {isSwapped}: {row.Count} pieces, no overlap", Mathf.Abs(row.Sum(p => p.Length) - 28f) < 0.01f && !CourseOverlaps(row, 1f));
                DrawCourse(outputFolder, "stone_row_on_rectangle_" + isSwapped, square, row, 1f);
            }

            List<CoursePiece> half = WallCoursePlanner.Plan(corners, new CourseSettings { PieceLength = 2f, Shift = 1f });
            Expect($"thin row shifted by half: {half.Count} pieces, {half.Count(p => p.Length < 1.5f)} cut", Mathf.Abs(half.Sum(p => p.Length) - 28f) < 0.01f && half.Count(p => Mathf.Abs(p.Length - 1f) < 0.01f) == 8);
            List<Vector2> shiftedRow = RoomFinder.FindRoomAround(
                Loop((0, 0), (1, 0), (3, 0), (5, 0), (7, 0), (8, 0), (8, 1), (8, 3), (8, 5), (8, 6), (7, 6), (5, 6), (3, 6), (1, 6), (0, 6), (0, 5), (0, 3), (0, 1)), new[] { Vector2.one }, JoinDistance).Boundary.ToList();
            List<CoursePiece> onShifted = WallCoursePlanner.Plan(shiftedRow, new CourseSettings { PieceLength = 2f });
            Expect($"thin row on a shifted row: {onShifted.Count(p => p.Length < 1.99f)} cut", onShifted.Count == 14 && onShifted.All(p => p.Length > 1.99f));
            foreach (float shift in new[] { 0.1f, 0.5f, 1.3f, 1.9f })
            {
                List<CoursePiece> row = WallCoursePlanner.Plan(corners, new CourseSettings { PieceLength = 2f, CornerThickness = 1f, Shift = shift });
                Expect($"stone row shifted {shift}: complete, no splinters", Mathf.Abs(row.Sum(p => p.Length) - 28f) < 0.01f && row.All(p => p.Length > 0.45f && p.Length < 2.02f) && !CourseOverlaps(row, 1f));
            }
        }

        private static void CheckEvenRooms(string outputFolder)
        {
            foreach (EvenSides sides in new[] { EvenSides.None, EvenSides.Width, EvenSides.Depth, EvenSides.Both })
            {
                DrawnRectangle rectangle = DrawnRectangle.FromCorner(new Vector2(-1f, 1f), new Vector2Int(6, 5));
                List<Vector2> corners = rectangle.Corners(2f, DrawnRectangle.ExtraFor(sides, 1f));
                Expect($"even {sides}: the first corner stays", corners.Contains(Vector2.zero));
                foreach (float degrees in new[] { 0f, 22.5f, 90f, 180f, 270f })
                {
                    float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
                    float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
                    List<Vector2> turned = corners.ConvertAll(corner => new Vector2((corner.x * cos) - (corner.y * sin), (corner.x * sin) + (corner.y * cos)));
                    CheckEvenRoom($"even {sides}, turned {degrees}", turned);
                }

                List<WallSegment> outline = Enumerable.Range(0, 4).Select(i => new WallSegment(corners[i], corners[(i + 1) % 4], 0.5f)).ToList();
                DrawCourse(outputFolder, "even_room_" + sides, outline, WallCoursePlanner.Plan(corners, new CourseSettings { PieceLength = 2f, CornerThickness = 1f }), 1f);
            }
        }

        private static void CheckEvenRoom(string name, List<Vector2> corners)
        {
            List<CoursePiece> RowFrom(int start, bool isSwapped) => WallCoursePlanner.Plan(
                corners.Skip(start).Concat(corners.Take(start)).ToList(),
                new CourseSettings { PieceLength = 2f, CornerThickness = 1f, IsCornerSwapped = isSwapped });
            List<CoursePiece> row = RowFrom(0, false);
            List<CoursePiece> next = RowFrom(0, true);
            float outline = Enumerable.Range(0, corners.Count).Sum(i => Vector2.Distance(corners[i], corners[(i + 1) % corners.Count]));
            foreach (List<CoursePiece> planned in new[] { row, next })
            {
                Expect($"{name}: whole stones only", planned.All(piece => Mathf.Abs(piece.Length - 2f) < 0.01f));
                Expect($"{name}: closed without overlap", Mathf.Abs(planned.Sum(piece => piece.Length) - outline) < 0.05f && !CourseOverlaps(planned, 1f));
            }

            bool IsSamePlace(CoursePiece first, CoursePiece second) => Vector2.Distance(first.Centre, second.Centre) < 0.1f;
            Expect($"{name}: the next row has other joints", !next.Any(piece => row.Any(below => IsSamePlace(piece, below))));
            Expect($"{name}: the same row from every corner", Enumerable.Range(1, 3)
                .All(start => RowFrom(start, false).All(piece => row.Any(other => IsSamePlace(piece, other)))));
        }

        private static void CheckMoveDirections()
        {
            Vector3 LookAt(float degrees) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), -0.8f, Mathf.Cos(degrees * Mathf.Deg2Rad));
            bool isAlwaysAway = true;
            for (float turn = -360f; turn <= 720f; turn += 22.5f)
            {
                for (float look = 0f; look < 360f; look += 7f)
                {
                    int quarters = MoveDirections.QuartersToLook(turn, LookAt(look));
                    float away = Mathf.Abs(Mathf.DeltaAngle(MoveDirections.DegreesOf(turn, quarters), look));
                    isAlwaysAway &= away <= 45.01f && quarters >= 0 && quarters < 4;
                }
            }

            Expect("away is never more than 45 degrees from the look", isAlwaysAway);
            float[] sizes = { 0.01f, 0.1f, 1f };
            Expect("steps go up and down", MoveDirections.NextStep(sizes, 0.1f, true) == 1f && MoveDirections.NextStep(sizes, 0.1f, false) == 0.01f);
            Expect("steps stop at the ends", MoveDirections.NextStep(sizes, 1f, true) == 1f && MoveDirections.NextStep(sizes, 0.01f, false) == 0.01f);
            Expect("an own step goes to the closest ones", MoveDirections.NextStep(sizes, 0.3f, true) == 1f && MoveDirections.NextStep(sizes, 0.3f, false) == 0.1f);
        }

        private static void CheckPavedGround()
        {
            UnityEngine.Color grass = new UnityEngine.Color(0f, 0f, 0f, 1f);
            UnityEngine.Color cultivated = new UnityEngine.Color(0f, 1f, 0f, 1f);
            UnityEngine.Color dirt = new UnityEngine.Color(1f, 0f, 0f, 1f);
            UnityEngine.Color paved = new UnityEngine.Color(0f, 0f, 1f, 1f);
            UnityEngine.Color snow = new UnityEngine.Color(1f, 1f, 1f, 1f);
            UnityEngine.Color edge = new UnityEngine.Color(0.3f, 0f, 0.6f, 1f);
            UnityEngine.Color PaintMany(UnityEngine.Color ground, UnityEngine.Color paint) => Enumerable.Range(0, 30)
                .Aggregate(ground, (current, _) => UnityEngine.Color.Lerp(current, PavedGround.PaintBeside(current, paint), 0.4f));
            bool IsClose(UnityEngine.Color first, float r, float g, float b) =>
                Mathf.Abs(first.r - r) + Mathf.Abs(first.g - g) + Mathf.Abs(first.b - b) < 0.01f;
            foreach (UnityEngine.Color paint in new[] { grass, cultivated })
            {
                Expect("solid road stays", IsClose(PaintMany(paved, paint), 0f, 0f, 1f));
                Expect("the edge of a road keeps its share", IsClose(PaintMany(edge, paint), 0f, 0.4f * paint.g, 0.6f));
                Expect("ground without road changes completely", IsClose(PaintMany(dirt, paint), 0f, paint.g, 0f));
                Expect("deep snow is not road", IsClose(PaintMany(snow, paint), 0f, paint.g, 0f));
            }

            Expect("what counts as road", PavedGround.IsRoad(paved) && PavedGround.IsRoad(edge) && !PavedGround.IsRoad(snow) && !PavedGround.IsRoad(dirt));
            List<(int X, int Y)> road = new List<(int X, int Y)> { (5, 5) };
            int corners = Enumerable.Range(3, 6).Sum(x => Enumerable.Range(3, 6).Count(y => PavedGround.IsCornerOfAny(road, (x, y))));
            Expect("a square metre of road has four corners", corners == 4 && PavedGround.IsCornerOfAny(road, (6, 6)) && !PavedGround.IsCornerOfAny(road, (4, 5)));
        }

        private static void CheckHiddenFaces()
        {
            foreach (Vector3 place in new[] { Vector3.zero, new Vector3(7312.4f, 31.7f, -5120.9f) })
            {
                foreach (float degrees in new[] { 0f, 22.5f, 77f })
                {
                    CheckHiddenFacesAt($"preview at {place.x:0} turned {degrees}", place, degrees);
                }
            }

            foreach (int count in new[] { 100, 400 })
            {
                System.Diagnostics.Stopwatch smallWatch = System.Diagnostics.Stopwatch.StartNew();
                VisibleSides(Enumerable.Range(0, count).Select(i => Block(i % 50 * 2f, i / 50 * 2f, 0f, 2f, 2f, 1f, Vector3.zero, 0f)).ToArray());
                Console.WriteLine($"     {count} blocks take {smallWatch.ElapsedMilliseconds} ms");
            }

            PreviewSolid[] many = Enumerable.Range(0, 2000).Select(i => Block(i % 50 * 2f, i / 50 * 2f, 0f, 2f, 2f, 1f, Vector3.zero, 0f)).ToArray();
            VisibleSides(many);
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            List<PreviewFace> visible = VisibleSides(many);
            Console.WriteLine($"     2000 blocks take {watch.ElapsedMilliseconds} ms");
            Expect("preview of 2000 blocks: only the outside", Mathf.Abs(visible.Sum(AreaOf) - ((100f * 80f) + 360f)) < 1f);
        }

        private static void CheckHiddenFacesAt(string name, Vector3 place, float degrees)
        {
            // Stones of 2 x 1 x 1 m around a hole of 1 x 1 m, each resting against the side of the next one.
            PreviewSolid[] ring =
            {
                Block(0f, 0f, 0f, 2f, 1f, 1f, place, degrees), Block(2f, 0f, 0f, 1f, 2f, 1f, place, degrees),
                Block(1f, 2f, 0f, 2f, 1f, 1f, place, degrees), Block(0f, 1f, 0f, 1f, 2f, 1f, place, degrees)
            };
            List<PreviewFace> visible = VisibleSides(ring);
            Expect($"{name}: ring of stones has 12 m outside, 4 m inside and 8 m2 on top ({visible.Sum(AreaOf):F3})", Mathf.Abs(visible.Sum(AreaOf) - 24f) < 0.06f);
            Expect($"{name}: nothing inside another stone", !visible.Any(face => ring.Any(stone => stone != face.Solid && IsInside(MiddleOf(face), stone))));

            PreviewSolid[] crossing = { Block(0f, 0f, 0f, 4f, 1f, 1f, place, degrees), Block(1f, -1f, 0f, 1f, 3f, 1f, place, degrees) };
            float crossArea = VisibleSides(crossing).Sum(AreaOf);
            Expect($"{name}: crossing walls show a shared top once ({crossArea:F3})", Mathf.Abs(crossArea - (6f + 14f)) < 0.06f);

            PreviewSolid[] stacked = { Block(0f, 0f, 0f, 2f, 1f, 1f, place, degrees), Block(1f, 0f, 1f, 2f, 1f, 1f, place, degrees) };
            float stackedArea = VisibleSides(stacked).Sum(AreaOf);
            Expect($"{name}: a stone on top hides half of the one below ({stackedArea:F3})", Mathf.Abs(stackedArea - (12f + 3f)) < 0.06f);

            PreviewSolid[] apart = { Block(0f, 0f, 0f, 2f, 1f, 1f, place, degrees), Block(2.1f, 0f, 0f, 2f, 1f, 1f, place, degrees) };
            Expect($"{name}: stones with a gap keep all sides and lines", VisibleSides(apart).Count == 10 && VisibleSides(apart).All(face => face.LineWidths.All(width => width > 0f)));
        }

        private static List<PreviewFace> VisibleSides(IEnumerable<PreviewSolid> blocks) =>
            HiddenFaceRemover.VisibleParts(blocks.SelectMany(block => block.Faces(0.02f, true)).ToList());

        private static PreviewSolid Block(float x, float z, float bottom, float width, float depth, float height, Vector3 place, float degrees)
        {
            float sine = Mathf.Sin(degrees * Mathf.Deg2Rad);
            float cosine = Mathf.Cos(degrees * Mathf.Deg2Rad);
            Vector3 At(float right, float ahead) => place + new Vector3((right * cosine) + (ahead * sine), bottom, (ahead * cosine) - (right * sine));
            return PreviewSolid.Create(new[] { At(x, z), At(x + width, z), At(x + width, z + depth), At(x, z + depth) }, Vector3.up * height);
        }

        private static float AreaOf(PreviewFace face) => Enumerable.Range(1, face.Corners.Count - 2)
            .Sum(i => Vector3.Cross(face.Corners[i] - face.Corners[0], face.Corners[i + 1] - face.Corners[0]).magnitude * 0.5f);

        private static Vector3 MiddleOf(PreviewFace face) =>
            face.Corners[0] + (face.Corners.Aggregate(Vector3.zero, (sum, corner) => sum + (corner - face.Corners[0])) / face.Corners.Count);

        private static bool IsInside(Vector3 point, PreviewSolid solid) => solid.Planes.All(plane => plane.DistanceTo(point) < 0.005f);

        private static void CheckThickCorners()
        {
            WallSegment Stone(float x1, float y1, float x2, float y2) => new WallSegment(new Vector2(x1, y1), new Vector2(x2, y2), 0.5f);
            List<WallSegment> walls = new List<WallSegment> { Stone(0.5f, 0, 6.5f, 0), Stone(6, 0.5f, 6, 4.5f), Stone(5.5f, 4, -0.5f, 4), Stone(0, 3.5f, 0, -0.5f) };
            WalledRoom room = RoomFinder.FindRoomAround(walls, new[] { new Vector2(3f, 2f) }, JoinDistance);
            Expect("stone walls resting against each other form a room", room != null && Mathf.Abs(PolygonMath.SignedArea(room.Boundary) - 24f) < 0.01f);
            WalledRoom fromOutside = RoomFinder.FindRoomAround(walls, new[] { new Vector2(30f, 2f) }, JoinDistance, new Vector2(3f, 0f));
            Expect("a wall seen from outside finds its room", fromOutside != null);
        }

        private static void CheckFloorSwap(List<WallSegment> circle, string outputFolder)
        {
            WalledRoom room = RoomFinder.FindRoomAround(circle, new[] { Vector2.zero }, JoinDistance);
            foreach ((Rect from, Rect to) in new[] { (OneMetreTile, TwoMetreTile), (TwoMetreTile, OneMetreTile), (TwoMetreTile, TwoMetreTile) })
            {
                FloorPlan old = new FloorPlanner(from, 200).Plan(room, new List<ConvexPolygon>());
                List<ConvexPolygon> areas = FootprintJoiner.Join(old.Tiles.SelectMany(t => t.Parts).Select(p => p.Polygon));
                FloorPlan plan = new FloorPlan(FloorPlanStatus.Ready, new FloorPlanner(to, 200).CoverAreas(areas, new List<ConvexPolygon>()), room);
                string name = $"swap floor {from.width} to {to.width}";
                Expect($"{name}: area {plan.Tiles.Sum(t => t.Area):F3}", Mathf.Abs(plan.Tiles.Sum(t => t.Area) - old.Tiles.Sum(t => t.Area)) < 0.03f && !HasOverlap(plan));
                float side = plan.Tiles.SelectMany(t => t.Parts).Sum(p => EdgeLength(p.Polygon, EdgeKind.RoomBoundary));
                Expect($"{name}: new sides only along the walls ({side:F2} of 20 m)", Mathf.Abs(side - 20f) < 0.15f);
                Draw(System.IO.Path.Combine(outputFolder, name.Replace(' ', '_') + ".png"), circle, plan, new List<ConvexPolygon>());
            }

            // Hand placed floors: small gaps, one overlap, two sizes side by side.
            List<ConvexPolygon> handPlaced = new List<ConvexPolygon> { Square(new Vector2(0, 0), 2f, 0), Square(new Vector2(2.004f, 0), 2f, 0), Square(new Vector2(-0.5f, 1.5f), 1f, 0), Square(new Vector2(0.5f, 1.5f), 1f, 0), Square(new Vector2(2f, 0.5f), 1f, 0) };
            List<PlannedTile> tiles = new FloorPlanner(TwoMetreTile, 200).CoverAreas(FootprintJoiner.Join(handPlaced), new List<ConvexPolygon>());
            float outer = tiles.SelectMany(t => t.Parts).Sum(p => EdgeLength(p.Polygon, EdgeKind.RoomBoundary));
            Expect($"swap hand placed floor: {tiles.Count} tiles, {tiles.Count(t => t.IsWhole)} whole, area {tiles.Sum(t => t.Area):F2}, sides {outer:F2}", tiles.Count == 3 && tiles.Count(t => t.IsWhole) == 2 && Mathf.Abs(tiles.Sum(t => t.Area) - 10f) < 0.05f);
        }

        private static float EdgeLength(ConvexPolygon polygon, EdgeKind kind) => Enumerable.Range(0, polygon.Points.Count).Where(i => polygon.EdgeKinds[i] == kind).Sum(i => Vector2.Distance(polygon.Points[i], polygon.PointAfter(i)));

        private static void CheckConnectedSurfaces()
        {
            List<SurfaceEdge> Tile(float x, float z, float rise = 0f, float y = 0f)
            {
                Vector3[] corners = new[] { new Vector3(x, y, z), new Vector3(x + 2f, y + rise, z), new Vector3(x + 2f, y + rise, z + 2f), new Vector3(x, y, z + 2f) };
                return corners.Select((corner, i) => new SurfaceEdge(corner, corners[(i + 1) % 4])).ToList();
            }

            // A row of three, one touching only with a corner, one far away, and one at another height.
            List<List<SurfaceEdge>> floors = new List<List<SurfaceEdge>> { Tile(0, 0), Tile(2.01f, 0), Tile(4, 0), Tile(6, 2), Tile(20, 0), Tile(0, 2, 0f, 1f) };
            Expect("connected floors", ConnectedSurfaces.Find(floors, 0, _ => false).OrderBy(i => i).SequenceEqual(new[] { 0, 1, 2 }));
            Expect("a wall separates floors", ConnectedSurfaces.Find(floors, 0, middle => middle.x > 3f).OrderBy(i => i).SequenceEqual(new[] { 0, 1 }));
            List<List<SurfaceEdge>> roof = new List<List<SurfaceEdge>> { Tile(0, 0, 2f), Tile(2, 0, -2f, 2f), Tile(2, 2, 2f) };
            Expect("both sides of a ridge are connected", ConnectedSurfaces.Find(roof, 0, _ => false).OrderBy(i => i).SequenceEqual(new[] { 0, 1 }));
        }

        private static void CheckWallSwap()
        {
            CoursePiece piece = new CoursePiece(new Vector2(5f, 0f), Vector2.right, -2f, 2f);
            List<CoursePiece> rests = piece.Without(new Vector2(6f, 0f), new Vector2(4.5f, 0f)).ToList();
            Expect("a door splits a long wall", rests.Count == 2 && Mathf.Abs(rests[0].Length - 1.5f) < 0.001f && Mathf.Abs(rests[1].Length - 1f) < 0.001f
                && Vector2.Distance(rests[1].Centre, new Vector2(6.5f, 0f)) < 0.001f && Mathf.Abs(rests[1].From - 1f) < 0.001f);
            Expect("a door as wide as the wall leaves nothing", !piece.Without(new Vector2(2.99f, 0f), new Vector2(7.01f, 0f)).Any());
            Expect("a door elsewhere changes nothing", piece.Without(new Vector2(7f, 0f), new Vector2(9f, 0f)).Single() == piece);

            List<WallSegment> walls = new List<WallSegment> { new WallSegment(Vector2.zero, new Vector2(2, 0)), new WallSegment(new Vector2(4, 0), new Vector2(2, 0)), new WallSegment(new Vector2(4, 0), new Vector2(4, 2)), new WallSegment(new Vector2(9, 0), new Vector2(11, 0)) };
            Expect("connected walls", WallRuns.FindConnected(walls, 0, JoinDistance).OrderBy(i => i).SequenceEqual(new[] { 0, 1, 2 }));
            List<WallSegment> runs = WallRuns.Join(walls, JoinDistance);
            Expect("walls joined to straight runs", runs.Count == 3 && Mathf.Abs(Vector2.Distance(runs[0].Start, runs[0].End) - 4f) < 0.001f);
            List<CoursePiece> open = WallCoursePlanner.PlanOpen(runs[0], new CourseSettings { PieceLength = 1f });
            Expect("open row of four short walls", open.Count == 4 && open.All(p => Mathf.Abs(p.Length - 1f) < 0.001f));
        }

        private static void CheckRoundRoofs()
        {
            foreach (int count in new[] { 8, 10, 12, 16, 20, 22, 24, 32 })
            foreach (float move in new[] { 0f, 0.4f, 0.9f })
            {
                float radius = 1f / Mathf.Sin(Mathf.PI / count);
                RoofOutline round = RoofOutline.FromRoom(Enumerable.Range(0, count).Select(i => i * 2f * Mathf.PI / count).Select(a => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius).ToList()).MovedOutward(move);
                int pieces = RoofPlanner.CreateSides(round, Enumerable.Range(0, round.Count).ToList()).Sum(side =>
                {
                    Vector2 middle = (side.Start + side.End) * 0.5f;
                    List<ConvexPolygon> areas = side.Areas.ConvertAll(area => new ConvexPolygon(area.Points.Select(point => new Vector2(Vector2.Dot(point - middle, side.Direction), Vector2.Dot(point - middle, side.Inward))).ToList(), area.EdgeKinds));
                    return new[] { 0f, -1f }.Min(start => new FloorPlanner(new Rect(start, 0f, 2f, 2f), 999).CoverAreas(areas, new List<ConvexPolygon>()).Count);
                });
                Expect($"round roof with {count} walls, overhang {move}: few enough pieces ({pieces})", pieces <= 250);
                Expect("a circle has no gable, but can have a shed roof", RoofStyles.FindSlopingSides(round, RoofStyle.Gable, 0) == null && RoofStyles.FindSlopingSides(round, RoofStyle.Shed, 0) != null);
            }

            System.Random random = new System.Random(7);
            foreach (float error in new[] { 0f, 0.01f, 0.05f, 0.1f, 0.15f })
            foreach (int count in new[] { 6, 8, 10, 12, 16, 20, 24, 32 })
            foreach (float move in new[] { 0f, 0.4f, 0.9f })
            {
                int refused = 0;
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    float radius = 1f / Mathf.Sin(Mathf.PI / count);
                    float Error() => error * ((2f * (float)random.NextDouble()) - 1f);
                    List<Vector2> corners = Enumerable.Range(0, count).Select(i => (i + 0.3f) * 2f * Mathf.PI / count)
                        .Select(a => new Vector2((Mathf.Cos(a) * radius) + 300f + Error(), (Mathf.Sin(a) * radius) - 200f + Error())).ToList();
                    RoofOutline outline = RoofOutline.FromRoom(corners)?.MovedOutward(move);
                    List<RoofSide> sides = outline == null ? null : RoofPlanner.CreateSides(outline, Enumerable.Range(0, outline.Count).ToList());
                    refused += sides == null ? 1 : 0;
                }

                Expect($"round roof, {count} walls, error {error}, moved {move}: {refused} of 20 refused", refused == 0);
            }
        }

        private static void CheckGables(string outputFolder)
        {
            // A gable of 8 m under a 45 degree roof made of two halves, and wall pieces of 2 x 2 m.
            List<RoofStretch> gable = new List<RoofStretch>();
            foreach (int line in new[] { -1, 0, 1 })
            {
                gable.Add(new RoofStretch(line, new Vector2(-0.5f, -0.5f), new Vector2(4f, 4f)));
                gable.Add(new RoofStretch(line, new Vector2(8.5f, -0.5f), new Vector2(4f, 4f)));
            }

            List<ConvexPolygon> areas = GableProfile.FindOpenAreas(gable, 0f, 8f);
            List<PlannedTile> tiles = new FloorPlanner(new Rect(0f, 0f, 2f, 2f), 200).CoverAreas(areas, new List<ConvexPolygon>());
            Expect($"gable: {tiles.Count} walls, {tiles.Count(t => t.IsWhole)} whole, area {tiles.Sum(t => t.Area):F2}", Mathf.Abs(tiles.Sum(t => t.Area) - 16f) < 0.02f && tiles.Count(t => t.IsWhole) == 2);
            Expect("gable: roof covers the wall", Mathf.Abs(GableProfile.CoveredShare(gable, 0f, 8f) - 1f) < 0.001f);
            Draw(System.IO.Path.Combine(outputFolder, "gable_wall.png"), new List<WallSegment> { new WallSegment(Vector2.zero, new Vector2(8f, 0f)), new WallSegment(new Vector2(4f, 4f), new Vector2(4f, 5f)) }, new FloorPlan(FloorPlanStatus.Ready, tiles, null), new List<ConvexPolygon>());
            List<ConvexPolygon> built = tiles.SelectMany(t => t.Parts).Select(p => p.Polygon).ToList();
            Expect("gable: filled only once", new FloorPlanner(new Rect(0f, 0f, 2f, 2f), 200).CoverAreas(areas, built).Count == 0);

            // Along the eave of a thick wall the roof touches the outer side, so there is nothing to fill.
            List<RoofStretch> eave = new[] { -1, 0, 1 }.Select(line => new RoofStretch(line, new Vector2(0f, 0.47f + (line * 0.5f)), new Vector2(8f, 0.47f + (line * 0.5f)))).ToList();
            Expect("eave of a thick wall stays closed", GableProfile.FindOpenAreas(eave, 0f, 8f).Count == 0);
            List<RoofStretch> shed = new List<RoofStretch> { new RoofStretch(0, new Vector2(8f, 6f), new Vector2(0f, 6f)) };
            Expect("tall back wall under a shed roof", Mathf.Abs(GableProfile.FindOpenAreas(shed, 0f, 8f).Sum(a => a.Area) - 48f) < 0.01f);
        }

        private static void CheckSupportSpots()
        {
            List<Vector2> Rectangle(float width, float depth) => new List<Vector2> { Vector2.zero, new Vector2(width, 0f), new Vector2(width, depth), new Vector2(0f, depth) };
            Expect("small room needs no support", SupportSpots.Find(Rectangle(8f, 20f), new Vector2[0], 4f).Count == 0);
            List<Vector2> one = SupportSpots.Find(Rectangle(10f, 10f), new Vector2[0], 4f);
            Expect("one pole in the middle", one.Count == 1 && one[0] == new Vector2(5f, 5f));
            List<Vector2> hall = SupportSpots.Find(Rectangle(16f, 24f), new Vector2[0], 4f);
            Expect($"large hall gets {hall.Count} poles", hall.Count >= 6 && hall.Count <= 14);
            Expect("poles are not added twice", SupportSpots.Find(Rectangle(16f, 24f), hall, 4f).Count == 0);
        }

        /// <summary>An arched door of 2 x 3 m between stones of 1 m, like in the game.</summary>
        private static void CheckDoorGaps(string outputFolder)
        {
            DoorOutline door = DoorOutline.Trace(ArchTriangles(2f, 2.4f, 0.6f));
            Expect($"arch: outline has {door.Top.Count} points", door.Top.Count > 6 && door.Top.Count < 40 && Mathf.Abs(door.Highest - 3f) < 0.01f);
            ConvexPolygon Wall(float left, float bottom, float right, float top) => ConvexPolygon.Rectangle(new Vector2(left, bottom), new Vector2(right, top), EdgeKind.RoomBoundary);
            List<ConvexPolygon> sides = new List<ConvexPolygon> { Wall(-3f, 0f, -1f, 1f), Wall(-2f, 1f, -1f, 2f), Wall(-3f, 2f, -1f, 3f), Wall(1f, 0f, 3f, 3f) };
            List<ConvexPolygon> closed = sides.Append(Wall(-2f, 3f, 0f, 4f)).Append(Wall(0f, 3f, 2f, 4f)).ToList();
            float corners = 2f * 0.6f * (1f - (Mathf.PI / 4f));
            List<ConvexPolygon> gaps = DoorGaps.Find(door, closed);
            ExpectGaps("arch between walls", door, closed, gaps, corners, 2);
            Expect("arch: filled only once", DoorGaps.Find(door, closed.Concat(gaps).ToList()).Count == 0);
            ExpectGaps("arch without a wall above", door, sides, DoorGaps.Find(door, sides), corners, 2);
            ExpectGaps("arch in the open", door, new List<ConvexPolygon>(), DoorGaps.Find(door, new List<ConvexPolygon>()), 0f, 0);
            List<ConvexPolygon> high = sides.Append(Wall(-3f, 3f, -1f, 4f)).Append(Wall(1f, 3f, 3f, 4f)).Append(Wall(-2f, 3.5f, 2f, 5f)).ToList();
            ExpectGaps("half a metre above an arch", door, high, DoorGaps.Find(door, high), corners + 1f, 1);
            List<ConvexPolygon> wide = new List<ConvexPolygon> { Wall(-3f, 0f, -1.5f, 1f), Wall(-3f, 1f, -1.2f, 3f), Wall(1f, 0f, 3f, 3f), Wall(-3f, 3f, 3f, 4f) };
            ExpectGaps("gap of two widths beside an arch", door, wide, DoorGaps.Find(door, wide), corners + 0.5f + 0.4f, 2);
            DoorOutline square = DoorOutline.Rectangle(Rect.MinMaxRect(-0.98f, 0f, 0.98f, 2.98f));
            ExpectGaps("cracks around a square door", square, closed, DoorGaps.Find(square, closed), 0f, 0);
            DoorOutline turned = door.Placed(new Vector2(5f, 1f), true);
            Expect("mirrored outline", Mathf.Abs(turned.Left - 4f) < 0.01f && Mathf.Abs(turned.Highest - 4f) < 0.01f && turned.Areas().All(area => area.Area > 0f));

            CheckAshwoodDoor(outputFolder);
            Vector2 shift = new Vector2(1f, -3f);
            List<PlannedTile> tiles = new FloorPlanner(new Rect(0f, 0f, 2f, 1f), 200).CoverAreas(gaps.ConvertAll(gap => gap.Moved(shift)), new List<ConvexPolygon>());
            Expect($"arch: one stone for both corners before it is split, area {tiles.Sum(tile => tile.Area):F3}", tiles.Count == 1 && Mathf.Abs(tiles.Sum(tile => tile.Area) - corners) < 0.03f && DoorGaps.ConnectedParts(tiles[0].Parts.Select(part => part.Polygon)).Count == 2);
            Draw(System.IO.Path.Combine(outputFolder, "door_gaps.png"), new List<WallSegment> { new WallSegment(new Vector2(0f, -3f), new Vector2(0f, 0f)), new WallSegment(new Vector2(2f, -3f), new Vector2(2f, 0f)) }, new FloorPlan(FloorPlanStatus.Ready, tiles, null), door.Areas().ConvertAll(area => area.Moved(shift)));
        }

        /// <summary>The outline that the game's own door had in the log. It is 2 cm narrower than the opening on both sides.</summary>
        private static void CheckAshwoodDoor(string outputFolder)
        {
            Vector2[] top = { new Vector2(-2f, 0.24f), new Vector2(-1.98f, 2.09f), new Vector2(-1.94f, 2.37f), new Vector2(-1.92f, 2.42f), new Vector2(-1.8f, 2.63f), new Vector2(-1.6f, 2.83f), new Vector2(-1.34f, 2.96f), new Vector2(-1.26f, 2.97f), new Vector2(-1.24f, 3.01f), new Vector2(-0.76f, 3.01f), new Vector2(-0.74f, 2.97f), new Vector2(-0.66f, 2.96f), new Vector2(-0.4f, 2.83f), new Vector2(-0.2f, 2.63f), new Vector2(-0.06f, 2.37f), new Vector2(-0.02f, 2.09f), new Vector2(0f, 0.24f) };
            List<Vector2> triangles = Enumerable.Range(1, top.Length - 1)
                .SelectMany(i => new[] { new Vector2(top[i - 1].x, 0f), top[i - 1], top[i], new Vector2(top[i - 1].x, 0f), top[i], new Vector2(top[i].x, 0f) })
                .ToList();
            DoorOutline door = DoorOutline.Trace(triangles);
            foreach (float gap in new[] { 0f, 0.02f })
            {
                List<ConvexPolygon> walls = new List<ConvexPolygon>
                {
                    ConvexPolygon.Rectangle(new Vector2(-4f, 0f), new Vector2(-2f - gap, 3f), EdgeKind.RoomBoundary),
                    ConvexPolygon.Rectangle(new Vector2(gap, 0f), new Vector2(2f, 3f), EdgeKind.RoomBoundary),
                    ConvexPolygon.Rectangle(new Vector2(-4f, 3f), new Vector2(2f, 4f), EdgeKind.RoomBoundary)
                };
                List<ConvexPolygon> gaps = DoorGaps.Find(door, walls);
                float lowest = gaps.Min(area => area.Points.Min(point => point.y));
                Expect($"ashwood door, {gap:F2} m beside it: {DoorGaps.ConnectedParts(gaps).Count} corners down to {lowest:F2}, area {gaps.Sum(area => area.Area):F3}", DoorGaps.ConnectedParts(gaps).Count == 2 && lowest > 2f && gaps.Sum(area => area.Area) > 0.2f);
                FloorPlan plan = new FloorPlan(FloorPlanStatus.Ready, gaps.ConvertAll(area => new PlannedTile(new[] { new TilePart(area, Vector2.zero) }, false, Vector2.zero)), null);
                Draw(System.IO.Path.Combine(outputFolder, $"door_ashwood_{gap * 100f:F0}.png"), new List<WallSegment> { new WallSegment(new Vector2(-2f - gap, 0f), new Vector2(-2f - gap, 3f)), new WallSegment(new Vector2(gap, 0f), new Vector2(gap, 3f)) }, plan, door.Areas());
            }
        }

        private static void CheckTurnedWalls()
        {
            // A model from -1.1 to 0.9, cut to a slope. Turned around it must cover the same place.
            const float ModelMiddle = -0.1f;
            ConvexPolygon slope = new ConvexPolygon(
                new[] { new Vector2(-0.5f, 0f), new Vector2(0.7f, 0f), new Vector2(0.7f, 1f) },
                new[] { EdgeKind.TileBorder, EdgeKind.Internal, EdgeKind.RoomBoundary });
            TilePart part = new TilePart(slope, new Vector2(0.3f, 0f));
            TilePart turned = part.TurnedAround(ModelMiddle);
            float modelStart = -(turned.ModelOffset.x + 0.9f);
            Expect("turned wall: same area, still counterclockwise", Mathf.Abs(turned.Polygon.Area - slope.Area) < 0.0001f
                && PolygonMath.Cross(turned.Polygon.Points[1] - turned.Polygon.Points[0], turned.Polygon.Points[2] - turned.Polygon.Points[1]) > 0f);
            Expect("turned wall: the model covers the same place", Mathf.Abs(modelStart - (part.ModelOffset.x - 1.1f)) < 0.0001f);
            int side = Enumerable.Range(0, 3).First(i => turned.Polygon.EdgeKinds[i] == EdgeKind.Internal);
            Expect("turned wall: the edges keep their kind", Mathf.Abs(turned.Polygon.Points[side].x + 0.7f) < 0.0001f && Mathf.Abs(turned.Polygon.PointAfter(side).x + 0.7f) < 0.0001f);
            TilePart back = turned.TurnedAround(ModelMiddle);
            Expect("turned wall: turning twice changes nothing", (back.ModelOffset - part.ModelOffset).magnitude < 0.0001f);

            foreach (bool isSwapped in new[] { false, true })
            {
                WallSegment first = isSwapped ? new WallSegment(new Vector2(4f, 0f), Vector2.zero) : new WallSegment(Vector2.zero, new Vector2(4f, 0f));
                List<WallSegment> runs = WallRuns.FacingOut(new List<WallSegment> { first, new WallSegment(new Vector2(4f, 0f), new Vector2(4f, 4f)) });
                Expect($"L of loose walls faces out, swapped {isSwapped}", runs[0].End.x > 3f && runs[1].End.y > 3f);
            }
        }

        private static void CheckTurnedBoxes()
        {
            TurnedBox Box(Vector3 centre, float degrees, Vector3 half)
            {
                float turn = degrees * Mathf.Deg2Rad;
                return new TurnedBox(centre, new Vector3(Mathf.Cos(turn), 0f, -Mathf.Sin(turn)), Vector3.up, new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)), half);
            }

            Vector3 wall = new Vector3(1f, 1f, 0.15f);
            Vector3 floor = new Vector3(1f, 0.05f, 1f);
            TurnedBox first = Box(Vector3.zero, 0f, wall);
            Expect("walls beside each other do not overlap", !first.IsInside(Box(new Vector3(2f, 0f, 0f), 0f, wall), 0.02f));
            Expect("walls half inside each other overlap", first.IsInside(Box(new Vector3(1f, 0f, 0f), 180f, wall), 0.02f) && first.HasSideInSamePlane(Box(new Vector3(1f, 0f, 0f), 180f, wall), 0.01f));
            Expect("walls at an angle overlap at the end", first.IsInside(Box(new Vector3(1.94f, 0f, -0.34f), 20f, wall), 0.02f) && !first.HasSideInSamePlane(Box(new Vector3(1.94f, 0.3f, -0.34f), 20f, wall), 0.01f));
            Expect("turned floors at one height share a side", Box(Vector3.zero, 0f, floor).IsInside(Box(new Vector3(1.5f, 0f, 0f), 30f, floor), 0.02f) && Box(Vector3.zero, 0f, floor).HasSideInSamePlane(Box(new Vector3(1.5f, 0f, 0f), 30f, floor), 0.01f));
            Expect("a floor on top of a wall does not share a side", !Box(new Vector3(0.5f, 1.05f, 0.5f), 0f, floor).IsInside(first, 0.02f));
            Expect("far away at an angle", !first.IsInside(Box(new Vector3(1.6f, 0f, 1.6f), 45f, wall), 0.02f));
            Bounds around = Box(new Vector3(5f, 1f, 2f), 90f, wall).Around;
            Expect("box around a turned wall", Mathf.Abs(around.extents.x - 0.15f) < 0.001f && Mathf.Abs(around.extents.z - 1f) < 0.001f);
        }

        private static void ExpectGaps(string name, DoorOutline door, List<ConvexPolygon> walls, List<ConvexPolygon> gaps, float area, int partCount)
        {
            int parts = DoorGaps.ConnectedParts(gaps).Count;
            float overlap = gaps.Sum(gap => walls.Concat(door.Areas()).Sum(blocked => gap.IntersectedWith(blocked)?.Area ?? 0f));
            Expect($"{name}: {parts} parts, area {gaps.Sum(gap => gap.Area):F3} of {area:F3}", parts == partCount && Mathf.Abs(gaps.Sum(gap => gap.Area) - area) < 0.03f && overlap < 0.005f);
        }

        /// <summary>A door with the middle at x 0: a rectangle with half an ellipse on top.</summary>
        private static List<Vector2> ArchTriangles(float width, float straightHeight, float archHeight)
        {
            const int Steps = 40;
            float half = width * 0.5f;
            List<Vector2> corners = new List<Vector2>
            {
                new Vector2(-half, 0f), new Vector2(half, 0f), new Vector2(half, straightHeight),
                new Vector2(-half, 0f), new Vector2(half, straightHeight), new Vector2(-half, straightHeight)
            };
            Vector2 OnArch(int step) => new Vector2(half * Mathf.Cos(step * Mathf.PI / Steps), straightHeight + (archHeight * Mathf.Sin(step * Mathf.PI / Steps)));
            for (int i = 0; i < Steps; i++)
            {
                corners.AddRange(new[] { new Vector2(0f, straightHeight), OnArch(i), OnArch(i + 1) });
            }

            return corners;
        }

        private static void CheckHoleForDoor()
        {
            ConvexPolygon wall = ConvexPolygon.Rectangle(new Vector2(-2f, -1f), new Vector2(2f, 3f), EdgeKind.TileBorder);
            ConvexPolygon hole = ConvexPolygon.Rectangle(new Vector2(-0.5f, -1f), new Vector2(1f, 1f), EdgeKind.RoomBoundary);
            List<ConvexPolygon> rest = wall.Without(hole, 0.01f).ToList();
            Expect("a door in a high wall leaves the rest", Mathf.Abs(rest.Sum(part => part.Area) - 13f) < 0.001f && rest.All(part => part.IntersectedWith(hole) == null || part.IntersectedWith(hole).Area < 0.001f));
            ConvexPolygon whole = ConvexPolygon.Rectangle(new Vector2(-3f, -2f), new Vector2(3f, 4f), EdgeKind.RoomBoundary);
            Expect("a door larger than the wall leaves nothing", !wall.Without(whole, 0.01f).Any());
        }

        /// <summary>A house with walls of different thickness and angle on a slope, with earth poured out beside it.</summary>
        private static void CheckFillUpToWalls()
        {
            (float Height, bool CanDig)[] floors =
            {
                (float.NegativeInfinity, false), (0.2f, false), (0.2f, true), (0.5f, false), (0.5f, true), (5f, false)
            };
            var houses = from thickness in new[] { 0.1f, 0.2f, 0.3f, 1f }
                         from angle in new[] { 0f, 17f, 45f, 80f }
                         from floor in floors
                         from spotsPerMetre in new[] { 4, 8 }
                         from hasPoles in new[] { false, true }

                         // With large spots the slope below a floor is too steep for the tip of a corner, so the game does not dig then.
                         where (!floor.CanDig && !hasPoles) || (floor.CanDig && spotsPerMetre == 8)
                         select (thickness, angle, floor, spotsPerMetre, hasPoles);
            System.Threading.Tasks.Parallel.ForEach(houses, house => CheckFillBesideHouse(house.thickness, house.angle, house.floor.Height, house.floor.CanDig, house.spotsPerMetre, house.hasPoles));
            Expect($"{_unprotectedPoleCount} poles would lose the ground without protection", _unprotectedPoleCount > 0);
        }

        private static void CheckPolesStandOnGround(
            string name,
            List<SupportBox> poles,
            Dictionary<(int X, int Y), float> before,
            Dictionary<(int X, int Y), float> after,
            Dictionary<(int X, int Y), float> unprotectedPlan)
        {
            Dictionary<(int X, int Y), float> unprotected = before.ToDictionary(entry => entry.Key, entry => unprotectedPlan.TryGetValue(entry.Key, out float height) ? height : entry.Value);
            System.Threading.Interlocked.Add(ref _unprotectedPoleCount, poles.Count(pole => !IsOnGround(pole, unprotected)));
            Expect(name + ": every pole stood on the ground before", poles.TrueForAll(pole => IsOnGround(pole, before)));
            Expect(name + ": every pole still stands on the ground", poles.TrueForAll(pole => IsOnGround(pole, after)));
        }

        private static bool IsOnGround(SupportBox pole, Dictionary<(int X, int Y), float> ground)
        {
            return Enumerable.Range(-20, 41).Any(x => Enumerable.Range(-20, 41).Any(y =>
            {
                Vector2 place = pole.Centre + (new Vector2(x, y) * 0.02f);
                return pole.Contains(new Vector3(place.x, GroundAt(ground, place), place.y));
            }));
        }

        private static void CheckFillBesideHouse(float thickness, float angle, float floorHeight, bool canDig, int spotsPerMetre, bool hasPoles)
        {
            const int Metres = 12;
            const float Target = 2f;
            const float HalfHouse = 2.3f;
            Vector2 middle = new Vector2(6.2f, 5.9f);
            float turn = angle * Mathf.Deg2Rad;
            float OutsideOf(Vector2 place)
            {
                Vector2 offset = place - middle;
                float across = Mathf.Abs((offset.x * Mathf.Cos(turn)) + (offset.y * Mathf.Sin(turn)));
                float along = Mathf.Abs((offset.y * Mathf.Cos(turn)) - (offset.x * Mathf.Sin(turn)));
                return Mathf.Max(across, along) - HalfHouse;
            }

            bool IsInWall(Vector2 place) => OutsideOf(place) <= 0f && OutsideOf(place) >= -thickness;
            Vector2 PlaceOf(int x, int y) => new Vector2(x, y) / spotsPerMetre;
            bool IsNearWall(Vector2 place)
            {
                return Enumerable.Range(-13, 27).Any(x => Enumerable.Range(-13, 27).Any(y => IsInWall(place + (new Vector2(x, y) * 0.01f))));
            }

            bool IsClear((int X, int Y) from, (int X, int Y) to)
            {
                return Enumerable.Range(0, 41).All(i => !IsInWall(Vector2.Lerp(PlaceOf(from.X, from.Y), PlaceOf(to.X, to.Y), i / 40f)));
            }

            FillSpot SpotAt(Vector2 place)
            {
                bool isOnFloor = OutsideOf(place) < -thickness && !float.IsNegativeInfinity(floorHeight);
                if (isOnFloor)
                {
                    return new FillSpot(FillSpotKind.InsideBuilding, floorHeight < Target ? floorHeight : float.PositiveInfinity, canDig);
                }

                FillSpotKind free = IsNearWall(place) ? FillSpotKind.BesideBuilding : FillSpotKind.Open;
                return new FillSpot(IsInWall(place) ? FillSpotKind.InsideBuilding : free);
            }

            int count = (Metres * spotsPerMetre) + 1;
            FillSpot[,] spots = new FillSpot[count, count];
            for (int x = 0; x < count; x++)
            {
                for (int y = 0; y < count; y++)
                {
                    spots[x, y] = SpotAt(PlaceOf(x, y));
                }
            }

            Dictionary<(int X, int Y), float> before = Enumerable.Range(0, Metres + 1)
                .SelectMany(x => Enumerable.Range(0, Metres + 1).Select(y => (x, y)))
                .ToDictionary(point => point, point => 0.1f * Mathf.Sin(point.x * 1.3f) * Mathf.Cos(point.y));
            Dictionary<(int X, int Y), float> wanted = before.ToDictionary(entry => entry.Key, _ => Target);
            FillBoundary boundary = new FillBoundary(spots, IsClear);
            int stepCount = boundary.SpreadInSteps((1, 1)).Count();
            FillArea limits = boundary.FindArea(spotsPerMetre);
            Expect($"spots along the walls are found in {stepCount} steps", stepCount > 0);
            Vector3[] axes = { new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), Vector3.up, new Vector3(-Mathf.Sin(turn), 0f, Mathf.Cos(turn)) };
            float[] poleSides = { -HalfHouse + thickness + 0.1f, 0f, HalfHouse - thickness - 0.1f };
            List<Vector2> poles = poleSides.SelectMany(across => poleSides.Select(along =>
                middle + (new Vector2(axes[0].x, axes[0].z) * across) + (new Vector2(axes[2].x, axes[2].z) * along))).ToList();
            List<SupportBox> boxes = hasPoles
                ? poles.ConvertAll(pole => new SupportBox(new Vector3(pole.x, GroundAt(before, pole) + 0.5f, pole.y), axes, new Vector3(0.25f, 0.65f, 0.25f)))
                : new List<SupportBox>();
            System.Diagnostics.Stopwatch planning = System.Diagnostics.Stopwatch.StartNew();
            Dictionary<(int X, int Y), float> raised = GroundSupport.PlanFill(before, wanted, limits, (0, 0), boxes);
            long milliseconds = planning.ElapsedMilliseconds;
            Dictionary<(int X, int Y), float> after = before.ToDictionary(entry => entry.Key, entry => raised.TryGetValue(entry.Key, out float height) ? height : entry.Value);

            string name = $"fill beside house, walls {thickness} m, turned {angle}, floor {floorHeight}{(canDig ? ", dug" : "")}, {spotsPerMetre} spots{(hasPoles ? ", poles" : "")}";
            if (hasPoles)
            {
                CheckPolesStandOnGround(name, boxes, before, after, GroundFill.Plan(before, wanted, limits, (0, 0), new List<(int X, int Y)>()));
            }

            float deepestHole = 0f;
            float worst = 0f;
            for (float x = 0f; x < Metres; x += 0.05f)
            {
                for (float y = 0f; y < Metres; y += 0.05f)
                {
                    Vector2 place = new Vector2(x, y);
                    float allowed = Mathf.Max(GroundAt(before, place), floorHeight);
                    bool isInside = OutsideOf(place) < -thickness;
                    deepestHole = OutsideOf(place) > 0f ? Mathf.Max(deepestHole, GroundAt(before, place) - GroundAt(after, place)) : deepestHole;
                    worst = isInside ? Mathf.Max(worst, Mathf.Min(GroundAt(after, place), Target) - allowed) : worst;
                }
            }

            Expect($"{name}: {worst:F3} m through the wall", worst < 0.01f);
            Expect($"{name}: hole of {deepestHole:F3} m outside", deepestHole < 0.03f);
            Expect(name + ": never above the target", after.Values.Max() <= Target + 0.001f);
            Expect(name + ": full 1.5 m from the walls", before.Keys.Where(point => OutsideOf(new Vector2(point.X, point.Y)) > 1.5f).All(point => after[point] > Target - 0.001f));
            float missing = Enumerable.Range(0, 240).SelectMany(x => Enumerable.Range(0, 240).Select(y => new Vector2(x, y) * 0.05f))
                .Where(place => OutsideOf(place) > 0f && OutsideOf(place) < 0.5f).Average(place => Target - GroundAt(after, place));
            Console.WriteLine($"     {name}: on average {missing:F2} m missing within 0.5 m of the wall, planned in {milliseconds} ms");
        }

        private static float GroundAt(IReadOnlyDictionary<(int X, int Y), float> heights, Vector2 place)
        {
            int x = Mathf.FloorToInt(place.x);
            int y = Mathf.FloorToInt(place.y);
            float right = place.x - x;
            float up = place.y - y;
            return right + up <= 1f
                ? (heights[(x, y)] * (1f - right - up)) + (heights[(x + 1, y)] * right) + (heights[(x, y + 1)] * up)
                : (heights[(x + 1, y + 1)] * (right + up - 1f)) + (heights[(x, y + 1)] * (1f - right)) + (heights[(x + 1, y)] * (1f - up));
        }

        /// <summary>One click must always add something, on level ground and on the steep side of a mound.</summary>
        private static void CheckRaisingWithSmallSquares()
        {
            const float Delta = 1f;
            foreach (float steepness in new[] { 0f, 0.5f, 2f, 6f })
            {
                Dictionary<(int X, int Y), float> before = Enumerable.Range(0, 11)
                    .SelectMany(x => Enumerable.Range(0, 11).Select(y => (x, y)))
                    .ToDictionary(point => point, point => steepness * ((point.x * 0.8f) + (point.y * 0.6f)));
                float smallestRise = float.PositiveInfinity;
                float highest = float.NegativeInfinity;
                for (int i = 0; i < 400; i++)
                {
                    Vector2 aim = new Vector2(4f + ((i % 20) * 0.05f), 4f + ((i / 20) * 0.05f));
                    float height = GroundAt(before, aim);
                    Dictionary<(int X, int Y), float> after = GroundRaise.Plan(before, new BrushShape(aim, 0.5f, true, i % 90), 0.5f, height, Delta);
                    smallestRise = Mathf.Min(smallestRise, after.Count == 0 ? 0f : after.Max(entry => entry.Value - before[entry.Key]));
                    highest = after.Aggregate(highest, (most, entry) => Mathf.Max(most, entry.Value - height));
                }

                Expect($"raise 1 x 1 m, steepness {steepness}: every click adds at least {smallestRise:F2} m", smallestRise >= Delta / 2f);
                Expect($"raise 1 x 1 m, steepness {steepness}: ends at most {highest:F2} m above the aim", highest <= Delta + 0.001f);
            }
        }

        private static void CheckBrushShapes()
        {
            BrushShape circle = new BrushShape(new Vector2(3f, 4f), 2f, false, 30f);
            BrushShape square = new BrushShape(new Vector2(3f, 4f), 2f, true, 0f);
            BrushShape turned = new BrushShape(new Vector2(3f, 4f), 2f, true, 45f);
            Vector2 corner = new Vector2(4.9f, 5.9f);
            Expect("square reaches its corner, circle does not", square.ShareAt(corner, 2f) < 1f && circle.ShareAt(corner, 2f) > 1f);
            Expect("turned square reaches out sideways", turned.ShareAt(new Vector2(5.7f, 4f), 2f) < 1f && square.ShareAt(new Vector2(5.7f, 4f), 2f) > 1f);
            foreach (BrushShape shape in new[] { circle, square, turned, new BrushShape(new Vector2(-8f, 2f), 3f, true, 20f) })
            {
                List<Vector2> outline = shape.Outline();
                Expect("outline lies on the edge", outline.All(point => Mathf.Abs(shape.ShareAt(point, shape.Radius) - 1f) < 0.001f));
                Expect("outline encloses the area", Mathf.Abs(Mathf.Abs(PolygonMath.SignedArea(outline)) - shape.Area) < shape.Area * 0.01f);
            }
        }

        private static void CheckChimney()
        {
            Expect("chimney of stone ends at a whole row", Mathf.Abs(ChimneyShape.HeightFor(6.3f, 0.5f, 1f, 1f) - 8f) < 0.001f);
            Expect("chimney of wood ends at a whole metre", Mathf.Abs(ChimneyShape.HeightFor(5.5f, 0.5f, 2f, 1f) - 7f) < 0.001f);

            foreach ((float length, float corner, int smokeHoles) in new[] { (2f, 0f, 1), (3f, 1f, 1), (4f, 0f, 2), (9f, 1f, 3) })
            {
                List<Rect> holes = new ChimneyShape(8f, corner, 1.5f, 1f).HolesIn(length, true);
                List<Rect> smoke = holes.FindAll(hole => Mathf.Abs(hole.yMin - 7f) < 0.001f);
                Rect fire = holes.Find(hole => hole.yMin == 0f);
                float post = Mathf.Max(0.3f, corner * 0.5f);
                Expect($"side of {length} m has {smokeHoles} smoke holes ({smoke.Count})", smoke.Count == smokeHoles);
                Expect($"side of {length} m keeps its corner posts", Mathf.Abs(smoke.Min(hole => hole.xMin) - post) < 0.001f && Mathf.Abs(smoke.Max(hole => hole.xMax) - (length - post)) < 0.001f);
                Expect($"side of {length} m has a fire opening in the middle", Mathf.Abs(fire.center.x - (length * 0.5f)) < 0.001f && fire.width <= 2.001f && fire.xMin > post - 0.001f && Mathf.Abs(fire.height - 1.5f) < 0.001f);
            }

            Expect("closed chimney has no fire opening", new ChimneyShape(8f, 0f, 0f, 1f).HolesIn(2f, true).TrueForAll(hole => hole.yMin > 0f));
            Expect("low chimney keeps a wall above the fire", new ChimneyShape(3f, 0f, 4f, 1f).HolesIn(2f, true).Find(hole => hole.yMin == 0f).yMax <= 1.501f);

            foreach (Vector2 size in new[] { new Vector2(2f, 2f), new Vector2(3f, 3f), new Vector2(2f, 4f) })
            {
                RoofOutline outline = RoofOutline.FromRoom(new[] { Vector2.zero, new Vector2(size.x, 0f), size, new Vector2(0f, size.y) }).MovedOutward(0.3f);
                List<RoofSide> sides = RoofPlanner.CreateSides(outline, RoofStyles.FindSlopingSides(outline, RoofStyle.Hip, 0));
                float area = sides == null ? 0f : sides.Sum(side => side.Areas.Sum(part => part.Area));
                Expect($"roof on a chimney of {size.x} x {size.y} m covers it", Mathf.Abs(area - ((size.x + 0.6f) * (size.y + 0.6f))) < 0.01f);
            }
        }

        private static void CheckCapTexture()
        {
            // A box whose sides all use the same small square of the texture, and nothing outside it is used.
            MeshData box = Box(1f, 0.5f);
            List<MeshVertex> corners = new List<MeshVertex>();
            List<int> indexes = new List<int>();
            foreach (int index in box.Submeshes[0])
            {
                indexes.Add(corners.Count);
                corners.Add(box.Vertices[index]);
            }

            for (int i = 0; i < corners.Count; i += 3)
            {
                Vector3 normal = Vector3.Cross(corners[i + 1].PiecePosition - corners[i].PiecePosition, corners[i + 2].PiecePosition - corners[i].PiecePosition);
                for (int j = i; j < i + 3; j++)
                {
                    MeshVertex corner = corners[j];
                    Vector3 p = corner.PiecePosition;
                    Vector2 flat = Mathf.Abs(normal.x) > 0.1f ? new Vector2(p.z, p.y) : Mathf.Abs(normal.y) > 0.1f ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                    corner.Uv = new Vector2(0.75f + (flat.x * 0.1f), 0.75f + (flat.y * 0.1f));
                    corners[j] = corner;
                }
            }

            MeshData model = new MeshData();
            model.Vertices.AddRange(corners);
            model.Submeshes.Add(indexes);
            ConvexPolygon left = ConvexPolygon.Rectangle(new Vector2(-1f, -1f), new Vector2(0.2f, 1f), EdgeKind.RoomBoundary);
            MeshData cut = MeshCutter.Cut(model, new[] { new TilePart(left, Vector2.zero) });
            List<MeshVertex> cap = cut.Vertices.FindAll(vertex => Mathf.Abs(vertex.PiecePosition.x - 0.2f) < 0.001f && vertex.Normal.x > 0.9f);
            Expect($"a cut side has corners ({cap.Count})", cap.Count >= 4);
            Expect("a cut side gets the texture of the end of the model", cap.TrueForAll(vertex =>
                (vertex.Uv - new Vector2(0.75f + (vertex.PiecePosition.z * 0.1f), 0.75f + (vertex.PiecePosition.y * 0.1f))).magnitude < 0.002f));
        }

        private static void CheckCopyCorners()
        {
            // A house of 6 x 4 m with walls of 2 m, a floor that ends 0.1 m further out, and a foundation.
            List<Vector3> points = new List<Vector3>();
            foreach (float y in new[] { -2f, 0f, 2f })
            {
                for (int x = 0; x <= 3; x++)
                {
                    for (int z = 0; z <= 2; z++)
                    {
                        points.Add(new Vector3((x * 2f) - 3f, y, (z * 2f) - 2f));
                    }
                }
            }

            points.Add(new Vector3(3.1f, 0.05f, 2.05f));
            points.Add(new Vector3(0f, 0.05f, 2.1f));
            List<Vector3> corners = CopyCorners.Find(points);
            Expect($"a copied house has four corners ({corners.Count})", corners.Count == 4);
            Expect("the corners are at the ground and not at the foundation", corners.TrueForAll(corner => Mathf.Abs(corner.y) < 0.1f));
            Expect("the corners are at the ends of the walls", corners.TrueForAll(corner => Mathf.Abs(Mathf.Abs(corner.x) - 3f) < 0.2f && Mathf.Abs(Mathf.Abs(corner.z) - 2f) < 0.2f));
            Expect("a copy without snap points has no corners", CopyCorners.Find(new List<Vector3>()).Count == 0);
            Expect("a copied row of walls does not fail", CopyCorners.Find(new[] { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(4f, 0f, 0f) }).Count < 3);
        }

        private static void CheckSelectionVolume()
        {
            SelectionVolume box = new SelectionVolume(false, new Vector2(-1f, 1f));
            Expect("a new selection box is 2 x 2 m on the side the player looks at",
                box.Contains(new Vector3(-1.9f, 0f, 1.9f)) && !box.Contains(new Vector3(0.1f, 0f, 1f)) && !box.Contains(new Vector3(-2.1f, 0f, 1f)));
            Expect("the first corner is where the player clicked", box.Corner == new Vector3Int(1, -1, -1));
            box.MoveTop(2);
            box.MoveBottom(-2);
            Expect("the top and bottom of a selection can be moved", Mathf.Abs(box.Top - 4f) < 0.001f && Mathf.Abs(box.Bottom + 1.5f) < 0.001f);
            box.MoveTop(-100);
            Expect("the top of a selection stays above the bottom", box.Top > box.Bottom);

            CheckSelectionCorners();

            SelectionVolume room = new SelectionVolume(false, Vector2.one);
            Vector3 half = new Vector3(0.5f, 0.5f, 0.5f);
            float ShareAt(SelectionVolume volume, float x, Func<Vector3, bool> isSolid) =>
                volume.ShareInside(-half, half, point => point + new Vector3(x, 1f, 1f), isSolid);
            Expect("a piece in the middle is inside", ShareAt(room, 1f, _ => true) == 1f);
            Expect("a piece far away is outside", ShareAt(room, 5f, _ => true) == 0f);
            Expect("a piece on the edge is half inside", Mathf.Abs(ShareAt(room, 0f, _ => true) - 0.5f) < 0.01f);
            Expect("three quarters inside is not enough, seven eighths is",
                ShareAt(room, 0.25f, _ => true) < 0.85f && ShareAt(room, 0.375f, _ => true) >= 0.85f);
            Expect("what is cut away does not count", ShareAt(room, 0f, point => point.x > 0f) == 1f);

            SelectionVolume circle = new SelectionVolume(true, Vector2.one);
            circle.ChooseSide(Vector3.forward);
            circle.MoveChosenSide(4);
            Expect("a selection circle grows to all sides",
                circle.Contains(new Vector3(-2.9f, 0f, 0f)) && circle.Contains(new Vector3(0f, 0f, 2.9f)) && !circle.Contains(new Vector3(2.5f, 0f, 2.5f)));
        }

        private static void CheckSelectionCorners()
        {
            SelectionVolume box = new SelectionVolume(false, Vector2.one);
            Vector3 eye = new Vector3(12f, 2f, -8f);
            void ClickAt(float x, float y, float z) => box.ChooseCorner(eye, new Vector3(x, y, z) - eye);
            ClickAt(2.2f, 3.2f, 2f);
            Expect("a click close to a corner chooses it", box.Corner == Vector3Int.one);
            box.ChooseSide(new Vector3(-1f, 0f, 0.2f));
            Expect("the look decides the direction, also from the other side", box.ChosenSide == Vector3Int.right);
            box.MoveChosenSide(6);
            box.ChooseSide(new Vector3(0.2f, -0.3f, 1f));
            Expect("looking down a bit still moves a wall", box.ChosenSide == new Vector3Int(0, 0, 1));
            box.MoveChosenSide(6);
            Expect("a box grows from the chosen corner", box.SizeText.StartsWith("8 x 8 m") && box.Contains(new Vector3(7.9f, 0f, 7.9f)));
            box.ChooseSide(new Vector3(0f, 0.5f, 1f));
            box.MoveChosenSide(2);
            Expect("looking up moves the top", box.ChosenSide == Vector3Int.up && Mathf.Abs(box.Top - 4f) < 0.001f);

            ClickAt(8f, -0.5f, 0f);
            box.ChooseSide(new Vector3(0f, -1f, 0.5f));
            box.MoveChosenSide(2);
            Expect("the bottom moves when a lower corner is chosen", box.Corner == new Vector3Int(1, -1, -1) && Mathf.Abs(box.Bottom + 1.5f) < 0.001f);

            box.ChooseSide(Vector3.forward);
            box.MoveChosenSide(-100);
            Expect("a box keeps a length of 1 m", box.SizeText.StartsWith("8 x 1 m"));
        }

        private static void CheckGridSnapping()
        {
            // The ends of a wall of 2 m.
            GridSnapping straight = new GridSnapping(2f, 0f);
            Vector2 wall = straight.OffsetToGrid(new[] { new Vector2(-3.3f, 4.2f), new Vector2(-1.3f, 4.2f) }, GridPoints.Crossings);
            Expect("wall ends move onto the grid", (wall - new Vector2(-0.7f, -0.2f)).magnitude < 0.001f);
            Vector2 half = straight.OffsetToGrid(new[] { new Vector2(0.9f, 0f), new Vector2(1.9f, 0f) }, GridPoints.Crossings);
            Expect("the closest end of a short wall is used", (half - new Vector2(0.1f, 0f)).magnitude < 0.001f);

            Vector2[] point = { new Vector2(4.8f, 6.3f) };
            ExpectClose("middle of a line", point[0] + straight.OffsetToGrid(point, GridPoints.LineMiddles), new Vector2(5f, 6f));
            ExpectClose("middle of a square", point[0] + straight.OffsetToGrid(point, GridPoints.SquareMiddles), new Vector2(5f, 7f));
            ExpectClose("no snap points", straight.OffsetToGrid(point, GridPoints.None), Vector2.zero);
            CheckTurnedGrid();
        }

        private static void CheckTurnedGrid()
        {
            ExpectClose("a grid turns clockwise like pieces", new GridSnapping(2f, 90f).ToWorld(Vector2.up), Vector2.right);
            ExpectClose("half a turn of a square", new GridSnapping(2f, 45f).ToWorld(new Vector2(0f, Mathf.Sqrt(2f))), Vector2.one);

            // Far out in the world, where small errors in the angle count most.
            Vector2 place = new Vector2(6123.4f, -7456.7f);
            foreach (float degrees in new[] { 0f, 22.5f, 30.5f, 67.5f, 90f })
            {
                GridSnapping grid = new GridSnapping(2f, degrees);
                ExpectClose($"there and back at {degrees} degrees", grid.ToWorld(grid.ToGrid(place)), place, 0.003f);
                Vector2 snapped = grid.ToGrid(place + grid.OffsetToGrid(new[] { place }, GridPoints.SquareMiddles)) * 0.5f;
                Vector2 share = snapped - Vector2Int.FloorToInt(snapped);
                ExpectClose($"snaps to the middle of a square at {degrees} degrees", share, new Vector2(0.5f, 0.5f), 0.003f);
            }
        }

        private static void ExpectClose(string name, Vector2 actual, Vector2 expected, float tolerance = 0.001f)
        {
            Expect($"{name}: {actual} is {expected}", (actual - expected).magnitude < tolerance);
        }

        private static void CheckDrawnRectangle()
        {
            DrawnRectangle rectangle = new DrawnRectangle(new Vector2(-0.5f, 0.8f));
            Expect("drawing starts with one square in front", rectangle.From == new Vector2Int(-1, 0) && rectangle.To == new Vector2Int(0, 1));
            rectangle.MoveSide(new Vector2(0.2f, 1f), 3);
            rectangle.MoveSide(new Vector2(-1f, 0.1f), 2);
            Expect("the side that is looked at moves out", rectangle.From == new Vector2Int(-3, 0) && rectangle.To == new Vector2Int(0, 4));
            rectangle.MoveSide(new Vector2(1f, 0f), 1);
            Expect("the other way works too", rectangle.Size == new Vector2Int(4, 4));
            rectangle.MoveSide(Vector2.up, -10);
            rectangle.MoveSide(Vector2.left, -10);
            rectangle.MoveSide(Vector2.right, -10);
            rectangle.MoveSide(Vector2.down, -10);
            DrawnRectangle moved = DrawnRectangle.FromCorner(new Vector2(-1f, 1f), new Vector2Int(4, 3));
            Expect("a room that is moved lies on one side of its corner", moved.From == new Vector2Int(-4, 0) && moved.To == new Vector2Int(0, 3));
            moved.MoveSide(Vector2.left, -10);
            Expect("a room that is moved can be made small again", moved.Size == new Vector2Int(1, 3));
            Expect("the first square always stays", rectangle.From == new Vector2Int(-1, 0) && rectangle.To == new Vector2Int(0, 1));
        }

        private static void CheckSlopedBrush()
        {
            BrushShape level = new BrushShape(new Vector2(3f, 4f), 2f, false, 30f);
            BrushShape slope = new BrushShape(new Vector2(3f, 4f), 2f, true, 90f, 45f);
            Expect("level brush does not rise", !level.IsTilted && level.RiseAt(new Vector2(5f, 9f)) == 0f);
            Expect("slope rises one metre per metre in its direction", Mathf.Abs(Mathf.Abs(slope.RiseAt(new Vector2(5f, 4f))) - 2f) < 0.001f);
            Expect("slope is level across", Mathf.Abs(slope.RiseAt(new Vector2(3f, 6f))) < 0.001f);
        }

        private static void CheckStability()
        {
            SupportMaterial wood = new SupportMaterial(100f, 10f, 0.2f, 0.125f);
            SupportMaterial stone = new SupportMaterial(2000f, 100f, 1f / 3f, 0.1f);

            // Pieces of 2 x 2 m that rest on each other: rows up a slope of 45 degrees, from a wall at the bottom.
            SupportNetwork Slope(int columns, int rows, SupportMaterial material, float wallSupport)
            {
                Vector3 CentreOf(int i) => new Vector3(2f * (i % columns), 2f * (i / columns), 2f * (i / columns));
                List<SupportNode> nodes = Enumerable.Range(0, columns * rows).Select(_ => new SupportNode(material)).ToList();
                for (int i = 0; i < nodes.Count; i++)
                {
                    for (int other = 0; other < nodes.Count; other++)
                    {
                        Vector3 between = CentreOf(other) - CentreOf(i);
                        if (other != i && between.magnitude < 3f)
                        {
                            nodes[i].Contacts.Add(SupportContact.WithPiece(other, between * 0.5f, between.magnitude + 0.1f));
                        }
                    }

                    if (i < columns)
                    {
                        nodes[i].Contacts.Add(SupportContact.WithStanding(wallSupport, new Vector3(0f, -1f, -1f), 1.5f));
                    }
                }

                return new SupportNetwork(nodes);
            }

            Dictionary<int, List<SupportContact>> PoleBelow(int piece, float support) => new Dictionary<int, List<SupportContact>>
            {
                [piece] = new List<SupportContact> { SupportContact.WithStanding(support, Vector3.down * 0.5f, 1.6f) }
            };

            SupportNetwork slope = Slope(1, 8, wood, 100f);
            float[] support = slope.Solve();
            Console.WriteLine("     wood slope: " + string.Join(" ", support.Select(s => s.ToString("F0"))));
            Expect("wooden slope: low pieces hold, high ones fall", slope.IsStable(0, support[0]) && slope.IsStable(2, support[2]) && !slope.IsStable(7, support[7]));
            Expect("wooden slope: support falls with height", Enumerable.Range(1, 7).All(i => support[i] < support[i - 1]));
            float[] helped = slope.SolveWith(support, PoleBelow(5, 60f), new[] { 5 });
            Expect("a log helps the piece above it and the next ones", slope.IsStable(5, helped[5]) && helped[7] > support[7] * 2f);
            Expect("a pole never makes anything weaker", helped.Zip(support, (after, before) => after >= before).All(isBetter => isBetter));
            Expect("shortage counts the falling pieces", slope.ShortageOf(0, support[0]) == 0f && slope.ShortageOf(7, support[7]) > 1f);

            SupportNetwork stoneSlope = Slope(1, 8, stone, 100f);
            float[] stoneSupport = stoneSlope.Solve();
            Expect("a log cannot carry stone", stoneSlope.SolveWith(stoneSupport, PoleBelow(5, 60f), new[] { 5 }).Where((s, i) => stoneSlope.IsStable(i, s)).Count() == 0);
            float[] ironSupport = stoneSlope.SolveWith(stoneSupport, PoleBelow(5, 1200f), new[] { 5 });
            Console.WriteLine("     stone slope with iron pole: " + string.Join(" ", ironSupport.Select(s => s.ToString("F0"))));
            Expect("an iron pole carries stone, but hardly down the slope", stoneSlope.IsStable(5, ironSupport[5]) && stoneSlope.IsStable(6, ironSupport[6]) && !stoneSlope.IsStable(4, ironSupport[4]));

            // Between two walls: the middle gets the average of both sides.
            SupportNode middle = new SupportNode(stone);
            middle.Contacts.Add(SupportContact.WithStanding(1000f, Vector3.left, 2.1f));
            Expect("one side alone is weak", new SupportNetwork(new[] { middle }).Solve()[0] < 310f);
            middle.Contacts.Add(SupportContact.WithStanding(1000f, Vector3.right, 2.1f));
            Expect("two sides carry together", Mathf.Abs(new SupportNetwork(new[] { middle }).Solve()[0] - 790f) < 1f);
            Expect("on the ground is full support", new SupportNetwork(new[] { new SupportNode(stone) { IsOnGround = true } }).Solve()[0] == 2000f);

            SupportNetwork large = Slope(20, 20, stone, 1000f);
            System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
            float[] largeSupport = large.Solve();
            long firstTime = stopwatch.ElapsedMilliseconds;
            for (int i = 0; i < 50; i++)
            {
                large.SolveWith(largeSupport, PoleBelow(210, 1200f), new[] { 210 });
            }

            Console.WriteLine($"     400 roof pieces: {firstTime} ms, and {(stopwatch.ElapsedMilliseconds - firstTime) / 50f:F1} ms for each pole that is tried");
        }

        private static void CheckCutViews()
        {
            List<TilePart> parts = new List<TilePart> { new TilePart(Square(Vector2.zero, 1f, 0f), Vector2.zero) };
            foreach (CutView view in new[] { CutView.Above, CutView.Side, CutView.Front })
            {
                FloorShapeSerializer.Deserialize(FloorShapeSerializer.Serialize(parts, view), out CutView loaded);
                Expect($"cut seen from {view} is saved", loaded == view);
            }
        }

        private static ConvexPolygon Footprint(CoursePiece piece, float thickness)
        {
            Vector2 along = piece.Direction * (piece.Length * 0.5f);
            Vector2 across = new Vector2(-piece.Direction.y, piece.Direction.x) * (thickness * 0.5f);
            return new ConvexPolygon(new[] { piece.Centre - along - across, piece.Centre + along - across, piece.Centre + along + across, piece.Centre - along + across }, new EdgeKind[4]);
        }

        private static bool CourseOverlaps(List<CoursePiece> row, float thickness)
        {
            List<ConvexPolygon> footprints = row.ConvertAll(piece => Footprint(piece, thickness));
            return footprints.Where((first, i) => footprints.Skip(i + 1).Any(second => (first.IntersectedWith(second)?.Area ?? 0f) > 0.002f)).Any();
        }

        private static void DrawCourse(string outputFolder, string name, List<WallSegment> walls, List<CoursePiece> row, float thickness)
        {
            List<PlannedTile> tiles = row.ConvertAll(piece => new PlannedTile(new[] { new TilePart(Footprint(piece, thickness), Vector2.zero) }, false, Vector2.zero));
            Draw(System.IO.Path.Combine(outputFolder, name + ".png"), walls, new FloorPlan(FloorPlanStatus.Ready, tiles, null), new List<ConvexPolygon>());
        }

        private static bool HasOverlap(FloorPlan plan)
        {
            List<ConvexPolygon> polygons = plan.Tiles.SelectMany(t => t.Parts).Select(p => p.Polygon).ToList();
            return polygons.Where((first, i) => polygons.Skip(i + 1).Any(second => (first.IntersectedWith(second)?.Area ?? 0f) > 0.002f)).Any();
        }

        private static float UpwardArea(MeshData mesh, float steepest = 0.9f) => Triangles(mesh).Where(t => TriangleNormal(t).y > steepest * TriangleNormal(t).magnitude).Sum(t => TriangleNormal(t).magnitude * 0.5f);

        private static float Volume(MeshData mesh) => Triangles(mesh).Sum(t => Vector3.Dot(t[0], Vector3.Cross(t[1], t[2])) / 6f);

        private static Vector3 TriangleNormal(Vector3[] t) => Vector3.Cross(t[1] - t[0], t[2] - t[0]);

        private static IEnumerable<Vector3[]> Triangles(MeshData mesh)
        {
            List<int> indexes = mesh.Submeshes.SelectMany(s => s).ToList();
            for (int i = 0; i < indexes.Count; i += 3)
            {
                yield return new[] { mesh.Vertices[indexes[i]].Position, mesh.Vertices[indexes[i + 1]].Position, mesh.Vertices[indexes[i + 2]].Position };
            }
        }

        private static MeshData Box(float half, float halfHeight)
        {
            MeshData mesh = new MeshData();
            mesh.Submeshes.Add(new List<int>());
            foreach (Vector3 normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 side = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 other = Vector3.Cross(normal, side);
                int first = mesh.Vertices.Count;
                foreach (Vector3 corner in new[] { normal - side - other, normal + side - other, normal + side + other, normal - side + other })
                {
                    Vector3 position = new Vector3(corner.x * half, corner.y * halfHeight, corner.z * half);
                    mesh.Vertices.Add(new MeshVertex { Position = position, PiecePosition = position, Normal = normal });
                }

                mesh.Submeshes[0].AddRange(new[] { 0, 1, 2, 0, 2, 3 }.Select(i => first + i));
            }

            return mesh;
        }

        private static ConvexPolygon Square(Vector2 centre, float size, float degrees)
        {
            Vector2[] points = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) }.Select(p => centre + Turn(p * size * 0.5f, degrees)).ToArray();
            return new ConvexPolygon(points, new EdgeKind[4]);
        }

        private static Vector2 Turn(Vector2 p, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2((p.x * Mathf.Cos(a)) - (p.y * Mathf.Sin(a)), (p.x * Mathf.Sin(a)) + (p.y * Mathf.Cos(a)));
        }

        private static List<WallSegment> RegularPolygon(int count, float side, Vector2 centre, float turn)
        {
            float radius = side / (2f * Mathf.Sin(Mathf.PI / count));
            Vector2 Corner(int i) => centre + (radius * new Vector2(Mathf.Cos((i * 2f * Mathf.PI / count) + turn), Mathf.Sin((i * 2f * Mathf.PI / count) + turn)));
            return Enumerable.Range(0, count).Select(i => new WallSegment(Corner(i), Corner(i + 1))).ToList();
        }

        private static List<WallSegment> Loop(params (float X, float Y)[] corners)
        {
            return corners.SelectMany((c, i) =>
            {
                Vector2 start = new Vector2(c.X, c.Y);
                Vector2 end = new Vector2(corners[(i + 1) % corners.Length].X, corners[(i + 1) % corners.Length].Y);
                int pieces = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(start, end) / 2f));
                return Enumerable.Range(0, pieces).Select(p => new WallSegment(Vector2.Lerp(start, end, p / (float)pieces), Vector2.Lerp(start, end, (p + 1f) / pieces)));
            }).ToList();
        }

        private static List<WallSegment> Turned(List<WallSegment> walls, float degrees) => walls.ConvertAll(w => new WallSegment(Turn(w.Start, degrees), Turn(w.End, degrees)));

        private static List<WallSegment> WithGaps(List<WallSegment> walls, float gap) => walls.ConvertAll(w => new WallSegment(Vector2.MoveTowards(w.Start, w.End, gap), w.End));

        private static void Expect(string name, bool isTrue)
        {
            // Some checks run at the same time.
            lock (ResultLock)
            {
                Console.WriteLine((isTrue ? "ok   " : "FAIL ") + name);
                _failureCount += isTrue ? 0 : 1;
            }
        }

        private static void Draw(string path, List<WallSegment> walls, FloorPlan plan, List<ConvexPolygon> existing)
        {
            float minX = walls.Min(w => Mathf.Min(w.Start.x, w.End.x)) - 0.5f;
            float minY = walls.Min(w => Mathf.Min(w.Start.y, w.End.y)) - 0.5f;
            PointF P(Vector2 v) => new PointF((v.x - minX) * 50f, 500f - ((v.y - minY) * 50f));
            using (Bitmap bitmap = new Bitmap(520, 520))
            using (System.Drawing.Graphics graphics = System.Drawing.Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(System.Drawing.Color.White);
                System.Random random = new System.Random(1);
                foreach (ConvexPolygon floor in existing)
                {
                    graphics.FillPolygon(Brushes.Gray, floor.Points.Select(P).ToArray());
                }

                foreach (PlannedTile tile in plan.Tiles)
                {
                    System.Drawing.Color colour = tile.IsWhole ? System.Drawing.Color.BurlyWood : System.Drawing.Color.FromArgb(random.Next(90, 250), random.Next(130, 250), random.Next(90, 250));
                    foreach (TilePart part in tile.Parts)
                    {
                        graphics.FillPolygon(new SolidBrush(colour), part.Polygon.Points.Select(P).ToArray());
                        graphics.DrawPolygon(new Pen(System.Drawing.Color.FromArgb(70, 0, 0, 0)), part.Polygon.Points.Select(P).ToArray());
                    }
                }

                foreach (WallSegment wall in walls)
                {
                    graphics.DrawLine(new Pen(System.Drawing.Color.Firebrick, 3f), P(wall.Start), P(wall.End));
                }

                bitmap.Save(path);
            }
        }
    }
}
