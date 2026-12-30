using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Builds a chimney with a hole through everything above it, and a small roof on top that keeps the rain out. The
    /// first click puts it down, the scroll wheel changes the size, and the next click builds.
    /// </summary>
    internal sealed class ChimneyDrawer
    {
        private const float DistanceToWalls = 0.2f;
        private const float SpaceAroundFire = 0.3f;
        private const float HeightInTheOpen = 3f;
        private const float CapOverhang = 0.3f;
        private const float DefaultFireOpening = 1.5f;
        private const float HighestFireOpening = 4f;
        private const float StrengthMargin = 1.5f;
        private const float SecondsBetweenChecks = 3f;

        // The flattest roofs look best on a chimney, so they come first.
        private static readonly string[] CapNames =
        {
            "wood_roof", "darkwood_roof", "wood_roof_45", "darkwood_roof_45", "piece_grausten_roof_45"
        };

        private readonly MoveGrip _grip = new MoveGrip();
        private readonly SnapChoice _snapChoice = new SnapChoice();
        private readonly SeenSide _seenSide = new SeenSide();
        private Placement _placement;
        private bool _isMoving;
        private float? _turnWhenPickedUp;
        private float _fireOpening = -1f;
        private float? _shownFireOpening;
        private Piece _cap;
        private string _capChosenFor;
        private List<Vector3> _checkedPositions;
        private float _nextCheckTime;
        private int _fallingCount;

        /// <summary>True while its size can be changed, so not while it is moved.</summary>
        public bool HasStarted => _placement != null && !_isMoving;

        public void Reset()
        {
            _placement = null;
            _capChosenFor = null;
            _isMoving = false;
        }

        /// <summary>Picks up the chimney with the size it has. It stays where it is until the player looks somewhere else.</summary>
        public void StartMoving()
        {
            _grip.PickUp(_placement.Centre, _placement.Rotation, _placement.Middle());
            _turnWhenPickedUp = null;
            _isMoving = true;

            // A chosen snap point would pull the chimney to the aim at once.
            _snapChoice.Reset();
        }

        public void ForgetChoices()
        {
            _snapChoice.Reset();
            _seenSide.Forget();
        }

        public bool ReadSnapKeys() => !HasStarted && _snapChoice.ReadKeys(Placement.HoldPointCount);

        public void ChangeSize(int steps) => _placement?.Size.MoveSide(_placement.LookInside(), steps);

        /// <summary>The opening for the fire. Zero closes it.</summary>
        public void ChangeOpening(WallShape wall, int steps)
        {
            _fireOpening = Mathf.Clamp((_shownFireOpening ?? OpeningFor(wall)) + (steps * OpeningStep(wall)), 0f, HighestFireOpening);
        }

        public BuildPlan Plan(FillRequest request)
        {
            WallShape wall = request.HeldShape.Wall;
            if (!ChimneyWalls.CanCut(wall))
            {
                return BuildPlan.Refused("This wall piece cannot be cut for a chimney. Choose another wall.");
            }

            if (_isMoving)
            {
                return PlanMove(request);
            }

            if (_placement != null)
            {
                return PlanAt(request, _placement, FindLightEnoughCap(request, _placement), true);
            }

            RaycastHit? hit = Aim.FindPoint();
            if (!hit.HasValue)
            {
                return BuildPlan.Refused("Look at the ground, a floor or a fire.");
            }

            // Some fires let the look through to the ground, but the hammer still finds them.
            Piece target = IsFire(request.TargetPiece) ? request.TargetPiece : hit.Value.collider.GetComponentInParent<Piece>();
            if (target != null && PieceShapeCatalog.ShapeOf(target.gameObject).Roof != null)
            {
                return BuildPlan.Refused("Start on the ground, a floor or a fire below the roof.");
            }

            Placement placement = CreatePlacement(request, hit.Value.point, target);
            BuildPlan start = PlanAt(request, placement, null, false);
            return start.Problem != null
                ? start
                : BuildPlan.Step(placement.IsAroundFire ? "Click to start around this fire" : $"Click to start here (scroll to turn)\n{DescribeSnapping(placement)}",
                    () => _placement = placement, WithMarker(start.Faces, placement));
        }

        /// <summary>Whether it is too weak is only checked when it stands again, because that takes too long for every step.</summary>
        private BuildPlan PlanMove(FillRequest request)
        {
            // It can have the direction of a fire, so it turns from there and not to the direction of the held piece.
            _turnWhenPickedUp = _turnWhenPickedUp ?? request.TurnDegrees;
            Quaternion rotation = _placement.Rotation * Quaternion.Euler(0f, request.TurnDegrees - _turnWhenPickedUp.Value, 0f);
            Placement moved = FindMovedPlacement(request.Player, rotation);
            if (moved == null)
            {
                return BuildPlan.Refused("Look at something built to snap to, or at the ground.");
            }

            BuildPlan plan = PlanAt(request, moved, _cap, false);
            return plan.Problem != null
                ? plan
                : BuildPlan.Step($"Click to put it down here{(moved.IsAroundFire ? ", around the fire" : string.Empty)}\nScroll: turn\n{DescribeSnapping(moved)}",
                    () => PutDown(moved), WithMarker(plan.Faces, moved));
        }

        /// <summary>With a chosen snap point it goes to the aim. Otherwise it moves as much as the aim does. Null without an aim.</summary>
        private Placement FindMovedPlacement(Player player, Quaternion rotation)
        {
            if (_snapChoice.Index.HasValue)
            {
                Vector3? aim = Aim.FindPoint()?.point;
                return aim.HasValue ? HeldAt(aim.Value, _placement, rotation, player) : null;
            }

            Vector3 centre = _grip.Follow(rotation, _placement.Middle());
            return _placement.MovedTo(BuildingToolsPlugin.Instance.Grid.Snapped(player, centre), rotation, _placement.IsSnapped);
        }

        private void PutDown(Placement placement)
        {
            _placement = placement;
            _isMoving = false;

            // Another roof above can make it higher, and then the small roof on top must be chosen again.
            _capChosenFor = null;
        }

        private static bool IsFire(Piece piece) => piece != null && piece.GetComponentInChildren<Fireplace>() != null;

        private Placement CreatePlacement(FillRequest request, Vector3 aim, Piece target)
        {
            bool isFire = IsFire(target);
            float corner = WallRowLayout.SettingsFor(request.HeldShape.Wall, 0f, 0).CornerThickness;
            int smallest = corner > 0f ? 3 : 2;
            Vector2Int size = new Vector2Int(smallest, smallest);
            Quaternion rotation = Quaternion.Euler(0f, request.TurnDegrees, 0f);
            if (isFire)
            {
                Piece prefab = PieceShapeCatalog.PrefabOf(target.gameObject);
                Vector3 space = PieceShapeCatalog.BoundsOf(prefab == null ? target : prefab).size + (Vector3.one * (corner + SpaceAroundFire));
                size = Vector2Int.Max(size, new Vector2Int(Mathf.CeilToInt(space.x), Mathf.CeilToInt(space.z)));
                rotation = Quaternion.Euler(0f, target.transform.eulerAngles.y, 0f);
                return new Placement(target.transform.position, rotation, size, request.Player.transform.position, true);
            }

            return HeldAt(aim, new Placement(aim, rotation, size, request.Player.transform.position, false), rotation, request.Player);
        }

        /// <summary>Puts the chosen corner where the player looks, or on what is built close to it.</summary>
        private Placement HeldAt(Vector3 aim, Placement placement, Quaternion rotation, Player player)
        {
            Vector3? snapPoint = _snapChoice.Index.HasValue ? SnapChoice.ClosestTo(aim) : null;
            Vector3 point = snapPoint ?? BuildingToolsPlugin.Instance.Grid.Snapped(player, aim);
            Vector3 held = _snapChoice.Index.HasValue ? placement.HoldPoint(_snapChoice.Index.Value) : Vector3.zero;
            return placement.MovedTo(point - (rotation * held), rotation, snapPoint.HasValue);
        }

        private string DescribeSnapping(Placement placement)
        {
            if (!_snapChoice.Index.HasValue)
            {
                return "Snapping off (Q / E: choose a snap point)";
            }

            string pointName = _snapChoice.Index.Value == Placement.MiddleHoldPoint ? "the middle" : $"corner {_snapChoice.Index.Value + 1} of {Placement.MiddleHoldPoint}";
            return $"Snapping with {pointName}{(placement.IsSnapped ? ", snapped" : ", look at a corner of something built")}";
        }

        private IReadOnlyList<PreviewFace> WithMarker(IReadOnlyList<PreviewFace> faces, Placement placement)
        {
            return _snapChoice.Index.HasValue && !placement.IsAroundFire
                ? faces.Concat(PreviewFaces.ForMarker(placement.Centre + (placement.Rotation * placement.HoldPoint(_snapChoice.Index.Value)))).ToList()
                : faces;
        }

        /// <summary>
        /// Heavy roofs can break on a wide chimney. This takes a moment, so it is only done again when the chimney changes.
        /// </summary>
        private Piece FindLightEnoughCap(FillRequest request, Placement placement)
        {
            string chimney = $"{request.HeldPiece.name} {placement.Size.From} {placement.Size.To} {_fireOpening}";
            if (chimney == _capChosenFor)
            {
                return _cap;
            }

            _capChosenFor = chimney;
            _cap = null;
            int fewestFalling = int.MaxValue;
            Piece heldPiece = PieceShapeCatalog.PrefabOf(request.HeldPiece.gameObject);
            foreach (Piece cap in PlanAt(request, placement, null, false).PossibleCaps.TakeWhile(_ => fewestFalling > 0))
            {
                BuildPlan plan = PlanAt(request, placement, cap, false);
                int falling = plan.Problem == null ? SupportScene.CountFalling(plan.Pieces, heldPiece) : int.MaxValue;
                if (falling < fewestFalling)
                {
                    fewestFalling = falling;
                    _cap = cap;
                }
            }

            return _cap;
        }

        /// <param name="chosenCap">The roof on top, or null for the one that looks best.</param>
        private BuildPlan PlanAt(FillRequest request, Placement placement, Piece chosenCap, bool isChecked)
        {
            WallShape wall = _seenSide.OutsideOf(request);
            List<Vector2> boundary = placement.Boundary();
            FloorFrame frame = new FloorFrame(placement.Bottom, Quaternion.identity);
            // On a slope the fire must stay in front of its opening, so the walls go into the ground there.
            frame = placement.IsAroundFire || placement.IsSnapped ? frame : frame.AtHeight(RoomDrawer.HighestGround(boundary, frame));
            float bottom = frame.Origin.y;
            BuildingSite site = new BuildingSite(frame.Origin);
            float corner = WallRowLayout.SettingsFor(wall, bottom, 0).CornerThickness;
            RoofOutline outline = RoofOutline.FromRoom(boundary);
            ShaftOpening opening = new ShaftOpening(site, boundary.ConvertAll(point => frame.ToWorld(point)),
                CornersAround(outline, corner * 0.5f, frame),
                CornersAround(outline, -(corner * 0.5f) - DistanceToWalls, frame), bottom);
            List<Piece> caps = FindCaps(request, opening.RoofKind);
            Piece cap = chosenCap ?? caps.FirstOrDefault();
            if (cap != null && !BuildRunner.HasStation(request.Player, cap))
            {
                return BuildPlan.Refused($"The small roof on top ({cap.m_name}) needs a {cap.m_craftingStation.m_name} close by.");
            }

            float smokeHoleHeight = cap == null ? 0f : SmokeHoleHeightBelow(cap);
            float height = ChimneyShape.HeightFor((opening.Highest ?? (bottom + HeightInTheOpen)) - bottom,
                BuildingToolsPlugin.Instance.ChimneyHeight.Value, wall.Height, smokeHoleHeight);

            ChimneyShape shape = new ChimneyShape(height, corner, OpeningFor(wall), smokeHoleHeight);
            _shownFireOpening = shape.FireOpeningHeight;
            List<List<Rect>> holes = Enumerable.Range(0, boundary.Count)
                .Select(side => shape.HolesIn(Vector2.Distance(boundary[side], boundary[(side + 1) % boundary.Count]), side == placement.FireSide))
                .ToList();
            ChimneyWalls walls = new ChimneyWalls(wall, boundary, frame, holes);
            walls.Plan(site.Walls.Where(standing => !opening.CutPieces.Contains(standing.Piece)).ToList(), height);
            Foundation.FoundationRows foundation = new Foundation.FoundationRows(site, wall, frame, 0);
            if (BuildingToolsPlugin.Instance.HasFoundation.Value)
            {
                foundation.PlanBelow(settings => WallCoursePlanner.Plan(boundary, settings));
            }

            List<PlannedPiece> newPieces = foundation.Pieces.Concat(walls.Pieces).ToList();
            List<PreviewFace> faces = foundation.Faces.Concat(walls.Faces).ToList();
            AddCap(cap, site, boundary, corner, frame.AtHeight(bottom + height), newPieces, faces);
            if (newPieces.Count + opening.Rests.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value)
            {
                return BuildPlan.Refused(BuildPlan.TooLargeMessage(), faces);
            }

            BuildPlan plan = BuildPlan.WithOpenings(opening.CutPieces, newPieces.Concat(opening.Rests).ToList(), faces)
                .WithNote($"Chimney {placement.Size.Size.x} x {placement.Size.Size.y} m, {height:0.#} m high, opening for the fire {shape.FireOpeningHeight:0.#} m\n"
                    + "Scroll: move the side you look at, Shift + scroll: opening for the fire, "
                    + $"{MoveKey.Key}: move everything");
            plan.PossibleCaps = caps;
            return isChecked ? WithWarnings(plan, request, newPieces, opening, cap) : plan;
        }

        private static List<Vector3> CornersAround(RoofOutline outline, float distance, FloorFrame frame)
        {
            return (outline.MovedOutward(distance) ?? outline).Corners.Select(point => frame.ToWorld(point)).ToList();
        }

        /// <summary>The edge of a steep roof hangs lower over the holes.</summary>
        private static float SmokeHoleHeightBelow(Piece cap)
        {
            const float SteepRoof = 0.8f;
            return PieceShapeCatalog.ShapeOf(cap.gameObject).Roof.Steepness > SteepRoof ? 1.5f : 1f;
        }

        private static void AddCap(
            Piece cap, BuildingSite site, IReadOnlyList<Vector2> boundary, float thickness, FloorFrame topFrame, List<PlannedPiece> pieces, List<PreviewFace> faces)
        {
            BuildPlan plan = cap == null
                ? null
                : RoofFiller.PlanHip(site, PieceShapeCatalog.ShapeOf(cap.gameObject).Roof, boundary, thickness, CapOverhang, topFrame);
            if (plan == null || plan.Problem != null)
            {
                return;
            }

            foreach (PlannedPiece planned in plan.Pieces)
            {
                planned.Piece = cap;
                pieces.Add(planned);
            }

            faces.AddRange(plan.Faces);
        }

        private BuildPlan WithWarnings(BuildPlan plan, FillRequest request, List<PlannedPiece> newPieces, ShaftOpening opening, Piece cap)
        {
            if (cap == null)
            {
                plan.WithNote("Warning: you know no roof that fits on top, so the rain will come in.");
            }

            if (opening.ObstacleCount > 0)
            {
                plan.WithNote($"Warning: {opening.ObstacleCount} walls or poles stand inside the chimney.");
            }

            int fallingCount = CountFalling(newPieces, PieceShapeCatalog.PrefabOf(request.HeldPiece.gameObject));
            return fallingCount == 0 ? plan : plan.WithNote($"Warning: about {fallingCount} pieces are too weak and will fall. Try a smaller chimney or stronger walls.");
        }

        /// <summary>The preview asks several times per second, mostly for the same chimney.</summary>
        private int CountFalling(List<PlannedPiece> pieces, Piece heldPiece)
        {
            List<Vector3> positions = pieces.ConvertAll(planned => planned.Position);
            bool isSame = _checkedPositions != null && _checkedPositions.SequenceEqual(positions);
            if (isSame && Time.unscaledTime < _nextCheckTime)
            {
                return _fallingCount;
            }

            _checkedPositions = positions;
            _nextCheckTime = Time.unscaledTime + SecondsBetweenChecks;
            _fallingCount = SupportScene.CountFalling(pieces, heldPiece);
            return _fallingCount;
        }

        /// <summary>
        /// The same material as the roof of the house, with the flattest slope there is, comes first. Empty when
        /// the player knows no roof that these walls can carry.
        /// </summary>
        private static List<Piece> FindCaps(FillRequest request, Piece roofOfHouse)
        {
            float strength = StrengthOf(PieceShapeCatalog.PrefabOf(request.HeldPiece.gameObject));
            List<Piece> possible = CapNames
                .Select(capName => ZNetScene.instance.GetPrefab(capName)?.GetComponent<Piece>())
                .Append(roofOfHouse)
                .Where(piece => piece != null && PieceShapeCatalog.ShapeOf(piece.gameObject).Roof != null)
                .Where(piece => request.Player.NoCostCheat() || request.Player.HaveRequirements(piece, Player.RequirementMode.IsKnown))
                .Where(piece => !IsLeaky(piece) && NeededBy(piece) * StrengthMargin <= strength)
                .ToList();
            List<Piece> buildable = possible.FindAll(piece => BuildRunner.HasStation(request.Player, piece));
            return (buildable.Count > 0 ? buildable : possible)
                .Distinct()
                .OrderByDescending(piece => roofOfHouse != null && HasSameMaterials(piece, roofOfHouse))
                .ToList();
        }

        private static float StrengthOf(Piece wall)
        {
            SupportMaterial? material = wall == null ? null : SupportReader.MaterialOf(wall);
            return material?.Max ?? float.MaxValue;
        }

        private static float NeededBy(Piece piece)
        {
            SupportMaterial? material = SupportReader.MaterialOf(piece);
            return material.HasValue ? SupportNetwork.NeededBy(material.Value) : 0f;
        }

        /// <summary>The game lets the rain through pieces with this mark.</summary>
        private static bool IsLeaky(Piece piece) => PieceGeometry.SolidColliders(piece.gameObject).Any(collider => collider.gameObject.CompareTag("leaky"));

        private static bool HasSameMaterials(Piece first, Piece second)
        {
            IEnumerable<string> NamesOf(Piece piece) => piece.m_resources.Select(resource => resource.m_resItem.name);
            return new HashSet<string>(NamesOf(first)).SetEquals(NamesOf(second));
        }

        /// <summary>Low stones are not cut. Half a wall of wood looks fine.</summary>
        private static float OpeningStep(WallShape wall) => wall.Height <= 1.01f ? wall.Height : 0.5f;

        private float OpeningFor(WallShape wall)
        {
            float step = OpeningStep(wall);
            float wanted = _fireOpening < 0f ? DefaultFireOpening : _fireOpening;
            return Mathf.Ceil((wanted / step) - 0.01f) * step;
        }

        /// <summary>Where the chimney stands. The sides can be moved after that.</summary>
        private sealed class Placement
        {
            public const int HoldPointCount = 5;

            /// <summary>The ones before it are the corners.</summary>
            public const int MiddleHoldPoint = 4;

            private readonly Vector2 _start;
            private readonly Vector3? _fire;

            public Placement(Vector3 centre, Quaternion rotation, Vector2Int size, Vector3 player, bool isAroundFire)
            {
                Centre = centre;
                Rotation = rotation;
                Size = DrawnRectangle.OfSize(size);
                _fire = isAroundFire ? centre : (Vector3?)null;
                _start = (Vector2)size * -0.5f;
                FireSide = SideTowards(Quaternion.Inverse(rotation) * (player - centre), size);
            }

            private Placement(Placement original, Vector3 centre, Quaternion rotation, bool isSnapped)
            {
                IsSnapped = isSnapped;
                Centre = centre;
                Rotation = rotation;
                Size = original.Size;
                FireSide = original.FireSide;
                _fire = original._fire;
                _start = original._start;
            }

            /// <summary>The middle of the chimney when it was started. It can be anywhere when only one side was moved.</summary>
            public Vector3 Centre { get; }

            public Quaternion Rotation { get; }

            /// <summary>Then it keeps the height of what it snapped to, also where the ground is higher.</summary>
            public bool IsSnapped { get; }

            /// <summary>A chimney that is moved away from its fire stands on the ground like any other.</summary>
            public bool IsAroundFire => _fire.HasValue
                && PolygonMath.Contains(Boundary(), PieceShapeSource.SeenFromAbove(_fire.Value - Centre));

            /// <summary>The centre at the height where the walls start.</summary>
            public Vector3 Bottom => new Vector3(Centre.x, IsAroundFire && !IsSnapped ? _fire.Value.y : Centre.y, Centre.z);

            public DrawnRectangle Size { get; }

            /// <summary>The number of the side that faced the player at the start. It gets the opening for the fire.</summary>
            public int FireSide { get; }

            public Placement MovedTo(Vector3 centre, Quaternion rotation, bool isSnapped) => new Placement(this, centre, rotation, isSnapped);

            /// <summary>A corner or the middle, seen from the centre before it is turned.</summary>
            public Vector3 HoldPoint(int number)
            {
                if (number == MiddleHoldPoint)
                {
                    return Middle();
                }

                Vector2 corner = CornersBeforeTurning()[number];
                return new Vector3(corner.x, 0f, corner.y);
            }

            /// <summary>The middle of the size it has now, seen from the centre before it is turned.</summary>
            public Vector3 Middle()
            {
                Vector2 middle = _start + ((Vector2)(Size.From + Size.To) * 0.5f);
                return new Vector3(middle.x, 0f, middle.y);
            }

            /// <summary>Counter-clockwise corners around the centre, turned like the world.</summary>
            public List<Vector2> Boundary()
            {
                return CornersBeforeTurning()
                    .Select(corner => PieceShapeSource.SeenFromAbove(Rotation * new Vector3(corner.x, 0f, corner.y)))
                    .ToList();
            }

            private Vector2[] CornersBeforeTurning()
            {
                Vector2 from = _start + Size.From;
                Vector2 to = _start + Size.To;
                return new[] { from, new Vector2(to.x, from.y), to, new Vector2(from.x, to.y) };
            }

            public Vector2 LookInside()
            {
                return PieceShapeSource.SeenFromAbove(Quaternion.Inverse(Rotation) * GameCamera.instance.transform.forward);
            }

            private static int SideTowards(Vector3 direction, Vector2Int size)
            {
                float x = direction.x / size.x;
                float z = direction.z / size.y;
                if (Mathf.Abs(x) > Mathf.Abs(z))
                {
                    return x > 0f ? 1 : 3;
                }

                return z > 0f ? 2 : 0;
            }
        }
    }
}
