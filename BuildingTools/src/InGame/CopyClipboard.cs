using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Keeps the last copy for all tools, also after a restart, and plans where it will stand.</summary>
    internal sealed class CopyClipboard
    {
        public const float DegreesPerStep = 22.5f;
        public const float MetresPerStep = 0.25f;

        private readonly string _filePath = Path.Combine(Paths.ConfigPath, BuildingToolsPlugin.PluginId + ".copy.txt");
        private CopiedBuilding _copy;
        private bool _hasTriedFile;
        private IReadOnlyList<PreviewFace> _faces;
        private IReadOnlyList<Vector3> _corners;

        public bool HasCopy
        {
            get
            {
                if (_copy == null && !_hasTriedFile)
                {
                    _hasTriedFile = true;
                    _copy = CopiedBuilding.Load(_filePath);
                }

                return _copy != null;
            }
        }

        /// <param name="origin">The middle of the copy, at the height that should stand on the ground.</param>
        /// <param name="outline">Seen from above, relative to the origin.</param>
        public void Copy(IReadOnlyList<Vector2> outline, Vector3 origin, IEnumerable<Piece> pieces)
        {
            _copy = new CopiedBuilding(outline, pieces.OrderBy(piece => piece.transform.position.y).Select(piece =>
                new PlannedPiece(piece.transform.position - origin, piece.transform.rotation, CutPiece.SavedShapeOf(piece.gameObject))
                {
                    Piece = PieceShapeCatalog.PrefabOf(piece.gameObject)
                }).ToList());
            _faces = null;
            _corners = null;
            _copy.Save(_filePath);
        }

        /// <summary>Where the copy can be held, relative to its middle. Only call this when there is a copy.</summary>
        public IReadOnlyList<Vector3> Corners()
        {
            if (_corners == null)
            {
                List<Vector3> corners = CopyCorners.Find(SnapPointsOfWallsAndFloors());

                // A copy of only furniture has no walls to snap with.
                _corners = corners.Count >= 3 ? corners : _copy.Outline.Select(corner => new Vector3(corner.x, 0f, corner.y)).ToList();
            }

            return _corners;
        }

        /// <summary>The pieces of the copy that meet in one corner.</summary>
        public List<PreviewFace> FacesAt(Vector3 corner)
        {
            const float Tolerance = 0.25f;
            return _copy.Pieces.Where(piece =>
            {
                Bounds bounds = PieceShapeCatalog.BoundsOf(piece.Piece);
                bounds.Expand(Tolerance * 2f);
                return bounds.Contains(Quaternion.Inverse(piece.Rotation) * (corner - piece.Position));
            }).SelectMany(piece => PreviewFaces.ForPiece(piece.Piece, piece.Position, piece.Rotation)).ToList();
        }

        /// <summary>Only call this when there is a copy.</summary>
        /// <param name="corner">Held where the player looks, and snaps to what is built there. Null for the middle, without snapping.</param>
        public BuildPlan PlanPlacing(float turnDegrees, float height, Adjustment adjustment, string note, Vector3? corner = null)
        {
            RaycastHit? hit = Aim.FindPoint();
            if (!hit.HasValue)
            {
                return BuildPlan.Refused("Look at the ground where the copy should stand.");
            }

            Quaternion turn = Quaternion.Euler(0f, turnDegrees, 0f);
            adjustment.BaseTurn = turnDegrees;
            Quaternion levelRotation = turn * adjustment.LevelRotation;
            Vector3? snapPoint = corner.HasValue ? SnapChoice.ClosestTo(hit.Value.point) : null;
            Vector3 held = corner ?? Vector3.zero;
            Vector3 target = snapPoint ?? (corner.HasValue
                ? BuildingToolsPlugin.Instance.Grid.Snapped(Player.m_localPlayer, hit.Value.point)
                : hit.Value.point);
            FloorFrame level = new FloorFrame(target - (levelRotation * held), levelRotation);
            if (!snapPoint.HasValue)
            {
                level = level.AtHeight(target.y);
                level = level.AtHeight(RoomDrawer.HighestGround(_copy.Outline, level));
            }

            // Turned around the corner that is held, so that it stays in its place.
            Vector3 pivot = level.Origin + (levelRotation * held) + (Vector3.up * height) + adjustment.Offset;
            Quaternion rotation = turn * adjustment.Rotation;
            FloorFrame frame = new FloorFrame(pivot - (rotation * held), rotation);
            List<PlannedPiece> pieces = _copy.Pieces.Select(piece => new PlannedPiece(
                frame.Origin + (frame.Rotation * piece.Position), frame.Rotation * piece.Rotation, piece.SavedShape)
            {
                Piece = piece.Piece
            }).ToList();
            BuildPlan plan = BuildPlan.Ready(pieces, FacesOfCopy(), note);
            plan.FacesFrame = frame;
            return snapPoint.HasValue ? plan.WithNote("Snapped") : plan;
        }

        /// <summary>Cut pieces are left out, because their snap points are not where the normal ones are.</summary>
        private List<Vector3> SnapPointsOfWallsAndFloors()
        {
            return _copy.Pieces
                .Where(piece => piece.SavedShape == null && IsWallOrFloor(piece.Piece))
                .SelectMany(piece => SnapPointsOf(piece.Piece).Select(point => piece.Position + (piece.Rotation * point)))
                .ToList();
        }

        private static bool IsWallOrFloor(Piece prefab)
        {
            PieceShape shape = PieceShapeCatalog.ShapeOf(prefab.gameObject);
            return shape.Wall != null || shape.Floor != null;
        }

        private static IEnumerable<Vector3> SnapPointsOf(Piece prefab)
        {
            List<Transform> snapPoints = new List<Transform>();
            prefab.GetSnapPoints(snapPoints);
            return snapPoints.Select(snapPoint => snapPoint.localPosition);
        }

        /// <summary>The same list every time, so the preview of a large copy can be moved instead of made again.</summary>
        private IReadOnlyList<PreviewFace> FacesOfCopy()
        {
            _faces = _faces ?? _copy.Pieces
                .SelectMany(piece => PreviewFaces.ForPiece(piece.Piece, piece.Position, piece.Rotation))
                .ToList();
            return _faces;
        }

        /// <summary>Doors have a moving part too, but they stay where they were built.</summary>
        private static bool CanMoveAround(Piece piece)
        {
            return piece.GetComponentInChildren<Rigidbody>() != null && piece.GetComponentInChildren<Door>() == null;
        }

        /// <summary>Leaves out carts, ships, plants and dug ground, and pieces the player cannot build yet.</summary>
        public static bool CanCopy(Player player, Piece piece)
        {
            Piece prefab = PieceShapeCatalog.PrefabOf(piece.gameObject);
            return prefab != null
                && piece.m_canBeRemoved
                && piece.GetComponent<WearNTear>() != null
                && !CanMoveAround(piece)
                && !NormalBuilding.HasChosenSize(piece.gameObject)
                && piece.GetComponent<TerrainModifier>() == null
                && (player.NoCostCheat() || player.HaveRequirements(prefab, Player.RequirementMode.IsKnown));
        }
    }
}
