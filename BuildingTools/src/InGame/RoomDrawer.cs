using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Draws a room. The first click puts down the first corner, or the middle of a circle, which then stays. The
    /// scroll wheel changes the size, and the next click builds.
    /// </summary>
    internal sealed class RoomDrawer
    {
        private const float GroundStep = 0.5f;
        private const int FewestCircleWalls = 6;
        private const int EvenSidesChoices = 4;

        /// <summary>The first square, seen from the corner that snaps.</summary>
        private static readonly Vector2[] SquareFromCorner =
        {
            new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f)
        };

        private readonly SnapChoice _snapChoice = new SnapChoice();
        private readonly SeenSide _seenSide = new SeenSide();
        private readonly MoveGrip _grip = new MoveGrip();
        private Vector3? _firstPoint;
        private Vector2? _firstLook;
        private float _wallLength;
        private Vector2 _extraLength;
        private EvenSides _evenSides;
        private float _height;
        private bool _isSnapped;
        private Quaternion _rotation;
        private DrawnRectangle _rectangle;
        private int _circleWalls = FewestCircleWalls;
        private bool _isMoving;

        public bool HasStarted => _firstPoint.HasValue;

        public void Reset()
        {
            _firstPoint = null;
            _firstLook = null;
            _height = 0f;
            _isMoving = false;
        }

        /// <summary>Picks up the room with the size it has. It stays where it is until the player looks somewhere else.</summary>
        public void StartMoving(bool isCircle, Adjustment adjustment)
        {
            _grip.PickUp(_firstPoint.Value, _rotation * adjustment.LevelRotation, MiddleOfRoom(isCircle));

            // A chosen snap point would pull the room to the aim at once.
            _snapChoice.Reset();
            _firstPoint = null;
            _isMoving = true;
        }

        public void ForgetChoices()
        {
            _snapChoice.Reset();
            _seenSide.Forget();
        }

        /// <summary>A circle can only snap with its middle, because everything else moves when it grows.</summary>
        public bool ReadSnapKeys(bool isCircle) => !HasStarted && _snapChoice.ReadKeys(isCircle ? 1 : SquareFromCorner.Length);

        public BuildPlan Plan(FillRequest request, bool isCircle, Adjustment adjustment)
        {
            WallShape wall = _seenSide.OutsideOf(request);
            _wallLength = wall.Length;
            _extraLength = CanBeEven(wall) ? DrawnRectangle.ExtraFor(_evenSides, wall.Thickness) : Vector2.zero;
            if (_firstPoint.HasValue)
            {
                return PlanAt(wall, isCircle, new FloorFrame(_firstPoint.Value, _rotation), _rectangle, adjustment);
            }

            Quaternion rotation = Quaternion.Euler(0f, request.TurnDegrees, 0f);
            Vector3? place = _isMoving && !_snapChoice.Index.HasValue
                ? _grip.Follow(rotation * adjustment.LevelRotation, MiddleOfRoom(isCircle))
                : Aim.FindPoint()?.point;
            return place.HasValue
                ? PlanStart(request, isCircle, adjustment, place.Value, rotation)
                : BuildPlan.Refused("Look at the ground or a floor.");
        }

        private BuildPlan PlanStart(FillRequest request, bool isCircle, Adjustment adjustment, Vector3 place, Quaternion rotation)
        {
            int? corner = _snapChoice.Index;
            Vector3? snapPoint = corner.HasValue ? SnapChoice.ClosestTo(place) : null;

            // A room that was snapped keeps its height when it is picked up, also where the ground is higher.
            _isSnapped = snapPoint.HasValue || (_isSnapped && _isMoving && !corner.HasValue);
            Vector3 point = snapPoint ?? BuildingToolsPlugin.Instance.Grid.Snapped(request.Player, place);
            _circleWalls = _isMoving ? _circleWalls : FewestCircleWalls;

            // Only the first look decides on which side of the aim the room lies. Otherwise it would jump from side to side.
            _firstLook = _firstLook ?? LookIn(rotation * adjustment.LevelRotation);
            DrawnRectangle first = RectangleToStart(isCircle ? null : corner);
            BuildPlan start = PlanAt(_seenSide.OutsideOf(request), isCircle, new FloorFrame(point, rotation), first, adjustment);
            List<PreviewFace> faces = corner.HasValue
                ? start.Faces.Concat(PreviewFaces.ForMarker(point + (Vector3.up * _height))).ToList()
                : start.Faces.ToList();
            return BuildPlan.Step($"Click to {(_isMoving ? "put it down" : "start")} here\n"
                + $"Scroll: turn, Shift + scroll: up and down ({_height:+0.##;-0.##;0} m)\n{DescribeSnapping(isCircle)}"
                + (isCircle ? string.Empty : DescribeInside(request.HeldShape.Wall, first)),
                () => Start(point, rotation, first), faces);
        }

        private DrawnRectangle RectangleToStart(int? snappingCorner)
        {
            if (_isMoving && !snappingCorner.HasValue)
            {
                return _rectangle;
            }

            Vector2 direction = snappingCorner.HasValue ? SquareFromCorner[snappingCorner.Value] : _firstLook.Value;
            return DrawnRectangle.FromCorner(direction, _isMoving ? _rectangle.Size : Vector2Int.one);
        }

        private Vector3 MiddleOfRoom(bool isCircle)
        {
            if (isCircle)
            {
                return Vector3.zero;
            }

            List<Vector2> corners = _rectangle.Corners(_wallLength, _extraLength);
            Vector2 middle = (corners[0] + corners[2]) * 0.5f;
            return new Vector3(middle.x, 0f, middle.y);
        }

        private string DescribeSnapping(bool isCircle)
        {
            if (!_snapChoice.Index.HasValue)
            {
                return "Snapping off (Q / E: choose a snap point)";
            }

            string pointName = isCircle ? "the middle" : $"corner {_snapChoice.Index.Value + 1} of {SquareFromCorner.Length}";
            return $"Snapping with {pointName}{(_isSnapped ? ", snapped" : ", look at a corner of something built")}";
        }

        /// <summary>Thin walls, and walls as thick as they are long, already give every size by scrolling.</summary>
        public static bool CanBeEven(WallShape wall)
        {
            const float SmallestDifference = 0.1f;
            float thickness = WallRowLayout.SettingsFor(wall, 0f, 0).CornerThickness;
            return Mathf.Repeat(thickness + SmallestDifference, wall.Length) > SmallestDifference * 2f;
        }

        public void ChangeEvenSides(int steps) => _evenSides = (EvenSides)(int)Mathf.Repeat((int)_evenSides + steps, EvenSidesChoices);

        public void ChangeHeight(int steps) => _height += steps * CopyClipboard.MetresPerStep;

        /// <summary>A rectangle grows where the player looks. A circle grows to all sides.</summary>
        public void ChangeSize(int steps, Adjustment adjustment)
        {
            _rectangle.MoveSide(LookIn(_rotation * adjustment.LevelRotation), steps);
            _circleWalls = Mathf.Max(FewestCircleWalls, _circleWalls + steps);
        }

        private void Start(Vector3 point, Quaternion rotation, DrawnRectangle first)
        {
            _firstPoint = point;
            _rotation = rotation;
            _rectangle = first;
            _isMoving = false;
        }

        /// <summary>The room is planned level first, because the ground and the foundation follow it. Then it is tilted.</summary>
        private BuildPlan PlanAt(WallShape wall, bool isCircle, FloorFrame start, DrawnRectangle rectangle, Adjustment adjustment)
        {
            adjustment.BaseTurn = start.Rotation.eulerAngles.y;
            Vector3 origin = start.Origin + adjustment.Sideways;
            FloorFrame level = new FloorFrame(origin, start.Rotation * adjustment.LevelRotation);
            BuildPlan plan = isCircle ? PlanCircle(wall, level, adjustment) : PlanRectangle(wall, level, rectangle, adjustment);
            return adjustment.IsLevel
                ? plan
                : plan.Turned(origin + (Vector3.up * (adjustment.Height + _height)), start.Rotation * adjustment.Rotation * Quaternion.Inverse(level.Rotation));
        }

        /// <summary>The direction in which the player looks, seen from above and relative to the room.</summary>
        private static Vector2 LookIn(Quaternion rotation)
        {
            Vector3 look = Quaternion.Inverse(rotation) * GameCamera.instance.transform.forward;
            return new Vector2(look.x, look.z);
        }

        private BuildPlan PlanRectangle(WallShape wall, FloorFrame frame, DrawnRectangle rectangle, Adjustment adjustment)
        {
            List<Vector2> corners = rectangle.Corners(wall.Length, _extraLength);
            Vector2 size = corners[2] - corners[0];
            return PlanWalls(wall, frame, corners, adjustment,
                $"{size.x:0.#} x {size.y:0.#} m\nScroll: move the side you look at, Shift + scroll: faster, {MoveKey.Key}: move everything"
                + DescribeInside(wall, rectangle));
        }

        private string DescribeInside(WallShape wall, DrawnRectangle rectangle)
        {
            if (!CanBeEven(wall))
            {
                return string.Empty;
            }

            Vector2 inside = ((Vector2)rectangle.Size * wall.Length) + _extraLength - (Vector2.one * wall.Thickness);
            return $"\nInside: {inside.x:0.#} x {inside.y:0.#} m (Ctrl + scroll: even or odd)";
        }

        private BuildPlan PlanCircle(WallShape wall, FloorFrame frame, Adjustment adjustment)
        {
            int count = _circleWalls;
            float radius = wall.Length * 0.5f / Mathf.Sin(Mathf.PI / count);
            List<Vector2> corners = Enumerable.Range(0, count)
                .Select(i => (i + 0.5f) * 2f * Mathf.PI / count)
                .Select(angle => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius)
                .ToList();
            return PlanWalls(wall, frame, corners, adjustment,
                $"{radius * 2f:0.#} m across, {count} walls\nScroll: larger or smaller, Shift + scroll: faster, {MoveKey.Key}: move everything");
        }

        private BuildPlan PlanWalls(WallShape wall, FloorFrame turnedFrame, List<Vector2> turnedBoundary, Adjustment adjustment, string sizeText)
        {
            // Rows that are built on top later are planned along the world, and must get the same corners as this one.
            FloorFrame frame = new FloorFrame(turnedFrame.Origin, Quaternion.identity);
            List<Vector2> boundary = turnedBoundary.ConvertAll(corner => TurnedBy(turnedFrame.Rotation, corner));
            FloorFrame roomFrame = frame.AtHeight((_isSnapped ? frame.Origin.y : HighestGround(boundary, frame)) + adjustment.Height + _height);
            BuildingSite site = new BuildingSite(roomFrame.ToWorld(boundary[0]));
            List<CoursePiece> walls = WallCoursePlanner
                .Plan(boundary, WallRowLayout.SettingsFor(wall, roomFrame.Origin.y, 0))
                .FindAll(piece => !adjustment.IsLevel || !site.IsWallAt(roomFrame.ToWorld(piece.Centre), roomFrame.Rotation * WallRowLayout.ToWorldDirection(piece), wall.Height));
            Foundation.FoundationRows foundation = new Foundation.FoundationRows(site, wall, roomFrame, 0);
            if (BuildingToolsPlugin.Instance.HasFoundation.Value && adjustment.IsLevel)
            {
                foundation.PlanBelow(settings => WallCoursePlanner.Plan(boundary, settings));
            }

            List<PlannedPiece> pieces = walls.ConvertAll(piece => WallRowLayout.ToPiece(piece, wall, roomFrame));
            List<PreviewFace> faces = walls.SelectMany(piece => WallRowLayout.FacesOf(piece, wall, roomFrame)).ToList();
            pieces.AddRange(foundation.Pieces);
            faces.AddRange(foundation.Faces);
            string foundationNote = foundation.Pieces.Count > 0 ? $", {foundation.Pieces.Count} of the walls as foundation" : string.Empty;
            return pieces.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value
                ? BuildPlan.Refused(BuildPlan.TooLargeMessage(), faces)
                : BuildPlan.Ready(pieces, faces, sizeText + foundationNote);
        }

        private static Vector2 TurnedBy(Quaternion rotation, Vector2 corner)
        {
            Vector3 turned = rotation * new Vector3(corner.x, 0f, corner.y);
            return new Vector2(turned.x, turned.z);
        }

        /// <summary>The walls are level, so they start at the highest ground along the outline.</summary>
        public static float HighestGround(IReadOnlyList<Vector2> boundary, FloorFrame frame)
        {
            float highest = frame.Origin.y;
            for (int side = 0; side < boundary.Count; side++)
            {
                Vector2 start = boundary[side];
                Vector2 end = boundary[(side + 1) % boundary.Count];
                int steps = Mathf.CeilToInt(Vector2.Distance(start, end) / GroundStep);
                for (int step = 0; step < steps; step++)
                {
                    Vector3 point = frame.ToWorld(Vector2.Lerp(start, end, step / (float)steps));
                    bool hasGround = ZoneSystem.instance.GetGroundHeight(point, out float ground);
                    highest = hasGround ? Mathf.Max(highest, ground) : highest;
                }
            }

            return highest;
        }
    }
}
