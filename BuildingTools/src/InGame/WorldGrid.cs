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
        private const float MarkerReach = 10f;
        private const float MarkerHalfWidth = 0.09f;
        private const float MarkerLift = 0.02f;

        private static readonly Color NormalColor = new Color(1f, 1f, 1f, 0.4f);
        private static readonly Color BrightColor = new Color(1f, 0.8f, 0.35f, 0.75f);
        private static readonly Color MarkerColor = new Color(0.35f, 0.9f, 1f, 0.9f);

        private static readonly Dictionary<GridPoints, string> PointNames = new Dictionary<GridPoints, string>
        {
            [GridPoints.None] = "off",
            [GridPoints.Crossings] = "where lines cross",
            [GridPoints.LineMiddles] = "middle of the lines",
            [GridPoints.SquareMiddles] = "middle of the squares"
        };

        private readonly BuildingToolsPlugin _plugin;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        // The game only knows the height of the ground at every whole metre, and asking for it is slow.
        private readonly Dictionary<Vector2Int, float> _groundHeights = new Dictionary<Vector2Int, float>();
        private GameObject _gridObject;
        private Mesh _mesh;
        private Material _material;
        private bool _isOn;
        private GridPoints _snapPoints = GridPoints.None;
        private float _nextCheckTime;
        private float _nextUpdateTime;

        /// <summary>In metres along the lines of the grid.</summary>
        private Vector2Int _centre;

        /// <summary>Null when the grid follows the ground.</summary>
        private float? _floorLevel;

        public WorldGrid(BuildingToolsPlugin plugin)
        {
            _plugin = plugin;
        }

        private GridSnapping Lines => new GridSnapping(_plugin.GridSize.Value, _plugin.GridRotation.Value);

        /// <summary>True in the frame when a key of the grid is pressed, so the same key does not open a menu of the game.</summary>
        public bool IsPressingKey(Player player)
        {
            return player != null && player == Player.m_localPlayer && _plugin.HasGrid.Value && player.InPlaceMode()
                && HeldKeys.IsBuildKeyHeld && ZInput.GetKeyDown(_plugin.GridKey.Value, false);
        }

        public void HandleKeys()
        {
            Player player = Player.m_localPlayer;
            if (IsPressingKey(player) && FillController.CanTakeInput(player))
            {
                string state = HeldKeys.IsShiftHeld ? ChooseNextSnapPoints() : Toggle();
                _nextCheckTime = 0f;
                _nextUpdateTime = 0f;
                player.Message(MessageHud.MessageType.TopLeft, state);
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
            Vector2 offset = Lines.OffsetToGrid(points.Select(PieceShapeSource.SeenFromAbove), _snapPoints);
            Vector3 position = ghostPiece.transform.position + new Vector3(offset.x, 0f, offset.y);
            if (IsAllowedAt(position, ghostPiece))
            {
                ghostPiece.transform.position = position;
            }
        }

        /// <summary>The closest chosen point of the grid, or the same point when snapping is off.</summary>
        public Vector3 Snapped(Player player, Vector3 point)
        {
            if (!IsSnapping(player))
            {
                return point;
            }

            Vector2 offset = Lines.OffsetToGrid(new[] { PieceShapeSource.SeenFromAbove(point) }, _snapPoints);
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

        private string Toggle()
        {
            _isOn = !_isOn;
            return _isOn
                ? $"World grid on ({_plugin.GridSize.Value} m, {_plugin.GridRotation.Value:0.#} degrees), snapping: {PointNames[_snapPoints]}"
                : "World grid off";
        }

        private string ChooseNextSnapPoints()
        {
            if (!_isOn)
            {
                return $"Turn on the world grid first ({_plugin.SimKey.Value} + {_plugin.GridKey.Value})";
            }

            _snapPoints = (GridPoints)(((int)_snapPoints + 1) % PointNames.Count);
            return $"Snapping to the world grid: {PointNames[_snapPoints]}";
        }

        private bool IsSnapping(Player player) => _isOn && _snapPoints != GridPoints.None && _plugin.HasGrid.Value && player == Player.m_localPlayer;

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
            Vector2Int spot = Vector2Int.RoundToInt(Lines.ToGrid(PieceShapeSource.SeenFromAbove(position)));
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
            _groundHeights.Clear();

            // Positions far from the middle of the map lose precision, so the mesh starts at the player.
            GridSnapping lines = Lines;
            Vector2 origin = lines.ToWorld(_centre);
            _gridObject.transform.SetPositionAndRotation(
                new Vector3(origin.x, playerHeight, origin.y), Quaternion.Euler(0f, _plugin.GridRotation.Value, 0f));
            float HeightAt(Vector2 place) => (_floorLevel ?? GroundAt(lines.ToWorld(_centre + place), playerHeight)) - playerHeight + Lift;
            int size = _plugin.GridSize.Value;
            for (int offset = -Reach; offset <= Reach; offset++)
            {
                AddLineIfOnGrid(_centre.x + offset, size, along => new Vector2Int(offset, along), Vector3.right, HeightAt);
                AddLineIfOnGrid(_centre.y + offset, size, along => new Vector2Int(along, offset), Vector3.forward, HeightAt);
            }

            AddSnapPoints(size, HeightAt);

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
            _gridObject.SetActive(true);
        }

        /// <summary>Between the whole metres the height is a mix of the four closest ones.</summary>
        private float GroundAt(Vector2 place, float heightWhenUnknown)
        {
            // A turned grid hits whole metres only almost exactly.
            const float SamePlace = 0.001f;
            Vector2Int corner = Vector2Int.FloorToInt(place + (Vector2.one * SamePlace));
            Vector2 share = Vector2.Max(place - corner, Vector2.zero);
            float near = MixedAlongX(corner, share.x, heightWhenUnknown);
            return share.y < SamePlace ? near : Mathf.Lerp(near, MixedAlongX(corner + Vector2Int.up, share.x, heightWhenUnknown), share.y);
        }

        private float MixedAlongX(Vector2Int corner, float share, float heightWhenUnknown)
        {
            return Mathf.Lerp(GroundAtMetre(corner, heightWhenUnknown), GroundAtMetre(corner + Vector2Int.right, heightWhenUnknown), share);
        }

        private float GroundAtMetre(Vector2Int place, float heightWhenUnknown)
        {
            if (!_groundHeights.TryGetValue(place, out float height))
            {
                height = Heightmap.GetHeight(new Vector3(place.x, 0f, place.y), out float ground) ? ground : heightWhenUnknown;
                _groundHeights[place] = height;
            }

            return height;
        }

        /// <summary>Shows where pieces snap to, close to the player.</summary>
        private void AddSnapPoints(int size, Func<Vector2, float> heightAt)
        {
            Vector2Int first = Vector2Int.FloorToInt((_centre - (Vector2.one * MarkerReach)) / size);
            int count = Mathf.CeilToInt(2f * MarkerReach / size) + 1;
            for (int x = 0; x < count; x++)
            {
                for (int z = 0; z < count; z++)
                {
                    foreach (Vector2 place in GridSnapping.PlacesOf(_snapPoints))
                    {
                        AddMarkerIfClose(((first + new Vector2(x, z) + place) * size) - _centre, heightAt);
                    }
                }
            }
        }

        private void AddMarkerIfClose(Vector2 place, Func<Vector2, float> heightAt)
        {
            if (place.magnitude > MarkerReach)
            {
                return;
            }

            Vector3 middle = new Vector3(place.x, heightAt(place) + MarkerLift, place.y);
            int first = _vertices.Count;
            _vertices.AddRange(new[] { Vector3.left, Vector3.forward, Vector3.right, Vector3.back }.Select(side => middle + (side * MarkerHalfWidth)));
            _colors.AddRange(Enumerable.Repeat(MarkerColor, 4));
            _triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        private void AddLineIfOnGrid(int coordinate, int size, Func<int, Vector2Int> pointAt, Vector3 side, Func<Vector2, float> heightAt)
        {
            if (coordinate % size != 0)
            {
                return;
            }

            Color color = coordinate % (size * CellsBetweenBrightLines) == 0 ? BrightColor : NormalColor;
            for (int along = -Reach; along <= Reach; along++)
            {
                Vector2Int point = pointAt(along);
                Vector3 position = new Vector3(point.x, heightAt(point), point.y);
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
            __result = __result && !BuildingToolsPlugin.Instance.Grid.IsPressingKey(__instance);
        }
    }
}
