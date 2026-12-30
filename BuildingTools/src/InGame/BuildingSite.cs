using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>A wall in the world.</summary>
    internal sealed class StandingWall
    {
        private readonly CutPiece _slopingCut;

        public StandingWall(Piece piece, WallShape shape)
        {
            Piece = piece;
            Shape = shape;
            _slopingCut = piece.GetComponent<CutPiece>();
            _slopingCut = _slopingCut != null && _slopingCut.View == CutView.Front ? _slopingCut : null;
            (Vector3 start, Vector3 end) = UsedLine(piece, shape);
            Start = piece.transform.TransformPoint(start);
            End = piece.transform.TransformPoint(end);
        }

        public Piece Piece { get; }

        public WallShape Shape { get; }

        public Vector3 Start { get; }

        public Vector3 End { get; }

        public Vector3 Middle => (Start + End) * 0.5f;

        public float Bottom => Piece.transform.position.y + (_slopingCut == null
            ? Shape.Bottom
            : CornersOf(_slopingCut).Min(corner => corner.y));

        public float Top => Piece.transform.position.y + (_slopingCut == null
            ? Shape.Top
            : CornersOf(_slopingCut).Max(corner => corner.y));

        /// <summary>False when the top is not level, so nothing can be built on it.</summary>
        public bool IsRectangular => Shape.IsRectangular && (_slopingCut == null || HasLevelTop());

        /// <summary>The corners in the world of what is left of a wall under a sloping roof. Null for other walls.</summary>
        public IEnumerable<List<Vector3>> SlopingParts => _slopingCut?.Parts.Select(part =>
            part.Polygon.Points.Select(corner => Piece.transform.TransformPoint(new Vector3(corner.x, corner.y, Shape.Start.z))).ToList());

        /// <summary>The corners in the world, seen from the front.</summary>
        public IEnumerable<List<Vector3>> Outlines
        {
            get
            {
                Vector3 bottom = Vector3.up * Shape.Bottom;
                Vector3 top = Vector3.up * Shape.Top;
                return SlopingParts ?? new[] { new List<Vector3> { Start + bottom, End + bottom, End + top, Start + top } };
            }
        }

        public WallSegment ToSegment(FloorFrame frame)
        {
            return new WallSegment(frame.ToPlan(Start), frame.ToPlan(End), Shape.Thickness * 0.5f);
        }

        /// <summary>A wall with a hole for a door is cut seen from the front too, but its top can still be whole.</summary>
        private bool HasLevelTop()
        {
            const float Tolerance = 0.02f;
            List<Vector2> corners = CornersOf(_slopingCut).ToList();
            float top = corners.Max(corner => corner.y);
            float width = corners.Max(corner => corner.x) - corners.Min(corner => corner.x);
            float levelWidth = _slopingCut.Parts.Select(part => part.Polygon)
                .SelectMany(polygon => polygon.Points.Select((point, i) => (Start: point, End: polygon.PointAfter(i))))
                .Where(edge => edge.Start.y > top - Tolerance && edge.End.y > top - Tolerance)
                .Sum(edge => Mathf.Abs(edge.End.x - edge.Start.x));
            return levelWidth > width - Tolerance;
        }

        private static IEnumerable<Vector2> CornersOf(CutPiece piece) => piece.Parts.SelectMany(part => part.Polygon.Points);

        /// <summary>A cut wall only stands on the part that is left.</summary>
        private static (Vector3 Start, Vector3 End) UsedLine(Piece piece, WallShape shape)
        {
            CutPiece cutPiece = piece.GetComponent<CutPiece>();
            if (cutPiece == null)
            {
                return (shape.Start, shape.End);
            }

            if (cutPiece.View == CutView.Front)
            {
                List<float> widths = CornersOf(cutPiece).Select(corner => corner.x).ToList();
                return (new Vector3(widths.Min(), 0f, shape.Start.z), new Vector3(widths.Max(), 0f, shape.Start.z));
            }

            Vector2 direction = PieceShapeSource.SeenFromAbove(shape.End - shape.Start).normalized;
            Vector2 middle = PieceShapeSource.SeenFromAbove(shape.Centre) + cutPiece.Parts[0].ModelOffset;
            List<float> positions = cutPiece.Parts
                .SelectMany(part => part.Polygon.Points)
                .Select(point => Vector2.Dot(point - middle, direction))
                .ToList();
            Vector2 start = middle + (direction * positions.Min());
            Vector2 end = middle + (direction * positions.Max());
            return (new Vector3(start.x, 0f, start.y), new Vector3(end.x, 0f, end.y));
        }
    }

    /// <summary>The built pieces around the held piece.</summary>
    internal sealed class BuildingSite
    {
        private const float SearchRadius = 40f;
        private const float SameHeightTolerance = 0.15f;
        private const float SamePlaceTolerance = 0.25f;
        private const float LargestDistanceToWallTop = 0.75f;
        private const int LargestStack = 100;

        public BuildingSite(Vector3 centre)
        {
            List<Piece> pieces = new List<Piece>();
            Piece.GetAllPiecesInRadius(centre, SearchRadius, pieces);

            // Pieces that were just removed stay in the list of the game until the end of the frame.
            pieces.RemoveAll(piece => !IsStanding(piece));
            Pieces = pieces;
            Walls = pieces
                .Select(piece => (Piece: piece, Shape: PieceShapeCatalog.ShapeOf(piece.gameObject).Wall))
                .Where(wall => wall.Shape != null)
                .Select(wall => new StandingWall(wall.Piece, wall.Shape))
                .ToList();
        }

        public IReadOnlyList<Piece> Pieces { get; }

        public static bool IsStanding(Piece piece)
        {
            ZNetView view = piece == null ? null : piece.GetComponent<ZNetView>();
            return view != null && view.IsValid();
        }

        public IReadOnlyList<StandingWall> Walls { get; }

        public StandingWall TargetWall(FillRequest request)
        {
            return request.TargetPiece == null
                ? null
                : Walls.FirstOrDefault(wall => wall.Piece == request.TargetPiece);
        }

        /// <summary>
        /// Height of the top of the wall the player looks at, including walls stacked on it. Without such a
        /// wall it is the wall top closest to the lower edge of the held piece. Null when there is none.
        /// </summary>
        public float? FindWallTop(StandingWall targetWall, float heldBottom)
        {
            if (targetWall != null)
            {
                return TopOfStack(targetWall);
            }

            List<float> closeTops = Walls
                .Where(wall => wall.IsRectangular)
                .Select(wall => wall.Top)
                .Where(top => Mathf.Abs(top - heldBottom) <= LargestDistanceToWallTop)
                .OrderBy(top => Mathf.Abs(top - heldBottom))
                .ToList();
            return closeTops.Count > 0 ? closeTops[0] : (float?)null;
        }

        public List<StandingWall> WallsWithTopAt(float height)
        {
            return Walls
                .Where(wall => wall.IsRectangular && Mathf.Abs(wall.Top - height) <= SameHeightTolerance)
                .ToList();
        }

        /// <summary>True when a wall already stands in the given space.</summary>
        public bool IsWallAt(Vector3 middle, Vector3 direction, float height)
        {
            return Walls.Any(wall => wall.Bottom < middle.y + height - SameHeightTolerance
                && wall.Top > middle.y + SameHeightTolerance
                && IsAlongWall(wall, middle, direction));
        }

        /// <summary>The wall at the bottom of the stack that the given wall is part of.</summary>
        public StandingWall LowestOfStack(StandingWall upperWall)
        {
            StandingWall lowest = upperWall;
            StandingWall next = WallBelow(lowest);
            for (int i = 0; i < LargestStack && next != null; i++)
            {
                lowest = next;
                next = WallBelow(lowest);
            }

            return lowest;
        }

        private StandingWall WallBelow(StandingWall upper)
        {
            return Walls.FirstOrDefault(wall => wall.IsRectangular
                && wall.Bottom < upper.Bottom - SameHeightTolerance
                && Mathf.Abs(wall.Top - upper.Bottom) <= SameHeightTolerance
                && IsAlongWall(wall, upper.Middle, upper.End - upper.Start));
        }

        private float TopOfStack(StandingWall lowestWall)
        {
            StandingWall highest = lowestWall;
            StandingWall next = WallOnTopOf(highest);
            for (int i = 0; i < LargestStack && next != null; i++)
            {
                highest = next;
                next = WallOnTopOf(highest);
            }

            return highest.Top;
        }

        private StandingWall WallOnTopOf(StandingWall lower)
        {
            return Walls.FirstOrDefault(wall => wall.IsRectangular
                && wall.Top > lower.Top + SameHeightTolerance
                && Mathf.Abs(wall.Bottom - lower.Top) <= SameHeightTolerance
                && IsAlongWall(wall, lower.Middle, lower.End - lower.Start));
        }

        private static bool IsAlongWall(StandingWall wall, Vector3 position, Vector3 direction)
        {
            const float LargestAngle = 30f;
            Vector2 start = PieceShapeSource.SeenFromAbove(wall.Start);
            Vector2 end = PieceShapeSource.SeenFromAbove(wall.End);
            float angle = Vector2.Angle(end - start, PieceShapeSource.SeenFromAbove(direction));
            bool isParallel = angle < LargestAngle || angle > 180f - LargestAngle;
            return isParallel
                && PolygonMath.DistanceToSegment(start, end, PieceShapeSource.SeenFromAbove(position)) <= SamePlaceTolerance;
        }
    }
}
