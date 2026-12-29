using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans the four sides of a chimney in rows of walls, with holes for the fire and the smoke.</summary>
    internal sealed class ChimneyWalls
    {
        private const float SmallestRestArea = 0.01f;
        private const float ThinnestRest = 0.04f;
        private const float SameHeightTolerance = 0.01f;

        private readonly WallShape _wall;
        private readonly IReadOnlyList<Vector2> _boundary;
        private readonly FloorFrame _frame;
        private readonly List<List<ConvexPolygon>> _holes;
        private readonly List<PlannedPiece> _pieces = new List<PlannedPiece>();
        private readonly List<PreviewFace> _faces = new List<PreviewFace>();

        /// <param name="holes">For every side of the boundary, seen from the front.</param>
        public ChimneyWalls(WallShape wall, IReadOnlyList<Vector2> boundary, FloorFrame frame, List<List<Rect>> holes)
        {
            _wall = wall;
            _boundary = boundary;
            _frame = frame;
            _holes = holes.ConvertAll(side => side.ConvertAll(hole => ConvexPolygon.Rectangle(hole.min, hole.max, EdgeKind.RoomBoundary)));
        }

        /// <summary>From the bottom to the top.</summary>
        public IReadOnlyList<PlannedPiece> Pieces => _pieces;

        public IReadOnlyList<PreviewFace> Faces => _faces;

        public static bool CanCut(WallShape wall) => Mathf.Abs(wall.End.z - wall.Start.z) < 0.01f;

        /// <summary>Walls that already stand there become a part of the chimney, and only the space around them is filled.</summary>
        public void Plan(IReadOnlyCollection<StandingWall> standingWalls, float height)
        {
            for (int side = 0; side < _boundary.Count; side++)
            {
                _holes[side].AddRange(OutlinesAlong(side, standingWalls));
            }

            int rowCount = Mathf.CeilToInt((height / _wall.Height) - SameHeightTolerance);
            for (int row = 0; row < rowCount; row++)
            {
                float rowBottom = row * _wall.Height;
                FloorFrame rowFrame = _frame.AtHeight(_frame.Origin.y + rowBottom);
                foreach (CoursePiece piece in WallCoursePlanner.Plan(_boundary, WallRowLayout.SettingsFor(_wall, rowFrame.Origin.y, 0)))
                {
                    Add(piece, rowBottom, rowFrame);
                }
            }
        }

        private IEnumerable<ConvexPolygon> OutlinesAlong(int side, IEnumerable<StandingWall> standingWalls)
        {
            Vector2 direction = DirectionOf(side);

            // A little larger than the wall, so that no thin strips are built next to it.
            const float Margin = 0.03f;
            foreach (StandingWall wall in standingWalls.Where(wall => IsAlong(side, wall)))
            {
                float first = Vector2.Dot(_frame.ToPlan(wall.Start) - _boundary[side], direction);
                float second = Vector2.Dot(_frame.ToPlan(wall.End) - _boundary[side], direction);
                float bottom = wall.Bottom - _frame.Origin.y;
                float top = wall.Top - _frame.Origin.y;
                if (wall.IsRectangular)
                {
                    yield return ConvexPolygon.Rectangle(
                        new Vector2(Mathf.Min(first, second) - Margin, bottom - Margin), new Vector2(Mathf.Max(first, second) + Margin, top + Margin), EdgeKind.RoomBoundary);
                }
            }
        }

        /// <summary>Walls with a sloping top do not count, so the chimney is built through them.</summary>
        private bool IsAlong(int side, StandingWall wall)
        {
            const float LargestDistance = 0.25f;
            Vector2 direction = DirectionOf(side);
            return Mathf.Abs(PolygonMath.Cross(direction, _frame.ToPlan(wall.Start) - _boundary[side])) < LargestDistance
                && Mathf.Abs(PolygonMath.Cross(direction, _frame.ToPlan(wall.End) - _boundary[side])) < LargestDistance;
        }

        private Vector2 DirectionOf(int side) => (_boundary[(side + 1) % _boundary.Count] - _boundary[side]).normalized;

        private void Add(CoursePiece piece, float rowBottom, FloorFrame rowFrame)
        {
            int side = SideOf(piece);
            float middle = Vector2.Dot(piece.Centre - _boundary[side], piece.Direction);
            float half = piece.Length * 0.5f;
            Rect area = Rect.MinMaxRect(middle - half, rowBottom, middle + half, rowBottom + _wall.Height);
            ConvexPolygon whole = ConvexPolygon.Rectangle(area.min, area.max, EdgeKind.TileBorder);
            List<ConvexPolygon> holes = _holes[side].FindAll(hole => (whole.IntersectedWith(hole)?.Area ?? 0f) > SmallestRestArea);
            if (holes.Count == 0)
            {
                _pieces.Add(WallRowLayout.ToPiece(piece, _wall, rowFrame));
                _faces.AddRange(WallRowLayout.FacesOf(piece, _wall, rowFrame));
                return;
            }

            IEnumerable<ConvexPolygon> rest = new[] { whole };
            rest = holes.Aggregate(rest, (parts, hole) => parts.SelectMany(part =>
                part.Without(hole, SmallestRestArea)).ToList());
            List<ConvexPolygon> remaining = rest.Where(part => part.Thickness() > ThinnestRest).ToList();
            if (remaining.Count > 0)
            {
                _pieces.AddRange(LooseParts(remaining).Select(parts => WithHoles(piece, middle, rowBottom, rowFrame, parts)));
                _faces.AddRange(remaining.SelectMany(part => FacesOf(part, side)));
            }
        }

        private int SideOf(CoursePiece piece)
        {
            return Enumerable.Range(0, _boundary.Count)
                .OrderByDescending(side => Vector2.Dot(DirectionOf(side), piece.Direction))
                .First();
        }

        /// <summary>A stone with a hole through the middle becomes two stones, or the game would not see what they rest on.</summary>
        private static List<List<ConvexPolygon>> LooseParts(List<ConvexPolygon> parts)
        {
            List<List<ConvexPolygon>> groups = new List<List<ConvexPolygon>>();
            foreach (ConvexPolygon part in parts)
            {
                List<List<ConvexPolygon>> touching = groups.FindAll(group => group.Exists(other => AreTouching(part, other)));
                groups.RemoveAll(touching.Contains);
                groups.Add(touching.SelectMany(group => group).Append(part).ToList());
            }

            return groups;
        }

        /// <summary>All parts are level rectangles. Meeting in a corner is not enough.</summary>
        private static bool AreTouching(ConvexPolygon first, ConvexPolygon second)
        {
            const float ShortestSharedSide = 0.05f;
            float width = Mathf.Min(first.Points.Max(point => point.x), second.Points.Max(point => point.x))
                - Mathf.Max(first.Points.Min(point => point.x), second.Points.Min(point => point.x));
            float height = Mathf.Min(first.Points.Max(point => point.y), second.Points.Max(point => point.y))
                - Mathf.Max(first.Points.Min(point => point.y), second.Points.Min(point => point.y));
            return Mathf.Min(width, height) > -SameHeightTolerance && Mathf.Max(width, height) > ShortestSharedSide;
        }

        /// <summary>
        /// The piece stands in the middle of what is left, because the game measures from there what it rests on.
        /// </summary>
        private PlannedPiece WithHoles(CoursePiece piece, float middle, float rowBottom, FloorFrame rowFrame, List<ConvexPolygon> parts)
        {
            Vector3 modelDirection = (_wall.End - _wall.Start).normalized;
            Quaternion rotation = rowFrame.Rotation * Quaternion.Euler(
                0f, Vector3.SignedAngle(modelDirection, WallRowLayout.ToWorldDirection(piece), Vector3.up), 0f);
            float modelMiddle = (piece.From + piece.To) * 0.5f;
            Vector3 usedCentre = _wall.Centre + (modelDirection * modelMiddle) + (Vector3.up * _wall.Bottom);
            Vector3 position = rowFrame.ToWorld(piece.Centre) - (rotation * usedCentre);

            // Some models run from right to left, which turns the polygons around.
            bool isMirrored = modelDirection.x < 0f;
            Vector2 ToModel(Vector2 point) => new Vector2(
                usedCentre.x + ((point.x - middle) * (isMirrored ? -1f : 1f)), point.y - rowBottom + _wall.Bottom);
            float modelStart = -_wall.Length * 0.5f;
            bool isWholeAtStart = piece.From < modelStart + SameHeightTolerance;
            bool isWholeAtEnd = piece.To > -modelStart - SameHeightTolerance;
            List<TilePart> tileParts = parts
                .Select(part => WithCutEnds(part, middle, piece.Length * 0.5f, isWholeAtStart, isWholeAtEnd))
                .Select(part => new TilePart(Turned(part, ToModel, isMirrored), Vector2.zero))
                .ToList();
            Vector2 centre = new PlannedTile(tileParts, false, Vector2.zero).Position;
            return new PlannedPiece(
                position + (rotation * new Vector3(centre.x, centre.y, 0f)), rotation, tileParts.Select(part => part.Moved(-centre, 0f)), CutView.Front);
        }

        /// <summary>An end where the model was cut to length needs a new side.</summary>
        private static ConvexPolygon WithCutEnds(ConvexPolygon part, float middle, float half, bool isWholeAtStart, bool isWholeAtEnd)
        {
            bool IsAtEnd(int edge, float x) => Mathf.Abs(part.Points[edge].x - x) < SameHeightTolerance && Mathf.Abs(part.PointAfter(edge).x - x) < SameHeightTolerance;
            List<EdgeKind> kinds = part.EdgeKinds.Select((kind, edge) =>
                (!isWholeAtStart && IsAtEnd(edge, middle - half)) || (!isWholeAtEnd && IsAtEnd(edge, middle + half)) ? EdgeKind.RoomBoundary : kind).ToList();
            return new ConvexPolygon(part.Points, kinds);
        }

        /// <summary>A mirrored polygon runs clockwise, so its points and edges are taken in the opposite order.</summary>
        private static ConvexPolygon Turned(ConvexPolygon part, System.Func<Vector2, Vector2> toModel, bool isMirrored)
        {
            List<Vector2> points = part.Points.Select(toModel).ToList();
            List<EdgeKind> kinds = part.EdgeKinds.ToList();
            if (!isMirrored)
            {
                return new ConvexPolygon(points, kinds);
            }

            int count = points.Count;
            return new ConvexPolygon(
                Enumerable.Range(0, count).Select(i => points[count - 1 - i]).ToList(),
                Enumerable.Range(0, count).Select(i => kinds[(2 * count - 2 - i) % count]).ToList());
        }

        private IEnumerable<PreviewFace> FacesOf(ConvexPolygon part, int side)
        {
            Vector2 direction = DirectionOf(side);
            Vector2 outward = new Vector2(direction.y, -direction.x);
            Vector2 start = _boundary[side] + (outward * (_wall.Thickness * 0.5f));
            return PreviewFaces.ForUprightShape(
                part.Points.Select(point => _frame.ToWorld(start + (direction * point.x), point.y)).ToList(),
                _frame.ToWorld(-outward * _wall.Thickness) - _frame.ToWorld(Vector2.zero));
        }
    }
}
