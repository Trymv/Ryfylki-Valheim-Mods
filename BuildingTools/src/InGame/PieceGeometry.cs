using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal static class PieceGeometry
    {
        /// <summary>
        /// Position of a child relative to the piece, built from local values only. Going through world
        /// coordinates would lose precision far from the middle of the map.
        /// </summary>
        public static Matrix4x4 ChildToPiece(Transform child, Transform piece)
        {
            Matrix4x4 matrix = Matrix4x4.identity;
            Transform current = child;
            while (current != null && current != piece)
            {
                matrix = Matrix4x4.TRS(current.localPosition, current.localRotation, current.localScale) * matrix;
                current = current.parent;
            }

            return matrix;
        }

        /// <summary>
        /// The solid parts of a piece. The fragments that some pieces break into have colliders as well, but they are
        /// loose things that are only there after the piece is gone.
        /// </summary>
        public static IEnumerable<Collider> SolidColliders(GameObject pieceObject)
        {
            return pieceObject.GetComponentsInChildren<Collider>(true)
                .Where(collider => !collider.isTrigger && collider.GetComponentInParent<Rigidbody>(true) == null);
        }

        /// <summary>A new piece is not worn, so the parts of its worn and broken models are not there.</summary>
        public static bool IsPartOfNewPiece(Transform part, Piece prefab)
        {
            WearNTear wear = prefab.GetComponent<WearNTear>();
            bool isActive = true;
            Transform current = part;
            while (isActive && current != null && current != prefab.transform)
            {
                GameObject model = current.gameObject;
                bool isNewModel = wear != null && model == wear.m_new;
                bool isWornModel = wear != null && !isNewModel && (model == wear.m_worn || model == wear.m_broken);
                isActive = !isWornModel && (model.activeSelf || isNewModel);
                current = current.parent;
            }

            return isActive;
        }

        /// <summary>The simpler models that are only shown from far away.</summary>
        public static HashSet<Renderer> FarAwayModels(GameObject pieceObject)
        {
            return new HashSet<Renderer>(pieceObject.GetComponentsInChildren<LODGroup>(true)
                .SelectMany(group => group.GetLODs().Skip(1).SelectMany(level => level.renderers)
                    .Except(group.GetLODs().Take(1).SelectMany(level => level.renderers))));
        }

        /// <summary>The box around everything solid in the piece, relative to the piece.</summary>
        public static Bounds? SolidBounds(GameObject pieceObject)
        {
            Bounds? combined = null;
            foreach (Collider collider in pieceObject.GetComponentsInChildren<Collider>(true).Where(item => !item.isTrigger))
            {
                Bounds? localBounds = LocalBounds(collider);
                if (localBounds.HasValue)
                {
                    Matrix4x4 toPiece = ChildToPiece(collider.transform, pieceObject.transform);
                    combined = Combine(combined, Transformed(localBounds.Value, toPiece));
                }
            }

            return combined;
        }

        /// <summary>The solid shape of a collider as a model that can be cut.</summary>
        public static MeshData SolidModel(Collider collider, Matrix4x4 toPiece)
        {
            if (collider is MeshCollider mesh && mesh.sharedMesh != null)
            {
                return InPieceCoordinates(MeshReader.Read(mesh.sharedMesh, toPiece));
            }

            Bounds? bounds = LocalBounds(collider);
            return bounds.HasValue ? BoxModel(bounds.Value, toPiece) : null;
        }

        private static MeshData InPieceCoordinates(MeshData source)
        {
            MeshData model = new MeshData();
            model.Submeshes.AddRange(source.Submeshes);
            model.Vertices.AddRange(source.Vertices.Select(vertex =>
            {
                vertex.Position = vertex.PiecePosition;
                return vertex;
            }));
            return model;
        }

        private static MeshData BoxModel(Bounds bounds, Matrix4x4 toPiece)
        {
            MeshData model = new MeshData();
            model.Vertices.AddRange(CornersOf(bounds).Select(corner =>
            {
                Vector3 position = toPiece.MultiplyPoint3x4(corner);
                return new MeshVertex { Position = position, PiecePosition = position, Normal = Vector3.up };
            }));

            // Corner numbers count x as 1, y as 2 and z as 4.
            model.Submeshes.Add(new List<int>
            {
                0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2,
                1, 3, 7, 1, 7, 5, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3
            });
            return model;
        }

        private static IEnumerable<Vector3> CornersOf(Bounds bounds)
        {
            return Enumerable.Range(0, 8).Select(corner => bounds.center + Vector3.Scale(
                bounds.extents,
                new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f)));
        }

        public static Bounds? LocalBounds(Collider collider)
        {
            switch (collider)
            {
                case BoxCollider box:
                    return new Bounds(box.center, box.size);
                case CapsuleCollider capsule:
                    return new Bounds(capsule.center, SizeOf(capsule));
                case MeshCollider mesh when mesh.sharedMesh != null:
                    return mesh.sharedMesh.bounds;
                default:
                    return null;
            }
        }

        private static Vector3 SizeOf(CapsuleCollider capsule)
        {
            Vector3 size = Vector3.one * (capsule.radius * 2f);
            size[capsule.direction] = Mathf.Max(capsule.height, size[capsule.direction]);
            return size;
        }

        private static Bounds Combine(Bounds? first, Bounds second)
        {
            if (first.HasValue)
            {
                second.Encapsulate(first.Value);
            }

            return second;
        }

        private static Bounds Transformed(Bounds bounds, Matrix4x4 matrix)
        {
            Bounds result = new Bounds(matrix.MultiplyPoint3x4(bounds.center), Vector3.zero);
            foreach (Vector3 corner in CornersOf(bounds))
            {
                result.Encapsulate(matrix.MultiplyPoint3x4(corner));
            }

            return result;
        }
    }
}
