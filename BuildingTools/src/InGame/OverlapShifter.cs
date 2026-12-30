using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Two pieces with a side in exactly the same place blink, because the graphics card cannot tell which one is in
    /// front. The model of one of them is moved a few millimetres. Only what is seen on this computer changes: the
    /// piece itself, its snap points and the world file stay the same.
    /// </summary>
    internal sealed class OverlapShifter
    {
        private const float CellSize = 4f;
        private const float SmallestOverlap = 0.02f;
        private const float SamePlaneTolerance = 0.01f;
        private const float MetresPerLevel = 0.003f;
        private const int LevelCount = 5;
        private const double MillisecondsPerFrame = 1.5;

        private readonly BuildingToolsPlugin _plugin;
        private readonly Queue<WearNTear> _waiting = new Queue<WearNTear>();
        private readonly Dictionary<Vector3Int, List<PlacedModel>> _cells = new Dictionary<Vector3Int, List<PlacedModel>>();
        private readonly Stopwatch _stopwatch = new Stopwatch();
        private ZNetScene _world;
        private int _lastFrameWithNews;
        private int _shiftedCount;

        public OverlapShifter(BuildingToolsPlugin plugin)
        {
            _plugin = plugin;
            plugin.HasNoBlinking.SettingChanged += (_, __) => StartAgain();
        }

        /// <summary>The piece is looked at a bit later, when cut pieces have got their shape.</summary>
        public void OnPieceCreated(WearNTear piece)
        {
            if (_plugin.HasNoBlinking.Value)
            {
                _waiting.Enqueue(piece);
                _lastFrameWithNews = Time.frameCount;
            }
        }

        public void Update()
        {
            if (_world != ZNetScene.instance)
            {
                _world = ZNetScene.instance;
                _cells.Clear();
            }

            if (_waiting.Count == 0 || _lastFrameWithNews == Time.frameCount)
            {
                return;
            }

            _stopwatch.Restart();
            while (_waiting.Count > 0 && _stopwatch.Elapsed.TotalMilliseconds < MillisecondsPerFrame)
            {
                Place(_waiting.Dequeue());
            }

            if (_waiting.Count == 0 && _shiftedCount > 0 && _plugin.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"Moved the models of {_shiftedCount} overlapping pieces a few millimetres against blinking");
                _shiftedCount = 0;
            }
        }

        /// <summary>Puts every model back, and begins from the start when the setting is on.</summary>
        private void StartAgain()
        {
            foreach (PlacedModel model in _cells.Values.SelectMany(cell => cell).Distinct().Where(model => model.IsStanding).ToList())
            {
                model.MoveTo(0);
            }

            _cells.Clear();
            _waiting.Clear();
            if (_plugin.HasNoBlinking.Value)
            {
                WearNTear.GetAllInstances().ForEach(OnPieceCreated);
            }
        }

        private void Place(WearNTear wear)
        {
            Piece piece = wear == null ? null : wear.GetComponent<Piece>();
            if (piece == null || !BuildingSite.IsStanding(piece) || IsMoving(piece.gameObject) || NormalBuilding.HasChosenSize(piece.gameObject))
            {
                return;
            }

            PlacedModel model = new PlacedModel(piece);
            List<List<PlacedModel>> cells = CellsAround(model.Box.Around);
            List<PlacedModel> blinking = cells.SelectMany(cell => cell).Distinct()
                .Where(other => other.IsStanding && other.Piece != piece && IsBlinking(model, other))
                .ToList();
            if (blinking.Count > 0 && model.CanMove)
            {
                model.MoveTo(Enumerable.Range(0, LevelCount).OrderBy(level => blinking.Count(other => other.Level == level)).First());
                _shiftedCount += model.Level > 0 ? 1 : 0;
            }

            cells.ForEach(cell =>
            {
                cell.RemoveAll(other => !other.IsStanding);
                cell.Add(model);
            });
        }

        /// <summary>Ships and carts move, and an animation would put the parts of a door back.</summary>
        private static bool IsMoving(GameObject pieceObject)
        {
            return pieceObject.GetComponent<Rigidbody>() != null || pieceObject.GetComponentInChildren<Animator>(true) != null;
        }

        /// <summary>Round logs of the same kind have a side in the same place whatever the angle between the walls is.</summary>
        private static bool IsBlinking(PlacedModel first, PlacedModel second)
        {
            return first.Box.IsInside(second.Box, SmallestOverlap)
                && (first.PrefabName == second.PrefabName || first.Box.HasSideInSamePlane(second.Box, SamePlaneTolerance));
        }

        private List<List<PlacedModel>> CellsAround(Bounds bounds)
        {
            Vector3Int first = CellAt(bounds.min);
            Vector3Int last = CellAt(bounds.max);
            List<List<PlacedModel>> cells = new List<List<PlacedModel>>();
            for (int x = first.x; x <= last.x; x++)
            {
                for (int y = first.y; y <= last.y; y++)
                {
                    for (int z = first.z; z <= last.z; z++)
                    {
                        cells.Add(FindOrAddCell(new Vector3Int(x, y, z)));
                    }
                }
            }

            return cells;
        }

        private static Vector3Int CellAt(Vector3 point) => Vector3Int.FloorToInt(point / CellSize);

        private List<PlacedModel> FindOrAddCell(Vector3Int position)
        {
            if (!_cells.TryGetValue(position, out List<PlacedModel> cell))
            {
                cell = new List<PlacedModel>();
                _cells.Add(position, cell);
            }

            return cell;
        }

        /// <summary>A built piece, and how far its model is moved.</summary>
        private sealed class PlacedModel
        {
            private readonly List<(Transform Part, Vector3 Position, Vector3 Step)> _parts;

            public PlacedModel(Piece piece)
            {
                Piece = piece;
                PrefabName = Utils.GetPrefabName(piece.gameObject);
                Box = BoxOf(piece);
                _parts = PartsOf(piece.transform);
            }

            public Piece Piece { get; }

            public string PrefabName { get; }

            public TurnedBox Box { get; }

            public int Level { get; private set; }

            public bool IsStanding => Piece != null;

            public bool CanMove => _parts.Count > 0;

            public void MoveTo(int level)
            {
                Level = level;
                foreach ((Transform part, Vector3 position, Vector3 step) in _parts.Where(moved => moved.Part != null))
                {
                    part.localPosition = position + (step * level);
                }
            }

            /// <summary>
            /// Every step goes along all three axes, so it helps for floors and for walls in all directions. The piece itself
            /// must not move, so a model without an object of its own stays.
            /// </summary>
            private static List<(Transform Part, Vector3 Position, Vector3 Step)> PartsOf(Transform root)
            {
                HashSet<Transform> models = new HashSet<Transform>(root.GetComponentsInChildren<MeshRenderer>(true).Select(renderer => renderer.transform));
                if (models.Contains(root))
                {
                    return new List<(Transform Part, Vector3 Position, Vector3 Step)>();
                }

                return models.Where(model => !IsBelowAny(model, models))
                    .Select(model => (model, model.localPosition, PieceGeometry.ChildToPiece(model.parent, root).inverse.MultiplyVector(Vector3.one * MetresPerLevel)))
                    .ToList();
            }

            private static bool IsBelowAny(Transform model, HashSet<Transform> models)
            {
                Transform parent = model.parent;
                while (parent != null && !models.Contains(parent))
                {
                    parent = parent.parent;
                }

                return parent != null;
            }

            private static TurnedBox BoxOf(Piece piece)
            {
                Piece prefab = PieceShapeCatalog.PrefabOf(piece.gameObject);
                Bounds bounds = PieceShapeCatalog.BoundsOf(prefab == null ? piece : prefab);
                CutPiece cutPiece = piece.GetComponent<CutPiece>();
                bounds = cutPiece == null ? bounds : cutPiece.BoundsOfRest(bounds);
                Transform transform = piece.transform;
                return new TurnedBox(
                    transform.position + (transform.rotation * bounds.center), transform.right, transform.up, transform.forward, bounds.extents);
            }
        }
    }
}
