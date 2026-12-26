using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Lines around the player that always lie at the same places in the world. They follow the ground, or are level
    /// with the floor that the player looks at.
    /// </summary>
    internal sealed class WorldGrid : IDisposable
    {
        private const int Reach = 24;
        private const int MetresBeforeMove = 4;
        private const int CellsBetweenBrightLines = 5;
        private const float SecondsBetweenChecks = 0.2f;

        // The ground can change below the grid at any time.
        private const float SecondsBetweenUpdates = 1f;
        private const float LineWidth = 0.035f;
        private const float Lift = 0.05f;
        private const float SmallestLevelChange = 0.05f;
        private const float SteepestFloor = 0.9f;

        private static readonly Color NormalColor = new Color(1f, 1f, 1f, 0.4f);
        private static readonly Color BrightColor = new Color(1f, 0.8f, 0.35f, 0.75f);

        private readonly BuildingToolsPlugin _plugin;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private GameObject _gridObject;
        private Mesh _mesh;
        private Material _material;
        private bool _isOn;
        private bool _isSnapping;
        private float _nextCheckTime;
        private float _nextUpdateTime;
        private Vector2Int _centre;

        /// <summary>Null when the grid follows the ground.</summary>
        private float? _floorLevel;

        public WorldGrid(BuildingToolsPlugin plugin)
        {
            _plugin = plugin;
        }

        /// <summary>True in the frame when the grid is switched, so the same key does not open a menu of the game.</summary>
        public bool IsPressingToggle(Player player)
        {
            return player != null && player == Player.m_localPlayer && _plugin.HasGrid.Value && player.InPlaceMode()
                && HeldKeys.IsBuildKeyHeld && ZInput.GetKeyDown(_plugin.GridKey.Value, false);
        }

        public void HandleKeys()
        {
            Player player = Player.m_localPlayer;
            if (IsPressingToggle(player) && FillController.CanTakeInput(player))
            {
                Toggle(HeldKeys.IsShiftHeld);
                _nextCheckTime = 0f;
                _nextUpdateTime = 0f;
                player.Message(MessageHud.MessageType.TopLeft, DescribeState());
            }
        }

        /// <summary>Moves the ghost piece sideways to the grid. Like in the game, holding Shift lets it go free.</summary>
        public void Snap(Player player, GameObject ghostPiece)
        {
            if (!IsSnapping(player) || !ghostPiece.activeInHierarchy || HoePieces.IsHoldingHoe(player) || HeldKeys.IsShiftHeld)
            {
                return;
            }

            List<Transform> snapPoints = new List<Transform>();
            ghostPiece.GetComponent<Piece>().GetSnapPoints(snapPoints);
            IEnumerable<Vector3> points = snapPoints.Count > 0 ? snapPoints.Select(point => point.position) : new[] { ghostPiece.transform.position };
            Vector2 offset = GridSnapping.OffsetToGrid(points.Select(PieceShapeSource.SeenFromAbove), _plugin.GridSize.Value);
            Vector3 position = ghostPiece.transform.position + new Vector3(offset.x, 0f, offset.y);
            if (IsAllowedAt(position, ghostPiece))
            {
                ghostPiece.transform.position = position;
            }
        }

        /// <summary>The closest crossing of two lines, or the same point when snapping is off.</summary>
        public Vector3 Snapped(Player player, Vector3 point)
        {
            if (!IsSnapping(player))
            {
                return point;
            }

            Vector2 offset = GridSnapping.OffsetToGrid(new[] { PieceShapeSource.SeenFromAbove(point) }, _plugin.GridSize.Value);
            return point + new Vector3(offset.x, 0f, offset.y);
        }

        public void Update()
        {
            Player player = Player.m_localPlayer;
            if (!_isOn || !_plugin.HasGrid.Value || player == null || !player.InPlaceMode())
            {
                Hide();
                return;
            }

            if (Time.unscaledTime < _nextCheckTime)
            {
                return;
            }

            _nextCheckTime = Time.unscaledTime + SecondsBetweenChecks;
            bool hasMoved = FollowPlayer(player.transform.position) | FollowFloor();
            if (hasMoved || Time.unscaledTime >= _nextUpdateTime || _gridObject == null || !_gridObject.activeSelf)
            {
                _nextUpdateTime = Time.unscaledTime + SecondsBetweenUpdates;
                Build(player.transform.position.y);
            }
        }

        public void Dispose()
        {
            Object.Destroy(_gridObject);
            Object.Destroy(_mesh);
            Object.Destroy(_material);
        }

        private void Toggle(bool isAboutSnapping)
        {
            if (isAboutSnapping)
            {
                // Snapping to lines that cannot be seen would be confusing, so they are shown as well.
                _isSnapping = !(_isOn && _isSnapping);
                _isOn = true;
            }
            else
            {
                _isOn = !_isOn;
            }
        }

        private string DescribeState()
        {
            return _isOn ? $"World grid on ({_plugin.GridSize.Value} m), snapping {(_isSnapping ? "on" : "off")}" : "World grid off";
        }

        private bool IsSnapping(Player player) => _isOn && _isSnapping && _plugin.HasGrid.Value && player == Player.m_localPlayer;

        /// <summary>The game has checked the place where the piece was, and never puts two of the same in one place.</summary>
        private static bool IsAllowedAt(Vector3 position, GameObject ghostPiece)
        {
            const float SamePlace = 0.05f;
            List<Piece> pieces = new List<Piece>();
            Piece.GetAllPiecesInRadius(position, SamePlace, pieces);
            return !Location.IsInsideNoBuildLocation(position)
                && PrivateArea.CheckAccess(position, 0f, false)
                && !pieces.Exists(piece => PieceShapeCatalog.PrefabOf(piece.gameObject)?.name == ghostPiece.name
                    && Quaternion.Angle(piece.transform.rotation, ghostPiece.transform.rotation) < 1f);
        }

        private void Hide()
        {
            if (_gridObject != null)
            {
                _gridObject.SetActive(false);
            }
        }

        private bool FollowPlayer(Vector3 position)
        {
            Vector2Int spot = new Vector2Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.z));
            Vector2Int offset = spot - _centre;
            bool hasMoved = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) >= MetresBeforeMove;
            _centre = hasMoved ? spot : _centre;
            return hasMoved;
        }

        /// <summary>Walls and the sky do not tell which floor the player works on, so the grid stays as it was.</summary>
        private bool FollowFloor()
        {
            RaycastHit? hit = Aim.FindPoint();
            bool isPiece = hit.HasValue && hit.Value.collider.GetComponentInParent<Piece>() != null;
            if (!hit.HasValue || (isPiece && hit.Value.normal.y < SteepestFloor))
            {
                return false;
            }

            float? level = isPiece ? hit.Value.point.y : (float?)null;
            bool isSame = level.HasValue == _floorLevel.HasValue
                && Mathf.Abs((level ?? 0f) - (_floorLevel ?? 0f)) < SmallestLevelChange;
            _floorLevel = isSame ? _floorLevel : level;
            return !isSame;
        }

        private void Build(float playerHeight)
        {
            CreateObjectIfMissing();
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();

            // Positions far from the middle of the map lose precision, so the mesh starts at the player.
            Vector3 origin = new Vector3(_centre.x, playerHeight, _centre.y);
            _gridObject.transform.position = origin;
            float[,] heights = ReadHeights(playerHeight);
            int size = _plugin.GridSize.Value;
            for (int offset = -Reach; offset <= Reach; offset++)
            {
                AddLineIfOnGrid(_centre.x + offset, size, along => new Vector2Int(offset, along), Vector3.right, heights);
                AddLineIfOnGrid(_centre.y + offset, size, along => new Vector2Int(along, offset), Vector3.forward, heights);
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
            _gridObject.SetActive(true);
        }

        /// <summary>Heights compared to the player, for every metre. The ground has its own points at the same places.</summary>
        private float[,] ReadHeights(float playerHeight)
        {
            const int Count = (2 * Reach) + 1;
            float[,] heights = new float[Count, Count];
            for (int x = 0; x < Count; x++)
            {
                for (int z = 0; z < Count; z++)
                {
                    float height = _floorLevel ?? GroundAt(_centre.x + x - Reach, _centre.y + z - Reach, playerHeight);
                    heights[x, z] = height - playerHeight + Lift;
                }
            }

            return heights;
        }

        private static float GroundAt(int x, int z, float heightWhenUnknown)
        {
            return Heightmap.GetHeight(new Vector3(x, 0f, z), out float height) ? height : heightWhenUnknown;
        }

        private void AddLineIfOnGrid(int coordinate, int size, Func<int, Vector2Int> pointAt, Vector3 side, float[,] heights)
        {
            if (coordinate % size != 0)
            {
                return;
            }

            Color color = coordinate % (size * CellsBetweenBrightLines) == 0 ? BrightColor : NormalColor;
            for (int along = -Reach; along <= Reach; along++)
            {
                Vector2Int point = pointAt(along);
                Vector3 position = new Vector3(point.x, heights[point.x + Reach, point.y + Reach], point.y);
                Color faded = color;
                faded.a *= Mathf.Clamp01(1.2f - (new Vector2(point.x, point.y).magnitude / Reach));
                int first = _vertices.Count;
                _vertices.Add(position - (side * (LineWidth * 0.5f)));
                _vertices.Add(position + (side * (LineWidth * 0.5f)));
                _colors.Add(faded);
                _colors.Add(faded);
                if (along < Reach)
                {
                    _triangles.AddRange(new[] { first, first + 1, first + 2, first + 1, first + 3, first + 2 });
                }
            }
        }

        private void CreateObjectIfMissing()
        {
            // The object disappears when the player leaves the world, so it may have to be made again.
            if (_gridObject != null)
            {
                return;
            }

            _mesh = _mesh != null ? _mesh : new Mesh { name = "RyfylkiBuildingTools_Grid" };
            _material = _material != null ? _material : new Material(Shader.Find("Sprites/Default"));
            _gridObject = new GameObject("RyfylkiBuildingTools_Grid");
            _gridObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = _gridObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    /// <summary>G alone opens a menu of the game.</summary>
    [HarmonyPatch(typeof(Player), "CheckKeyboardRadialPressed")]
    internal static class DoNotOpenMenuWithGridKeyPatch
    {
        private static void Postfix(Player __instance, ref bool __result)
        {
            __result = __result && !BuildingToolsPlugin.Instance.Grid.IsPressingToggle(__instance);
        }
    }
}
