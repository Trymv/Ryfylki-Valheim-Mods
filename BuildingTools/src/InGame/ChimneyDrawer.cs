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

        private Placement _placement;
        private float _fireOpening = -1f;
        private float? _shownFireOpening;
        private Piece _cap;
        private string _capChosenFor;
        private List<Vector3> _checkedPositions;
        private float _nextCheckTime;
        private int _fallingCount;

        public bool HasStarted => _placement != null;

        public void Reset()
        {
            _placement = null;
            _capChosenFor = null;
        }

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
                : BuildPlan.Step(placement.IsAroundFire ? "Click to start around this fire" : "Click to start here (scroll to turn)", () => _placement = placement, start.Faces);
        }

        private static bool IsFire(Piece piece) => piece != null && piece.GetComponentInChildren<Fireplace>() != null;

        private static Placement CreatePlacement(FillRequest request, Vector3 aim, Piece target)
        {
            bool isFire = IsFire(target);
            float corner = WallRowLayout.SettingsFor(request.HeldShape.Wall, 0f, 0).CornerThickness;
            int smallest = corner > 0f ? 3 : 2;
            Vector2Int size = new Vector2Int(smallest, smallest);
            Vector3 centre = aim;
            Quaternion rotation = Quaternion.Euler(0f, request.TurnDegrees, 0f);
            if (isFire)
            {
                Piece prefab = PieceShapeCatalog.PrefabOf(target.gameObject);
                Vector3 space = PieceShapeCatalog.BoundsOf(prefab == null ? target : prefab).size + (Vector3.one * (corner + SpaceAroundFire));
                size = Vector2Int.Max(size, new Vector2Int(Mathf.CeilToInt(space.x), Mathf.CeilToInt(space.z)));
                centre = target.transform.position;
                rotation = Quaternion.Euler(0f, target.transform.eulerAngles.y, 0f);
            }
            else
            {
                centre = BuildingToolsPlugin.Instance.Grid.Snapped(request.Player, aim);
            }

            return new Placement(centre, rotation, size, request.Player.transform.position, isFire);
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
            WallShape wall = request.HeldShape.Wall;
            List<Vector2> boundary = placement.Boundary();
            FloorFrame frame = new FloorFrame(placement.Centre, Quaternion.identity);
            // On a slope the fire must stay in front of its opening, so the walls go into the ground there.
            frame = placement.IsAroundFire ? frame : frame.AtHeight(RoomDrawer.HighestGround(boundary, frame));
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
                    + "Scroll: move the side you look at, Shift + scroll: opening for the fire");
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
            private readonly Quaternion _rotation;
            private readonly Vector2 _start;

            public Placement(Vector3 centre, Quaternion rotation, Vector2Int size, Vector3 player, bool isAroundFire)
            {
                Centre = centre;
                IsAroundFire = isAroundFire;
                Size = DrawnRectangle.OfSize(size);
                _rotation = rotation;
                _start = (Vector2)size * -0.5f;
                FireSide = SideTowards(Quaternion.Inverse(rotation) * (player - centre), size);
            }

            public Vector3 Centre { get; }

            public bool IsAroundFire { get; }

            public DrawnRectangle Size { get; }

            /// <summary>The number of the side that faced the player at the start. It gets the opening for the fire.</summary>
            public int FireSide { get; }

            /// <summary>Counter-clockwise corners around the centre, turned like the world.</summary>
            public List<Vector2> Boundary()
            {
                Vector2 from = _start + Size.From;
                Vector2 to = _start + Size.To;
                return new[] { from, new Vector2(to.x, from.y), to, new Vector2(from.x, to.y) }
                    .Select(corner => PieceShapeSource.SeenFromAbove(_rotation * new Vector3(corner.x, 0f, corner.y)))
                    .ToList();
            }

            public Vector2 LookInside()
            {
                return PieceShapeSource.SeenFromAbove(Quaternion.Inverse(_rotation) * GameCamera.instance.transform.forward);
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
