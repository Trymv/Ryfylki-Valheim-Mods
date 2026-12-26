using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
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
