using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>What is left of one wall around doors and windows. Nothing when they fill all of it.</summary>
    internal sealed class WallWithHoles
    {
        public List<PlannedPiece> Pieces { get; set; } = new List<PlannedPiece>();

        public List<PreviewFace> Faces { get; set; } = new List<PreviewFace>();
    }

    /// <summary>Turns a planned row of walls into pieces in the world.</summary>
    internal static class WallRowLayout
    {
        public const int StepsPerPiece = 4;
        private const float ThinnestCornerStone = 0.6f;

        public static CourseSettings SettingsFor(WallShape wall, float height, int scrollSteps)
        {
            int step = (int)Mathf.Repeat(scrollSteps, StepsPerPiece);
            int row = Mathf.FloorToInt((height / wall.Height) + 0.01f);
            int fullTurns = Mathf.FloorToInt(scrollSteps / (float)StepsPerPiece);
            return new CourseSettings
            {
                PieceLength = wall.Length,
                CornerThickness = wall.Thickness >= ThinnestCornerStone ? wall.Thickness : 0f,
                Shift = wall.Length * step / StepsPerPiece,
                IsCornerSwapped = (int)Mathf.Repeat(row + fullTurns, 2f) == 1
            };
        }

        public static PlannedPiece ToPiece(CoursePiece piece, WallShape wall, FloorFrame frame)
        {
            Quaternion rotation = frame.Rotation * Quaternion.Euler(
                0f, Vector3.SignedAngle(wall.End - wall.Start, ToWorldDirection(piece), Vector3.up), 0f);
            Vector3 centre = wall.Centre + (Vector3.up * wall.Bottom);
            Vector3 position = frame.ToWorld(piece.Centre) - (rotation * centre);
            bool isWhole = piece.Length >= wall.Length - 0.02f;
            return new PlannedPiece(position, rotation, isWhole ? null : new[] { UsedPart(piece, wall) });
        }

        public static Vector3 ToWorldDirection(CoursePiece piece) => new Vector3(piece.Direction.x, 0f, piece.Direction.y);

        public static IEnumerable<PreviewFace> FacesOf(CoursePiece piece, WallShape wall, FloorFrame frame)
        {
            Vector2 half = piece.Direction * (piece.Length * 0.5f);
            return PreviewFaces.ForWall(
                frame.ToWorld(piece.Centre - half), frame.ToWorld(piece.Centre + half), wall.Thickness, wall.Height);
        }

        /// <summary>Holes are cut as seen from the front, so the wall must lie along the x axis of the piece.</summary>
        public static bool CanHaveHoles(WallShape wall) => wall.IsRectangular && Mathf.Abs(wall.End.z - wall.Start.z) < 0.01f;

        public static WallWithHoles CutHoles(CoursePiece piece, WallShape wall, FloorFrame frame, IReadOnlyList<StandingWall> holes)
        {
            const float SmallestRestArea = 0.01f;
            PlannedPiece whole = ToPiece(piece, wall, frame);
            if (holes.Count == 0)
            {
                return new WallWithHoles { Pieces = { whole }, Faces = FacesOf(piece, wall, frame).ToList() };
            }

            Quaternion toPiece = Quaternion.Inverse(whole.Rotation);
            Vector2 ToFront(Vector3 point) => toPiece * (point - whole.Position);
            ConvexPolygon Upright(Vector3 start, Vector3 end, float bottom, float top, EdgeKind edges)
            {
                float first = ToFront(start).x;
                float second = ToFront(end).x;
                return ConvexPolygon.Rectangle(new Vector2(Mathf.Min(first, second), bottom), new Vector2(Mathf.Max(first, second), top), edges);
            }

            Vector2 half = piece.Direction * (piece.Length * 0.5f);
            bool isShortened = piece.Length < wall.Length - 0.02f;
            IEnumerable<ConvexPolygon> rest = new[]
            {
                Upright(frame.ToWorld(piece.Centre - half), frame.ToWorld(piece.Centre + half), wall.Bottom, wall.Top, isShortened ? EdgeKind.RoomBoundary : EdgeKind.TileBorder)
            };
            foreach (ConvexPolygon hole in holes.Select(standing => Upright(
                standing.Start, standing.End, standing.Bottom - whole.Position.y, standing.Top - whole.Position.y, EdgeKind.RoomBoundary)))
            {
                rest = rest.SelectMany(polygon => polygon.Without(hole, SmallestRestArea)).ToList();
            }

            // The model is moved along the wall in the same way as for a wall that is only shortened.
            float shift = isShortened ? UsedPart(piece, wall).ModelOffset.x : 0f;
            List<TilePart> parts = rest.Select(polygon => new TilePart(polygon, new Vector2(shift, 0f))).ToList();
            if (parts.Count == 0)
            {
                return new WallWithHoles();
            }

            float outside = wall.Start.z + (wall.Thickness * 0.5f);
            Vector3 inward = whole.Rotation * (Vector3.back * wall.Thickness);
            return new WallWithHoles
            {
                Pieces = { new PlannedPiece(whole.Position, whole.Rotation, parts, CutView.Front) },
                Faces = parts.SelectMany(part => PreviewFaces.ForUprightShape(
                    part.Polygon.Points.Select(corner => whole.Position + (whole.Rotation * new Vector3(corner.x, corner.y, outside))).ToList(), inward)).ToList()
            };
        }

        /// <summary>The used part in the coordinates of the piece, which stands in the middle of that part.</summary>
        private static TilePart UsedPart(CoursePiece piece, WallShape wall)
        {
            Vector2 along = PieceShapeSource.SeenFromAbove(wall.End - wall.Start).normalized;
            Vector2 across = new Vector2(-along.y, along.x) * (wall.Thickness * 0.5f);
            Vector2 centre = PieceShapeSource.SeenFromAbove(wall.Centre);
            Vector2 from = centre - (along * (piece.Length * 0.5f));
            Vector2 to = centre + (along * (piece.Length * 0.5f));
            float half = wall.Length * 0.5f;
            EdgeKind startEdge = piece.From > -half + 0.01f ? EdgeKind.RoomBoundary : EdgeKind.TileBorder;
            EdgeKind endEdge = piece.To < half - 0.01f ? EdgeKind.RoomBoundary : EdgeKind.TileBorder;
            ConvexPolygon polygon = new ConvexPolygon(
                new[] { from - across, to - across, to + across, from + across },
                new[] { EdgeKind.TileBorder, endEdge, EdgeKind.TileBorder, startEdge });
            return new TilePart(polygon, along * (-(piece.From + piece.To) * 0.5f));
        }
    }
}
