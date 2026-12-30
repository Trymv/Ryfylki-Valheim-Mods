using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Gives a normal floor, roof, wall or pole piece its cut shape. The shape is saved with the piece, so it comes
    /// back when the world loads. Without this mod the piece is simply an uncut piece.
    /// </summary>
    internal sealed class CutPiece : MonoBehaviour
    {
        private const string SnapPointTag = "snappoint";

        // The physics engine cannot build a solid shape from a splinter, and nobody can stand on one.
        private const float SmallestSolidArea = 0.01f;

        // The first version of the mod had another name. Changing this key would uncut every saved piece.
        private static readonly int SavedShapeKey = "SimsBuilding_FloorShape".GetStableHashCode();

        // Shapes are cut as seen from above, so other pieces are laid down first: poles so that their top points
        // to x, and walls so that it points to z.
        private static readonly Quaternion PoleLaidDown = Quaternion.Euler(0f, 0f, -90f);
        private static readonly Quaternion WallLaidDown = Quaternion.Euler(90f, 0f, 0f);

        private static byte[] _shapeForNextPiece;
        private static bool _isWaitingForPiece;
        private static ZDOID _createdPieceId;

        private readonly List<SharedCutMesh> _usedMeshes = new List<SharedCutMesh>();
        private string _shapeKey;
        private bool _isApplied;

        public IReadOnlyList<TilePart> Parts { get; private set; } = new List<TilePart>();

        public CutView View { get; private set; }

        /// <summary>Null for an uncut piece.</summary>
        public static byte[] SavedShapeOf(GameObject pieceObject)
        {
            return pieceObject.GetComponent<ZNetView>()?.GetZDO()?.GetByteArray(SavedShapeKey);
        }

        /// <summary>Runs the action, which must create one piece, gives it the shape and returns its id.</summary>
        public static ZDOID CreatePiece(byte[] shape, Action placePiece)
        {
            _shapeForNextPiece = shape;
            _isWaitingForPiece = true;
            _createdPieceId = ZDOID.None;
            try
            {
                placePiece();
            }
            finally
            {
                _isWaitingForPiece = false;
                _shapeForNextPiece = null;
            }

            return _createdPieceId;
        }

        /// <summary>A few pieces have no health, so they are only noticed when the game writes down who built them.</summary>
        public static void OnPieceWithoutHealthCreated(Piece piece)
        {
            ZDO savedData = _isWaitingForPiece ? piece.GetComponent<ZNetView>()?.GetZDO() : null;
            if (savedData != null)
            {
                _isWaitingForPiece = false;
                _createdPieceId = savedData.m_uid;
            }
        }

        public static void OnPieceCreated(GameObject pieceObject)
        {
            ZDO savedData = pieceObject.GetComponent<ZNetView>()?.GetZDO();
            if (savedData == null)
            {
                return;
            }

            if (_isWaitingForPiece)
            {
                _isWaitingForPiece = false;
                _createdPieceId = savedData.m_uid;
                if (_shapeForNextPiece != null)
                {
                    savedData.Set(SavedShapeKey, _shapeForNextPiece);
                }
            }

            byte[] shape = savedData.GetByteArray(SavedShapeKey);
            CutView view = CutView.Above;
            List<TilePart> parts = shape == null ? null : FloorShapeSerializer.Deserialize(shape, out view);
            if (parts != null && parts.Count > 0)
            {
                pieceObject.AddComponent<CutPiece>().Initialize(parts, view, Convert.ToBase64String(shape));
            }
        }

        private void Initialize(List<TilePart> parts, CutView view, string shapeKey)
        {
            _shapeKey = shapeKey;
            Parts = parts;
            View = view;

            // Some pieces turn their model at random while they are created. Wait until that is done.
            if (GetComponentInChildren<RandomPieceRotation>(true) == null)
            {
                Apply();
            }
        }

        private void Start() => Apply();

        private void OnDestroy()
        {
            _usedMeshes.ForEach(SharedCutMeshes.Release);
            _usedMeshes.Clear();
        }

        private void Apply()
        {
            if (_isApplied)
            {
                return;
            }

            _isApplied = true;
            Stopwatch cutting = Stopwatch.StartNew();
            try
            {
                CutModels();
                ReplaceColliders();
                MoveSnapPoints();
            }
            catch (Exception exception)
            {
                BuildingToolsPlugin.Log.LogError($"Could not cut {name}, so it keeps its normal shape: {exception}");
            }

            CutTimer.AddPiece(cutting.Elapsed.TotalMilliseconds);
        }

        /// <summary>The box around what is left of a piece with these bounds.</summary>
        public Bounds BoundsOfRest(Bounds whole)
        {
            Quaternion toPlan = PieceToPlan(View);
            Vector3 centre = toPlan * whole.center;
            Vector3 half = toPlan * whole.extents;
            List<Vector2> corners = Parts.SelectMany(part => part.Polygon.Points).ToList();
            Vector2 min = corners.Aggregate(Vector2.Min);
            Vector2 max = corners.Aggregate(Vector2.Max);
            Quaternion toPiece = Quaternion.Inverse(toPlan);
            Vector3 size = toPiece * new Vector3(max.x - min.x, Mathf.Abs(half.y) * 2f, max.y - min.y);
            return new Bounds(
                toPiece * new Vector3((min.x + max.x) * 0.5f, centre.y + Parts[0].ModelHeight, (min.y + max.y) * 0.5f),
                new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)));
        }

        /// <summary>Turns a piece so that it can be cut as if it was seen from above.</summary>
        public static Quaternion PieceToPlan(CutView view)
        {
            switch (view)
            {
                case CutView.Side:
                    return PoleLaidDown;
                case CutView.Front:
                    return WallLaidDown;
                default:
                    return Quaternion.identity;
            }
        }

        /// <summary>
        /// The solid shape of a piece after it is cut, turned with <see cref="PieceToPlan"/>. It is cut like the
        /// model, so that sloping roofs stay sloping.
        /// </summary>
        public static List<Mesh> CutSolidMeshes(GameObject pieceObject, IReadOnlyList<TilePart> parts, CutView view)
        {
            return PieceGeometry.SolidColliders(pieceObject)
                .SelectMany(collider => CutSolidMeshes(collider, ChildToPlan(collider.transform, pieceObject.transform, view), parts))
                .ToList();
        }

        private static IEnumerable<Mesh> CutSolidMeshes(Collider collider, Matrix4x4 toPlan, IReadOnlyList<TilePart> parts)
        {
            MeshData solidModel = PieceGeometry.SolidModel(collider, toPlan);
            return solidModel == null
                ? Enumerable.Empty<Mesh>()
                : parts.Where(part => part.Polygon.Area > SmallestSolidArea)
                    .Select(part => MeshCutter.Cut(solidModel, new[] { part }))
                    .Where(cutModel => cutModel.Vertices.Count >= 4)
                    .Select(cutModel => MeshReader.ToMesh(cutModel, "cut_collider"));
        }

        private static Matrix4x4 ChildToPlan(Transform child, Transform piece, CutView view)
        {
            Matrix4x4 childToPiece = PieceGeometry.ChildToPiece(child, piece);
            return view == CutView.Above ? childToPiece : Matrix4x4.Rotate(PieceToPlan(view)) * childToPiece;
        }

        private void CutModels()
        {
            foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>(true).Where(filter => filter.sharedMesh != null))
            {
                meshFilter.sharedMesh = FindCutMesh(meshFilter.sharedMesh, meshFilter.transform);
                meshFilter.GetComponent<Renderer>()?.ResetBounds();
            }
        }

        private Mesh FindCutMesh(Mesh source, Transform owner)
        {
            Matrix4x4 meshToPlan = ChildToPlan(owner, transform, View);
            return Share(CutMeshKey.ForModel(source, meshToPlan, _shapeKey), () => new List<Mesh>
            {
                MeshReader.ToMesh(MeshCutter.Cut(MeshReader.Read(source, meshToPlan), Parts), source.name + "_cut")
            })[0];
        }

        private List<Mesh> FindCutSolidMeshes(Collider collider)
        {
            Matrix4x4 toPlan = ChildToPlan(collider.transform, transform, View);
            return Share(CutMeshKey.ForCollider(collider, toPlan, _shapeKey), () => CutSolidMeshes(collider, toPlan, Parts).ToList());
        }

        /// <summary>The meshes belong to all pieces that are cut like this one, so they must not be changed.</summary>
        private List<Mesh> Share(CutMeshKey key, Func<List<Mesh>> cut)
        {
            SharedCutMesh shared = SharedCutMeshes.Get(key, cut);
            _usedMeshes.Add(shared);
            return shared.Meshes;
        }

        private void ReplaceColliders()
        {
            List<Collider> oldColliders = PieceGeometry.SolidColliders(gameObject).ToList();
            if (oldColliders.Count == 0)
            {
                return;
            }

            GameObject solidObject = CreateSolidObject(oldColliders[0]);
            foreach (Mesh mesh in oldColliders.SelectMany(FindCutSolidMeshes))
            {
                MeshCollider newCollider = solidObject.AddComponent<MeshCollider>();
                newCollider.convex = true;
                newCollider.sharedMaterial = oldColliders[0].sharedMaterial;
                newCollider.sharedMesh = mesh;
            }

            // Must be gone at once, because the game reads the colliders for its support check.
            oldColliders.ForEach(DestroyImmediate);
        }

        private GameObject CreateSolidObject(Collider template)
        {
            GameObject solidObject = new GameObject("cut_collider") { layer = template.gameObject.layer, tag = template.gameObject.tag };
            solidObject.transform.SetParent(transform, false);
            solidObject.transform.localRotation = Quaternion.Inverse(PieceToPlan(View));
            return solidObject;
        }

        /// <summary>
        /// A cut piece sits in the middle of what is left. Floors and roofs should still snap along their
        /// grid, and walls and poles at the ends of what is left.
        /// </summary>
        private void MoveSnapPoints()
        {
            Vector3 offset = new Vector3(Parts[0].ModelOffset.x, Parts[0].ModelHeight, Parts[0].ModelOffset.y);
            bool endsAtCut = View != CutView.Above || PieceShapeCatalog.ShapeOf(gameObject).Wall != null;
            List<Vector2> corners = Parts.SelectMany(part => part.Polygon.Points).ToList();
            foreach (Transform snapPoint in transform.Cast<Transform>().Where(child => child.CompareTag(SnapPointTag)))
            {
                Vector3 position = (PieceToPlan(View) * snapPoint.localPosition) + offset;
                if (endsAtCut)
                {
                    position.x = Mathf.Clamp(position.x, corners.Min(corner => corner.x), corners.Max(corner => corner.x));
                    position.z = Mathf.Clamp(position.z, corners.Min(corner => corner.y), corners.Max(corner => corner.y));
                }

                snapPoint.localPosition = Quaternion.Inverse(PieceToPlan(View)) * position;
            }
        }
    }
}
