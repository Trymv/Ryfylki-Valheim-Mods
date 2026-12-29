using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Plans a new row of walls in place of an old one. Doors, windows and pointed walls stay. When the new piece
    /// has another height, several rows are swapped together.
    /// </summary>
    internal static class WallSwapper
    {
        private const int MostRowsTogether = 4;
        private const float SameHeightTolerance = 0.15f;
        private const float LargestHeightError = 0.03f;
        private const float LargestLengthDifference = 1.1f;
        private const float LargestDistanceToRow = 0.35f;
        private const float LargestAngleToRow = 30f;

        public static BuildPlan Plan(FillRequest request)
        {
            WallShape wall = request.HeldShape.Wall;
            BuildingSite site = new BuildingSite(request.TargetPiece.transform.position);
            StandingWall target = site.TargetWall(request);
            if (target == null || !target.IsRectangular)
            {
                return BuildPlan.Refused("Look at a normal wall. Walls cut to fit under a roof cannot be swapped.");
            }

            int rowCount = RowsNeeded(target.Shape.Height, wall.Height);
            if (rowCount == 0)
            {
                return BuildPlan.Refused($"This wall is {target.Shape.Height:0.##} m high, and the new one is {wall.Height:0.##} m. They do not fit together.");
            }

            FloorFrame frame = new FloorFrame(new Vector3(target.Middle.x, target.Bottom, target.Middle.z), Quaternion.identity);
            WalledRoom room = RoomSearch.Find(request, WallsBetween(site, target.Bottom, target.Top), frame, target);
            List<WallSegment> lines = room != null
                ? SidesOf(room.Boundary)
                : Foundation.ConnectedRuns(RowAt(site, target.Bottom, target.Shape.Height), target, frame);
            List<List<StandingWall>> rows = FindRows(site, target, lines, frame, rowCount);
            if (rows == null)
            {
                return BuildPlan.Refused($"The new wall is {wall.Height:0.##} m high, so it needs {rowCount} complete rows on top of each other.");
            }

            List<StandingWall> old = rows.SelectMany(row => row).ToList();
            if (old.TrueForAll(standing => PieceSwapper.IsHeldKind(request, standing.Piece)))
            {
                return PieceSwapper.RefusedAsSame();
            }

            return PlanRows(request, site, old, frame.AtHeight(old.Min(standing => standing.Bottom)), settings => room != null
                ? WallCoursePlanner.Plan(room.Boundary, settings)
                : lines.SelectMany(line => WallCoursePlanner.PlanOpen(line, settings)).ToList());
        }

        /// <summary>All walls, doors and windows of one storey around the room of the wall the player looks at.</summary>
        public static List<Piece> WholeRow(FillRequest request)
        {
            BuildingSite site = new BuildingSite(request.TargetPiece.transform.position);
            StandingWall target = site.TargetWall(request);
            if (target == null)
            {
                return null;
            }

            float middle = (target.Bottom + target.Top) * 0.5f;
            FloorFrame frame = new FloorFrame(new Vector3(target.Middle.x, target.Bottom, target.Middle.z), Quaternion.identity);
            List<StandingWall> row = site.Walls.Where(wall => wall.Bottom < middle && wall.Top > middle).ToList();
            WalledRoom room = RoomSearch.Find(request, row, frame, target);
            List<WallSegment> lines = room != null ? SidesOf(room.Boundary) : Foundation.ConnectedRuns(row, target, frame);
            return row.Where(wall => wall == target || lines.Exists(line => IsOnLine(wall.ToSegment(frame), line)))
                .Select(wall => wall.Piece)
                .ToList();
        }

        private static BuildPlan PlanRows(
            FillRequest request,
            BuildingSite site,
            List<StandingWall> old,
            FloorFrame frame,
            System.Func<CourseSettings, List<CoursePiece>> createRow)
        {
            WallShape wall = request.HeldShape.Wall;
            int newRowCount = Mathf.RoundToInt((old.Max(standing => standing.Top) - frame.Origin.y) / wall.Height);
            List<PlannedPiece> pieces = new List<PlannedPiece>();
            List<PreviewFace> faces = new List<PreviewFace>();
            for (int i = 0; i < newRowCount; i++)
            {
                float bottom = frame.Origin.y + (i * wall.Height);
                FloorFrame rowFrame = frame.AtHeight(bottom);
                List<StandingWall> staying = WallsBetween(site, bottom, bottom + wall.Height, false).Except(old).ToList();

                // Doors and windows that are lower than the row get a hole, so the wall above and below them is built too.
                List<StandingWall> low = staying.FindAll(standing => WallRowLayout.CanHaveHoles(wall) && !IsWholeHeight(standing, bottom, bottom + wall.Height));
                List<CoursePiece> row = createRow(WallRowLayout.SettingsFor(wall, bottom, request.ScrollSteps))
                    .SelectMany(piece => WithoutStaying(piece, staying.Except(low), frame))
                    .ToList();
                foreach (CoursePiece piece in row)
                {
                    WallWithHoles holed = WallRowLayout.CutHoles(piece, wall, rowFrame, low.FindAll(standing => IsInside(standing.ToSegment(frame), piece)));
                    pieces.AddRange(holed.Pieces);
                    faces.AddRange(holed.Faces);
                }
            }

            return PieceSwapper.Finish(old.ConvertAll(standing => standing.Piece), pieces, faces);
        }

        /// <summary>The fewest old rows that are exactly as high as one or more new rows. Zero when there are none.</summary>
        private static int RowsNeeded(float oldHeight, float newHeight)
        {
            return Enumerable.Range(1, MostRowsTogether).FirstOrDefault(count =>
            {
                float newRows = count * oldHeight / newHeight;
                return Mathf.Round(newRows) >= 1f && Mathf.Abs(newRows - Mathf.Round(newRows)) < LargestHeightError;
            });
        }

        private static List<List<StandingWall>> FindRows(
            BuildingSite site, StandingWall target, List<WallSegment> lines, FloorFrame frame, int rowCount)
        {
            float height = target.Shape.Height;
            List<StandingWall> RowNumber(int number) => RowAt(site, target.Bottom + (number * height), height)
                .FindAll(wall => lines.Exists(line => IsOnLine(wall.ToSegment(frame), line)));
            float length = LengthOf(RowNumber(0));
            bool IsComplete(int number)
            {
                float rowLength = LengthOf(RowNumber(number));
                return rowLength > 0f && Mathf.Abs(rowLength - length) < LargestLengthDifference;
            }

            // Counted from the bottom, so the rows of a whole wall pair up evenly wherever the player looks.
            int rowsBelow = 0;
            while (rowsBelow < 50 && IsComplete(-rowsBelow - 1))
            {
                rowsBelow++;
            }

            int first = -(rowsBelow % rowCount);
            while (first > -rowsBelow && !IsComplete(first + rowCount - 1))
            {
                first--;
            }

            List<int> numbers = Enumerable.Range(first, rowCount).ToList();
            return numbers.TrueForAll(IsComplete) ? numbers.ConvertAll(RowNumber) : null;
        }

        private static float LengthOf(List<StandingWall> row) => row.Sum(wall => Vector3.Distance(wall.Start, wall.End));

        private static List<StandingWall> RowAt(BuildingSite site, float bottom, float height)
        {
            return site.Walls
                .Where(wall => wall.IsRectangular && !wall.Shape.IsDoor)
                .Where(wall => Mathf.Abs(wall.Bottom - bottom) < SameHeightTolerance && Mathf.Abs(wall.Top - bottom - height) < SameHeightTolerance)
                .ToList();
        }

        /// <param name="isWholeHeight">True for walls that fill the whole height, false for all that reach into it.</param>
        private static IEnumerable<StandingWall> WallsBetween(BuildingSite site, float bottom, float top, bool isWholeHeight = true)
        {
            return site.Walls.Where(wall => isWholeHeight
                ? IsWholeHeight(wall, bottom, top)
                : wall.Bottom < top - SameHeightTolerance && wall.Top > bottom + SameHeightTolerance);
        }

        private static bool IsWholeHeight(StandingWall wall, float bottom, float top)
        {
            return wall.Bottom < bottom + SameHeightTolerance && wall.Top > top - SameHeightTolerance;
        }

        private static List<WallSegment> SidesOf(IReadOnlyList<Vector2> boundary)
        {
            return boundary.Select((corner, i) => new WallSegment(corner, boundary[(i + 1) % boundary.Count])).ToList();
        }

        private static bool IsOnLine(WallSegment wall, WallSegment line)
        {
            return IsParallel(wall.End - wall.Start, line.End - line.Start)
                && PolygonMath.DistanceToSegment(line.Start, line.End, (wall.Start + wall.End) * 0.5f) < LargestDistanceToRow;
        }

        private static bool IsParallel(Vector2 first, Vector2 second)
        {
            float angle = Vector2.Angle(first, second);
            return angle < LargestAngleToRow || angle > 180f - LargestAngleToRow;
        }

        private static IEnumerable<CoursePiece> WithoutStaying(CoursePiece piece, IEnumerable<StandingWall> staying, FloorFrame frame)
        {
            WallSegment line = LineOf(piece);
            IEnumerable<CoursePiece> rest = new[] { piece };
            foreach (WallSegment wall in staying.Select(standing => standing.ToSegment(frame)).Where(wall => IsBeside(wall, line)))
            {
                rest = rest.SelectMany(part => part.Without(wall.Start, wall.End)).ToList();
            }

            return rest;
        }

        private static WallSegment LineOf(CoursePiece piece)
        {
            Vector2 half = piece.Direction * (piece.Length * 0.5f);
            return new WallSegment(piece.Centre - half, piece.Centre + half);
        }

        private static bool IsInside(WallSegment wall, CoursePiece piece)
        {
            const float SmallestOverlap = 0.03f;
            float first = Vector2.Dot(wall.Start - piece.Centre, piece.Direction);
            float second = Vector2.Dot(wall.End - piece.Centre, piece.Direction);
            float half = (piece.Length * 0.5f) - SmallestOverlap;
            return IsBeside(wall, LineOf(piece)) && Mathf.Min(first, second) < half && Mathf.Max(first, second) > -half;
        }

        private static bool IsBeside(WallSegment wall, WallSegment line)
        {
            Vector2 direction = (line.End - line.Start).normalized;
            float distance = Mathf.Abs(PolygonMath.Cross(direction, ((wall.Start + wall.End) * 0.5f) - line.Start));
            return IsParallel(wall.End - wall.Start, direction) && distance < LargestDistanceToRow;
        }
    }
}
