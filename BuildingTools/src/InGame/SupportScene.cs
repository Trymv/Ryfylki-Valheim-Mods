using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// The solid parts of planned pieces in a physics world of their own, where nothing in the game can touch them.
    /// Finds out what they rest on in the same way as the game does for built pieces (WearNTear.UpdateSupport).
    /// </summary>
    internal sealed class SupportScene : IDisposable
    {
        private const string SceneName = "RyfylkiBuildingTools_Supports";
        private const float ContactMargin = 0.3f;
        private const float ExtraDistance = 0.1f;
        private const int MostNeighbours = 128;

        private static readonly Collider[] Neighbours = new Collider[MostNeighbours];
        private static readonly int StandingLayers = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
        private static readonly int TerrainLayer = LayerMask.NameToLayer("terrain");
        private static Scene _scene;

        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly Dictionary<(Piece, string), List<Mesh>> _cutMeshes = new Dictionary<(Piece, string), List<Mesh>>();
        private readonly Dictionary<Collider, SolidPiece> _owners = new Dictionary<Collider, SolidPiece>();
        private readonly PhysicsScene _physics;

        public SupportScene()
        {
            if (!_scene.IsValid() || !_scene.isLoaded)
            {
                _scene = SceneManager.CreateScene(SceneName, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            }

            _physics = _scene.GetPhysicsScene();
        }

        /// <summary>How many of the planned pieces would fall down when nothing more is built.</summary>
        /// <param name="heldPiece">For planned pieces that do not tell their kind.</param>
        public static int CountFalling(IReadOnlyList<PlannedPiece> pieces, Piece heldPiece)
        {
            try
            {
                using (SupportScene scene = new SupportScene())
                {
                    List<SolidPiece> solids = pieces
                        .Where(planned => SupportReader.MaterialOf(planned.Piece ?? heldPiece).HasValue)
                        .Select(planned => scene.Add(planned, planned.Piece ?? heldPiece, 0))
                        .ToList();
                    SupportNetwork network = scene.CreateNetwork(solids, 0);
                    return network.Solve().Where((support, i) => !network.IsStable(i, support)).Count();
                }
            }
            catch (Exception exception)
            {
                BuildingToolsPlugin.Log.LogError($"Could not find out whether the pieces stay up: {exception}");
                return 0;
            }
        }

        /// <param name="layer">0 to 31. Only used to ask for contacts with some of the pieces.</param>
        public SolidPiece Add(PlannedPiece planned, Piece prefab, int layer)
        {
            WearNTear wear = prefab.GetComponent<WearNTear>();
            GameObject root = new GameObject("planned");
            SceneManager.MoveGameObjectToScene(root, _scene);
            _objects.Add(root);
            root.transform.SetPositionAndRotation(planned.Position, planned.Rotation);
            SolidPiece piece = new SolidPiece(planned, SupportReader.MaterialOf(prefab).Value, planned.Position + (planned.Rotation * wear.m_comOffset), wear.m_forceCorrectCOMCalculation);
            if (planned.SavedShape == null)
            {
                AddWholeColliders(piece, prefab, root, layer);
            }
            else
            {
                AddCutColliders(piece, prefab, root, layer);
            }

            piece.Colliders.ForEach(collider => _owners.Add(collider, piece));
            return piece;
        }

        public SupportNetwork CreateNetwork(IReadOnlyList<SolidPiece> solids, int layer)
        {
            FinishAdding(solids);
            Dictionary<SolidPiece, int> numbers = new Dictionary<SolidPiece, int>();
            for (int i = 0; i < solids.Count; i++)
            {
                numbers.Add(solids[i], i);
            }

            List<SupportNode> nodes = solids.Select(solid =>
            {
                SupportNode node = new SupportNode(solid.Material);
                AddStandingContacts(solid, node);
                node.Contacts.AddRange(FindPlannedContacts(solid, layer)
                    .Select(contact => SupportContact.WithPiece(numbers[contact.Other], contact.Towards, contact.Distance)));
                return node;
            }).ToList();
            return new SupportNetwork(nodes);
        }

        private static void FinishAdding(IEnumerable<SolidPiece> pieces)
        {
            Physics.SyncTransforms();
            foreach (SolidPiece piece in pieces)
            {
                piece.MeasureBoxes();
            }
        }

        /// <summary>What the piece touches in the real world: the ground, walls, poles and so on.</summary>
        public static void AddStandingContacts(SolidPiece piece, SupportNode node)
        {
            foreach ((Vector3 centre, Vector3 half, Quaternion rotation) in piece.Boxes)
            {
                int count = Physics.OverlapBoxNonAlloc(centre, half, Neighbours, rotation, StandingLayers);
                for (int i = 0; i < count; i++)
                {
                    AddStandingContact(piece, node, Neighbours[i]);
                }
            }
        }

        /// <summary>The planned pieces that this one touches, with the place where they do.</summary>
        public IEnumerable<(SolidPiece Other, Vector3 Towards, float Distance)> FindPlannedContacts(SolidPiece piece, int layer)
        {
            List<(SolidPiece, Vector3, float)> contacts = new List<(SolidPiece, Vector3, float)>();
            foreach ((Vector3 centre, Vector3 half, Quaternion rotation) in piece.Boxes)
            {
                int count = _physics.OverlapBox(centre, half, Neighbours, rotation, 1 << layer, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    bool isPlanned = _owners.TryGetValue(Neighbours[i], out SolidPiece other);
                    if (isPlanned && other != piece)
                    {
                        Vector3 point = ContactPoint(piece.Centre, other.Centre, Neighbours[i]);
                        contacts.Add((other, point - piece.Centre, DistanceBetween(piece, other.Centre, other.Planned.Position)));
                    }
                }
            }

            return contacts;
        }

        public void Remove(IEnumerable<SolidPiece> pieces)
        {
            foreach (SolidPiece piece in pieces)
            {
                GameObject root = piece.Colliders.Count == 0 ? null : piece.Colliders[0].transform.root.gameObject;
                piece.Colliders.ForEach(collider => _owners.Remove(collider));
                if (root != null)
                {
                    _objects.Remove(root);
                    Object.DestroyImmediate(root);
                }
            }
        }

        public void Dispose()
        {
            // At once, so that two plans in the same frame do not see each other's pieces.
            _objects.ForEach(Object.DestroyImmediate);
            foreach (Mesh mesh in _cutMeshes.Values.SelectMany(meshes => meshes))
            {
                Object.Destroy(mesh);
            }
        }

        private static void AddStandingContact(SolidPiece piece, SupportNode node, Collider collider)
        {
            if (collider.attachedRigidbody != null || collider.isTrigger)
            {
                return;
            }

            WearNTear standing = collider.gameObject.layer == TerrainLayer ? null : collider.GetComponentInParent<WearNTear>();
            if (standing == null)
            {
                node.IsOnGround = true;
            }
            else if (standing.m_supports)
            {
                Vector3 centre = standing.transform.position + (standing.transform.rotation * standing.m_comOffset);
                Vector3 towards = ContactPoint(piece.Centre, centre, collider) - piece.Centre;
                node.Contacts.Add(SupportContact.WithStanding(
                    SupportReader.SupportOf(standing), towards, DistanceBetween(piece, centre, standing.transform.position)));
            }
        }

        private static float DistanceBetween(SolidPiece piece, Vector3 otherCentre, Vector3 otherPosition)
        {
            float distance = Vector3.Distance(piece.Centre, otherCentre);
            return ExtraDistance + (piece.UsesOnlyCentres ? distance : Mathf.Min(distance, Vector3.Distance(piece.Centre, otherPosition)));
        }

        /// <summary>Unity cannot find the closest point on a hollow shape, so the game uses the point straight below.</summary>
        private static Vector3 ContactPoint(Vector3 centre, Vector3 otherCentre, Collider other)
        {
            const float LongestDrop = 10f;
            MeshCollider mesh = other as MeshCollider;
            if (mesh == null || mesh.convex)
            {
                return other.ClosestPoint(centre);
            }

            return mesh.Raycast(new Ray(centre, Vector3.down), out RaycastHit hit, LongestDrop) ? hit.point : (centre + otherCentre) * 0.5f;
        }

        private static void AddWholeColliders(SolidPiece piece, Piece prefab, GameObject root, int layer)
        {
            foreach (Collider source in PieceGeometry.SolidColliders(prefab.gameObject).Where(source => IsActive(source, prefab)))
            {
                Transform original = source.transform;
                GameObject child = new GameObject("solid") { layer = layer };
                child.transform.SetParent(root.transform, false);
                child.transform.localPosition = prefab.transform.InverseTransformPoint(original.position);
                child.transform.localRotation = Quaternion.Inverse(prefab.transform.rotation) * original.rotation;
                child.transform.localScale = original.lossyScale;
                Collider copy = CopyCollider(source, child);
                if (copy != null)
                {
                    piece.Colliders.Add(copy);
                }
            }
        }

        /// <summary>A new piece is not worn, so the solid parts of its worn and broken models are not there.</summary>
        private static bool IsActive(Collider source, Piece prefab)
        {
            WearNTear wear = prefab.GetComponent<WearNTear>();
            bool isActive = source.enabled;
            Transform current = source.transform;
            while (isActive && current != null && current != prefab.transform)
            {
                GameObject model = current.gameObject;
                bool isWornModel = model != wear.m_new && (model == wear.m_worn || model == wear.m_broken);
                isActive = !isWornModel && (model.activeSelf || model == wear.m_new);
                current = current.parent;
            }

            return isActive;
        }

        private static Collider CopyCollider(Collider source, GameObject target)
        {
            switch (source)
            {
                case BoxCollider box:
                    BoxCollider newBox = target.AddComponent<BoxCollider>();
                    newBox.center = box.center;
                    newBox.size = box.size;
                    return newBox;
                case CapsuleCollider capsule:
                    CapsuleCollider newCapsule = target.AddComponent<CapsuleCollider>();
                    newCapsule.center = capsule.center;
                    newCapsule.radius = capsule.radius;
                    newCapsule.height = capsule.height;
                    newCapsule.direction = capsule.direction;
                    return newCapsule;
                case SphereCollider sphere:
                    SphereCollider newSphere = target.AddComponent<SphereCollider>();
                    newSphere.center = sphere.center;
                    newSphere.radius = sphere.radius;
                    return newSphere;
                case MeshCollider mesh when mesh.sharedMesh != null:
                    MeshCollider newMesh = target.AddComponent<MeshCollider>();
                    newMesh.convex = mesh.convex;
                    newMesh.sharedMesh = mesh.sharedMesh;
                    return newMesh;
                default:
                    return null;
            }
        }

        private void AddCutColliders(SolidPiece piece, Piece prefab, GameObject root, int layer)
        {
            // Most pieces of a roof are cut in a few ways only.
            (Piece, string) key = (prefab, Convert.ToBase64String(piece.Planned.SavedShape));
            List<TilePart> parts = FloorShapeSerializer.Deserialize(piece.Planned.SavedShape, out CutView view);
            if (!_cutMeshes.TryGetValue(key, out List<Mesh> meshes))
            {
                meshes = CutPiece.CutSolidMeshes(prefab.gameObject, parts, view);
                _cutMeshes.Add(key, meshes);
            }

            GameObject child = new GameObject("solid") { layer = layer };
            child.transform.SetParent(root.transform, false);
            child.transform.localRotation = Quaternion.Inverse(CutPiece.PieceToPlan(view));
            foreach (Mesh mesh in meshes)
            {
                MeshCollider collider = child.AddComponent<MeshCollider>();
                collider.convex = true;
                collider.sharedMesh = mesh;
                piece.Colliders.Add(collider);
            }
        }

        /// <summary>One planned piece in the scene.</summary>
        internal sealed class SolidPiece
        {
            public SolidPiece(PlannedPiece planned, SupportMaterial material, Vector3 centre, bool usesOnlyCentres)
            {
                Planned = planned;
                Material = material;
                Centre = centre;
                UsesOnlyCentres = usesOnlyCentres;
            }

            public PlannedPiece Planned { get; }

            public SupportMaterial Material { get; }

            /// <summary>What the game calls the centre of mass.</summary>
            public Vector3 Centre { get; }

            public bool UsesOnlyCentres { get; }

            public List<Collider> Colliders { get; } = new List<Collider>();

            /// <summary>A bit larger than the solid parts. Everything in them counts as touching.</summary>
            public List<(Vector3 Centre, Vector3 Half, Quaternion Rotation)> Boxes { get; } = new List<(Vector3, Vector3, Quaternion)>();

            public void MeasureBoxes()
            {
                Boxes.Clear();
                Boxes.AddRange(Colliders.Select(BoxAround));
            }

            private static (Vector3, Vector3, Quaternion) BoxAround(Collider collider)
            {
                Vector3 margin = Vector3.one * ContactMargin;
                if (collider is BoxCollider box)
                {
                    Transform transform = box.transform;
                    return (transform.TransformPoint(box.center), (Vector3.Scale(transform.lossyScale, box.size) + margin) * 0.5f, transform.rotation);
                }

                Bounds bounds = collider.bounds;
                return (bounds.center, (bounds.size + margin) * 0.5f, Quaternion.identity);
            }
        }
    }
}
