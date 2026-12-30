using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Puts down a box or cylinder and copies the pieces inside it.</summary>
    internal sealed class AreaCopier
    {
        private const float RequiredShareInside = 0.85f;
        private const float LargestPieceReach = 10f;
        private const float RightAngle = 90f;
        private const int LargeStep = 5;
        private const float LineWidth = 0.05f;

        private readonly MoveGrip _grip = new MoveGrip();
        private SelectionVolume _volume;
        private Vector3 _origin;
        private Quaternion _turn;
        private float _turnOfHouse;
        private int _turnSteps;
        private float _height;
        private bool _isPutDown;
        private bool _isMoving;

        /// <summary>True when the box is put down.</summary>
        public bool HasStarted => _isPutDown;

        /// <summary>What the player can do with the box now. Empty before it is put down.</summary>
        public string Help { get; private set; } = string.Empty;

        public void Reset()
        {
            _volume = null;
            _turnSteps = 0;
            _height = 0f;
            _isPutDown = false;
            _isMoving = false;
            Help = string.Empty;
        }

        /// <summary>Picks up the box with the size it has, so it can be put down somewhere else.</summary>
        public void StartMoving(Adjustment adjustment)
        {
            _grip.PickUp(_origin - (Vector3.up * _height), _turn * adjustment.Rotation, MiddleOfVolume());
            _isPutDown = false;
            _isMoving = true;
        }

        public void ChooseCorner(Adjustment adjustment)
        {
            FloorFrame frame = FrameOf(adjustment);
            Transform camera = GameCamera.instance.transform;
            Quaternion toVolume = Quaternion.Inverse(frame.Rotation);
            _volume.ChooseCorner(toVolume * (camera.position - frame.Origin), toVolume * camera.forward);
        }

        /// <summary>Chooses the side from where the player looks, and shows it together with the corner.</summary>
        public void Aim(Adjustment adjustment, FillPreview sidePreview, CornerAxes axes)
        {
            if (!HasStarted)
            {
                sidePreview.Hide();
                axes.Hide();
                Help = _isMoving ? _volume.SizeText : string.Empty;
                return;
            }

            FloorFrame frame = FrameOf(adjustment);
            _volume.ChooseSide(Quaternion.Inverse(frame.Rotation) * GameCamera.instance.transform.forward);
            Help = DescribeKeys();
            sidePreview.Show(ChosenSideFaces(frame), PreviewKind.ChosenSide);
            if (_volume.IsCircle)
            {
                axes.Hide();
            }
            else
            {
                axes.Show(frame.Origin + (frame.Rotation * _volume.CornerPosition), frame.Rotation, _volume.Corner, _volume.ChosenSide);
            }
        }

        public void ReadWheel(int steps)
        {
            int size = HeldKeys.IsShiftHeld ? steps * LargeStep : steps;
            if (!HasStarted && HeldKeys.IsShiftHeld)
            {
                _height += steps * CopyClipboard.MetresPerStep;
            }
            else if (!HasStarted)
            {
                _turnSteps += steps;
            }
            else if (HeldKeys.IsControlHeld && HeldKeys.IsShiftHeld)
            {
                _volume.MoveBottom(steps);
            }
            else if (HeldKeys.IsControlHeld)
            {
                _volume.MoveTop(steps);
            }
            else
            {
                _volume.MoveChosenSide(size);
            }
        }

        /// <param name="boxFaces">The surface of the box, which is shown apart from the pieces.</param>
        /// <param name="onCopied">Runs after the click that copies.</param>
        public BuildPlan Plan(Player player, bool isCircle, Adjustment adjustment, System.Action onCopied, out IReadOnlyList<PreviewFace> boxFaces)
        {
            if (HasStarted)
            {
                FloorFrame frame = FrameOf(adjustment);
                boxFaces = FacesOf(_volume, frame);
                return PlanCopying(player, frame, onCopied);
            }

            Vector3? place = _isMoving ? _grip.Follow(TurnNow() * adjustment.Rotation, MiddleOfVolume()) : FindFirstPlace();
            if (!place.HasValue)
            {
                boxFaces = new List<PreviewFace>();
                return BuildPlan.Refused("Look at the ground or a floor.");
            }

            Vector3 point = BuildingToolsPlugin.Instance.Grid.Snapped(player, place.Value) + (Vector3.up * _height);
            Quaternion turn = TurnNow();

            // Only the first look decides on which side of the aim the box lies. Otherwise it would jump from side to side.
            _volume = _volume ?? new SelectionVolume(isCircle, LookIn(turn * adjustment.Rotation));
            adjustment.BaseTurn = turn.eulerAngles.y;
            boxFaces = FacesOf(_volume, new FloorFrame(point + adjustment.Offset, turn * adjustment.Rotation));
            return BuildPlan.Step($"Click to put the {(isCircle ? "circle" : "box")} down here\nScroll: turn, Shift + scroll: up and down ({_height:+0.##;-0.##;0} m)", () =>
            {
                (_origin, _turn, _isPutDown, _isMoving) = (point, turn, true, false);
            });
        }

        private Quaternion TurnNow() => Quaternion.Euler(0f, _turnOfHouse + (_turnSteps * CopyClipboard.DegreesPerStep), 0f);

        private Vector3 MiddleOfVolume() => new Vector3(_volume.Centre.x, 0f, _volume.Centre.z);

        private Vector3? FindFirstPlace()
        {
            RaycastHit? hit = InGame.Aim.FindPoint();
            if (hit.HasValue)
            {
                FollowHouse(hit.Value);
            }

            return hit?.point;
        }

        private BuildPlan PlanCopying(Player player, FloorFrame frame, System.Action onCopied)
        {
            List<Piece> inside = PiecesInside(frame);
            List<Piece> pieces = inside.FindAll(piece => CopyClipboard.CanCopy(player, piece));
            int limit = BuildingToolsPlugin.Instance.MaximumCopiedPieceCount.Value;
            List<PreviewFace> faces = pieces.Take(limit).SelectMany(piece => PreviewFaces.ForPiece(
                PieceShapeCatalog.PrefabOf(piece.gameObject), piece.transform.position, piece.transform.rotation)).ToList();
            if (pieces.Count == 0)
            {
                return BuildPlan.Refused("No pieces inside yet");
            }

            if (pieces.Count > limit)
            {
                return BuildPlan.Refused($"{pieces.Count} pieces inside. The limit for copies is {limit}.", faces);
            }

            string leftOut = inside.Count > pieces.Count ? $" ({inside.Count - pieces.Count} more cannot be copied)" : string.Empty;
            return BuildPlan.Step($"Click to copy {pieces.Count} pieces{leftOut}", () =>
            {
                LogCopy(pieces, inside);
                Copy(pieces, frame.Origin.y);
                onCopied();
            }, faces);
        }

        private static void LogCopy(List<Piece> pieces, List<Piece> inside)
        {
            if (BuildingToolsPlugin.Instance.IsLoggingDetails.Value)
            {
                string leftOut = string.Join(", ", inside.Except(pieces).Select(piece => Utils.GetPrefabName(piece.gameObject)).Distinct());
                BuildingToolsPlugin.Log.LogInfo($"Copied {pieces.Count} of {inside.Count} pieces, left out: {(leftOut.Length > 0 ? leftOut : "none")}");
            }
        }

        private FloorFrame FrameOf(Adjustment adjustment)
        {
            return new FloorFrame(_origin + adjustment.Offset, _turn * adjustment.Rotation);
        }

        private string DescribeKeys()
        {
            string corner = _volume.IsCircle ? string.Empty : "Right-click: choose the closest corner, ";
            return $"{_volume.SizeText}\nScroll: move the {NameOfChosenSide()}, Shift + scroll: faster\n"
                + $"{corner}{MoveKey.Key}: move everything\n"
                + "Ctrl + scroll: always the top, Ctrl + Shift + scroll: always the bottom";
        }

        private string NameOfChosenSide()
        {
            if (_volume.ChosenSide.y != 0)
            {
                return _volume.ChosenSide.y > 0 ? "top" : "bottom";
            }

            return _volume.IsCircle ? "edge" : "yellow side";
        }

        private List<PreviewFace> ChosenSideFaces(FloorFrame frame)
        {
            Vector3Int side = _volume.ChosenSide;
            List<Vector2> outline = _volume.Outline();
            if (side.y != 0)
            {
                return new List<PreviewFace> { LevelFace(outline, frame, side.y > 0 ? _volume.Top : _volume.Bottom) };
            }

            return Enumerable.Range(0, outline.Count)
                .Select(i => (Start: outline[i], End: outline[(i + 1) % outline.Count]))
                .Where(wall => _volume.IsCircle || IsWallOn(side, wall.Start, wall.End))
                .Select(wall => new PreviewFace(WallCorners(wall.Start, wall.End, _volume, frame),
                    Enumerable.Repeat(_volume.IsCircle ? 0f : LineWidth, 4).ToList()))
                .ToList();
        }

        private bool IsWallOn(Vector3Int side, Vector2 start, Vector2 end)
        {
            Vector2 fromCentre = ((start + end) * 0.5f) - PieceShapeSource.SeenFromAbove(_volume.Centre);
            Vector2 direction = PieceShapeSource.SeenFromAbove(side);
            return Vector2.Dot(fromCentre.normalized, direction) > 0.9f;
        }

        /// <summary>What was level with the start of the box will be level with the ground at the new place.</summary>
        private static void Copy(List<Piece> pieces, float groundHeight)
        {
            List<Vector2> corners = pieces.SelectMany(CornersFromAbove).ToList();
            Vector2 middle = new Vector2(
                (corners.Min(corner => corner.x) + corners.Max(corner => corner.x)) * 0.5f,
                (corners.Min(corner => corner.y) + corners.Max(corner => corner.y)) * 0.5f);
            BuildingToolsPlugin.Instance.Clipboard.Copy(
                PolygonMath.ConvexHull(corners.Select(corner => corner - middle)), new Vector3(middle.x, groundHeight, middle.y), pieces);
        }

        private static IEnumerable<Vector2> CornersFromAbove(Piece piece)
        {
            Bounds bounds = new SolidPart(piece).Bounds;
            return Enumerable.Range(0, 8).Select(i => piece.transform.TransformPoint(new Vector3(
                (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                (i & 4) == 0 ? bounds.min.z : bounds.max.z))).Select(PieceShapeSource.SeenFromAbove);
        }

        private List<Piece> PiecesInside(FloorFrame frame)
        {
            List<Piece> close = new List<Piece>();
            Vector3 centre = frame.Origin + (frame.Rotation * _volume.Centre);
            Piece.GetAllPiecesInRadius(centre, _volume.Reach + LargestPieceReach, close);
            return close.FindAll(piece => BuildingSite.IsStanding(piece)
                && PieceShapeCatalog.PrefabOf(piece.gameObject) != null
                && ShareInside(piece, frame) >= RequiredShareInside);
        }

        private float ShareInside(Piece piece, FloorFrame frame)
        {
            SolidPart solid = new SolidPart(piece);

            // Relative to the volume first, because positions far from the middle of the map lose precision.
            Vector3 position = Quaternion.Inverse(frame.Rotation) * (piece.transform.position - frame.Origin);
            Quaternion rotation = Quaternion.Inverse(frame.Rotation) * piece.transform.rotation;
            return _volume.ShareInside(solid.Bounds.min, solid.Bounds.max, point => position + (rotation * point), solid.Contains);
        }

        /// <summary>The box starts parallel to the last house the player looked at.</summary>
        private void FollowHouse(RaycastHit hit)
        {
            Piece piece = hit.collider.GetComponentInParent<Piece>();
            if (piece != null)
            {
                // The smallest turn that makes it parallel, so the box does not swing around to the other side of the aim.
                float difference = piece.transform.eulerAngles.y - _turnOfHouse;
                _turnOfHouse += Mathf.Repeat(difference + (RightAngle * 0.5f), RightAngle) - (RightAngle * 0.5f);
            }
        }

        private static Vector2 LookIn(Quaternion rotation)
        {
            Vector3 look = Quaternion.Inverse(rotation) * GameCamera.instance.transform.forward;
            return new Vector2(look.x, look.z);
        }

        private static List<PreviewFace> FacesOf(SelectionVolume volume, FloorFrame frame)
        {
            List<Vector2> outline = volume.Outline();
            List<PreviewFace> faces = new List<PreviewFace>
            {
                LevelFace(outline, frame, volume.Bottom),
                LevelFace(outline, frame, volume.Top)
            };
            faces.AddRange(outline.Select((start, i) => new PreviewFace(
                WallCorners(start, outline[(i + 1) % outline.Count], volume, frame),
                new[] { volume.HasPostAt(i) ? LineWidth : 0f, 0f, 0f, 0f })));
            return faces;
        }

        private static PreviewFace LevelFace(List<Vector2> outline, FloorFrame frame, float height)
        {
            return new PreviewFace(outline.ConvertAll(corner => frame.ToWorld(corner, height)), outline.ConvertAll(_ => LineWidth));
        }

        private static Vector3[] WallCorners(Vector2 start, Vector2 end, SelectionVolume volume, FloorFrame frame)
        {
            return new[]
            {
                frame.ToWorld(start, volume.Top), frame.ToWorld(start, volume.Bottom),
                frame.ToWorld(end, volume.Bottom), frame.ToWorld(end, volume.Top)
            };
        }
    }
}
