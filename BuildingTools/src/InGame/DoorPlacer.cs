using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Puts a door or window in a wall. What is left of the walls around it is built again in the same material.</summary>
    internal sealed class DoorPlacer
    {
        private const float MetresPerStep = 0.25f;
        private const float LargestDistanceToLine = 0.25f;
        private const float LargestAngleToLine = 6f;
        private const float HeightTolerance = 0.08f;
        private const float SmallestOverlap = 0.03f;
        private const float SmallestRestArea = 0.01f;
        private const float HighestStepIntoRoom = 0.6f;

        private readonly WallShape _door;
        private readonly BuildingSite _site;
        private readonly StandingWall _target;
        private readonly FloorFrame _frame;
        private readonly Vector2 _direction;
        private readonly float _bottom;

        private DoorPlacer(FillRequest request, BuildingSite site, StandingWall target)
        {
            _door = request.HeldShape.Wall;
            _site = site;
            _target = target;
            _frame = new FloorFrame(new Vector3(target.Start.x, 0f, target.Start.z), Quaternion.identity);
            _direction = _frame.ToPlan(target.End).normalized;
            _bottom = _door.IsWindow ? target.Bottom : BottomNearFeet(request.Player.transform.position.y);
        }

        private float Top => _bottom + _door.Height;

        /// <param name="isTurned">Turns the outside of the door towards the other side of the wall.</param>
        public static BuildPlan Plan(FillRequest request, bool isTurned)
        {
            RaycastHit? aim = Aim.FindPoint();
            BuildingSite site = new BuildingSite(request.TargetPiece == null ? request.Player.transform.position : request.TargetPiece.transform.position);
            StandingWall target = site.TargetWall(request);
            if (target == null || !aim.HasValue)
            {
                return BuildPlan.Refused("Look at a wall to put this in it.");
            }

            if (target.Shape.IsDoor)
            {
                return BuildPlan.Refused("There is a door or window here already. Remove it first.");
            }

            return new DoorPlacer(request, site, target).PlanAt(aim.Value.point, request, isTurned);
        }

        private BuildPlan PlanAt(Vector3 aim, FillRequest request, bool isTurned)
        {
            List<StandingWall> walls = _site.Walls.Where(IsInTheWay).ToList();
            float? start = FindStart(walls, PositionOf(aim) - (_door.Length * 0.5f) + (request.ScrollSteps * MetresPerStep), request.ScrollSteps == 0);
            if (!start.HasValue)
            {
                return BuildPlan.Refused("There is not enough wall here for this door or window.");
            }

            float end = start.Value + _door.Length;
            List<StandingWall> old = walls.FindAll(wall => Overlap(wall, start.Value, end) > SmallestOverlap);
            if (old.Exists(wall => wall.Shape.IsDoor))
            {
                return BuildPlan.Refused("There is a door or window here already. Remove it first.");
            }

            if (old.Exists(wall => !CanCut(wall)))
            {
                return BuildPlan.Refused("This wall piece cannot be cut around a door or window.");
            }

            StandingWall otherDoor = walls.Find(wall => IsNextDoor(wall, start.Value, end));
            List<PlannedPiece> pieces = new List<PlannedPiece> { CreateDoor(start.Value, request.Player.transform.position, otherDoor, isTurned) };
            pieces.AddRange(old.SelectMany(wall => RestOf(wall, start.Value, end)));
            List<PreviewFace> faces = PreviewFaces.ForWall(
                WorldPoint(start.Value, _bottom), WorldPoint(end, _bottom), Mathf.Max(0.3f, old.Max(wall => wall.Shape.Thickness)) + 0.05f, _door.Height).ToList();
            return BuildPlan.Replacing(old.ConvertAll(wall => wall.Piece), pieces, faces)
                .WithNote((otherDoor == null ? string.Empty : "Turned the opposite way of the door next to it\n")
                    + "Scroll to move it, Shift + scroll to turn it around");
        }

        /// <summary>Doors go on the floor, also when the player looks at the upper of two rows of low walls.</summary>
        private float BottomNearFeet(float feet)
        {
            return _site.Walls
                .Where(wall => wall.IsRectangular && IsOnLine(wall) && wall.Bottom <= _target.Bottom + HeightTolerance)
                .Where(wall => OverlapOf(PositionOf(wall.Start), PositionOf(wall.End), PositionOf(_target.Start), PositionOf(_target.End)) > SmallestOverlap)
                .Select(wall => wall.Bottom)
                .Where(bottom => bottom > feet - HighestStepIntoRoom)
                .DefaultIfEmpty(_target.Bottom)
                .Min();
        }

        /// <summary>Lines up with the joints of the wall, unless the player has moved it with the scroll wheel.</summary>
        private float? FindStart(List<StandingWall> walls, float wanted, bool isLinedUp)
        {
            float length = _door.Length;
            IEnumerable<float> joints = walls.SelectMany(wall => new[] { PositionOf(wall.Start), PositionOf(wall.End) });
            IEnumerable<float> middles = walls.Select(wall => PositionOf(wall.Middle) - (length * 0.5f));
            IEnumerable<float> linedUp = joints.SelectMany(joint => new[] { joint, joint - length }).Concat(middles);
            List<float> possible = (isLinedUp ? linedUp : new[] { wanted }).Where(start => HasWallBehind(walls, start)).ToList();
            return possible.Count == 0 ? (float?)null : possible.OrderBy(start => Mathf.Abs(start - wanted)).First();
        }

        private bool HasWallBehind(List<StandingWall> walls, float start)
        {
            const float SampleStep = 0.2f;
            const float EndTolerance = 0.06f;
            float height = _bottom + 0.1f;
            int count = Mathf.CeilToInt(_door.Length / SampleStep);
            return Enumerable.Range(0, count + 1)
                .Select(i => Mathf.Lerp(start + EndTolerance, start + _door.Length - EndTolerance, i / (float)count))
                .All(position => walls.Exists(wall => wall.Bottom < height && wall.Top > height && Overlap(wall, position - 0.03f, position + 0.03f) > 0.02f));
        }

        private bool IsNextDoor(StandingWall wall, float start, float end)
        {
            const float LargestGap = 0.1f;
            float first = Mathf.Min(PositionOf(wall.Start), PositionOf(wall.End));
            float last = Mathf.Max(PositionOf(wall.Start), PositionOf(wall.End));
            return wall.Shape.IsDoor && !wall.Shape.IsWindow && !_door.IsWindow
                && (Mathf.Abs(last - start) < LargestGap || Mathf.Abs(first - end) < LargestGap);
        }

        /// <summary>
        /// The hinges are always on the same side of a door. The two halves of a double door must be turned opposite
        /// ways, so that they open from the middle.
        /// </summary>
        private PlannedPiece CreateDoor(float start, Vector3 player, StandingWall otherDoor, bool isTurned)
        {
            Vector3 middle = WorldPoint(start + (_door.Length * 0.5f), _bottom);
            Vector3 along = new Vector3(_direction.x, 0f, _direction.y);
            Quaternion rotation = Quaternion.Euler(0f, Vector3.SignedAngle(_door.End - _door.Start, along, Vector3.up), 0f);
            Vector3 wantedForward = otherDoor == null ? middle - player : -otherDoor.Piece.transform.forward;
            bool isAsWanted = Vector3.Dot(rotation * Vector3.forward, wantedForward) > 0f;
            rotation *= isAsWanted == isTurned ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            Vector3 position = middle - (rotation * (_door.Centre + (Vector3.up * _door.Bottom)));
            return new PlannedPiece(position, rotation, (byte[])null);
        }

        private IEnumerable<PlannedPiece> RestOf(StandingWall wall, float start, float end)
        {
            Piece prefab = PieceShapeCatalog.PrefabOf(wall.Piece.gameObject);
            bool isCutThrough = wall.IsRectangular
                && wall.Piece.GetComponent<CutPiece>()?.View != CutView.Front
                && wall.Bottom > _bottom - HeightTolerance
                && wall.Top < Top + HeightTolerance;
            IEnumerable<PlannedPiece> rest = isCutThrough
                ? AsCoursePiece(wall).Without(_direction * start, _direction * end)
                    .Select(part => WallRowLayout.ToPiece(part, wall.Shape, _frame.AtHeight(wall.Bottom)))
                : WithHole(wall, start, end);
            foreach (PlannedPiece planned in rest)
            {
                planned.Piece = prefab;
                yield return planned;
            }
        }

        private CoursePiece AsCoursePiece(StandingWall wall)
        {
            Vector2 along = PieceShapeSource.SeenFromAbove(wall.Shape.End - wall.Shape.Start).normalized;
            CutPiece cutPiece = wall.Piece.GetComponent<CutPiece>();
            float modelMiddle = cutPiece == null ? 0f : -Vector2.Dot(cutPiece.Parts[0].ModelOffset, along);
            Vector2 from = _frame.ToPlan(wall.Start);
            Vector2 to = _frame.ToPlan(wall.End);
            float half = Vector2.Distance(from, to) * 0.5f;
            return new CoursePiece((from + to) * 0.5f, (to - from).normalized, modelMiddle - half, modelMiddle + half);
        }

        /// <summary>A wall that is higher than the door stays one piece, with a hole seen from the front.</summary>
        private IEnumerable<PlannedPiece> WithHole(StandingWall wall, float start, float end)
        {
            Transform transform = wall.Piece.transform;
            float first = transform.InverseTransformPoint(WorldPoint(start, _bottom)).x;
            float second = transform.InverseTransformPoint(WorldPoint(end, _bottom)).x;
            ConvexPolygon hole = ConvexPolygon.Rectangle(
                new Vector2(Mathf.Min(first, second), _bottom - transform.position.y),
                new Vector2(Mathf.Max(first, second), Top - transform.position.y),
                EdgeKind.RoomBoundary);
            List<TilePart> parts = FrontPartsOf(wall)
                .SelectMany(part => part.Polygon.Without(hole, SmallestRestArea).Select(rest => new TilePart(rest, part.ModelOffset, part.ModelHeight)))
                .ToList();
            return parts.Count == 0
                ? Enumerable.Empty<PlannedPiece>()
                : new[] { new PlannedPiece(transform.position, transform.rotation, parts, CutView.Front) };
        }

        private static IEnumerable<TilePart> FrontPartsOf(StandingWall wall)
        {
            CutPiece cutPiece = wall.Piece.GetComponent<CutPiece>();
            if (cutPiece != null && cutPiece.View == CutView.Front)
            {
                return cutPiece.Parts;
            }

            float from = wall.Piece.transform.InverseTransformPoint(wall.Start).x;
            float to = wall.Piece.transform.InverseTransformPoint(wall.End).x;
            float shift = cutPiece == null ? 0f : cutPiece.Parts[0].ModelOffset.x;
            bool isCut = cutPiece != null;
            ConvexPolygon whole = ConvexPolygon.Rectangle(
                new Vector2(Mathf.Min(from, to), wall.Shape.Bottom),
                new Vector2(Mathf.Max(from, to), wall.Shape.Top),
                isCut ? EdgeKind.RoomBoundary : EdgeKind.TileBorder);
            return new[] { new TilePart(whole, new Vector2(shift, 0f)) };
        }

        private static bool CanCut(StandingWall wall)
        {
            bool isAlongX = Mathf.Abs(wall.Shape.End.z - wall.Shape.Start.z) < 0.01f;
            return isAlongX && wall.Shape.IsRectangular && wall.Piece.m_canBeRemoved && PieceShapeCatalog.PrefabOf(wall.Piece.gameObject) != null;
        }

        private bool IsInTheWay(StandingWall wall)
        {
            return IsOnLine(wall) && wall.Bottom < Top - HeightTolerance && wall.Top > _bottom + HeightTolerance;
        }

        private bool IsOnLine(StandingWall wall)
        {
            Vector2 start = _frame.ToPlan(wall.Start);
            Vector2 end = _frame.ToPlan(wall.End);
            float angle = Vector2.Angle(end - start, _direction);
            return (angle < LargestAngleToLine || angle > 180f - LargestAngleToLine)
                && Mathf.Abs(PolygonMath.Cross(_direction, start)) < LargestDistanceToLine
                && Mathf.Abs(PolygonMath.Cross(_direction, end)) < LargestDistanceToLine;
        }

        private float Overlap(StandingWall wall, float start, float end)
        {
            return OverlapOf(PositionOf(wall.Start), PositionOf(wall.End), start, end);
        }

        private static float OverlapOf(float firstStart, float firstEnd, float secondStart, float secondEnd)
        {
            return Mathf.Min(Mathf.Max(firstStart, firstEnd), Mathf.Max(secondStart, secondEnd))
                - Mathf.Max(Mathf.Min(firstStart, firstEnd), Mathf.Min(secondStart, secondEnd));
        }

        private float PositionOf(Vector3 point) => Vector2.Dot(_frame.ToPlan(point), _direction);

        private Vector3 WorldPoint(float position, float height) => _frame.ToWorld(_direction * position, height);
    }
}
