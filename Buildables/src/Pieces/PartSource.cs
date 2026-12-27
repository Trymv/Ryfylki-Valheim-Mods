using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>
    /// A model of the game that is used again as a plank, post or bar. Its own directions are turned so that X is the width,
    /// Y the thickness and Z the length.
    /// </summary>
    internal sealed class PartSource
    {
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly Material _wornMaterial;
        private readonly Quaternion _turn;

        private PartSource(Mesh mesh, Material material, Material wornMaterial, Quaternion turn)
        {
            _mesh = mesh;
            _material = material;
            _wornMaterial = wornMaterial;
            _turn = turn;
        }

        /// <param name="wornPath">Where the worn look is. The normal look is used when the piece has none.</param>
        /// <param name="turn">From the directions of the model to width, thickness and length.</param>
        public static PartSource From(GameObject prefab, string path, string wornPath, Quaternion turn)
        {
            Transform model = prefab.transform.Find(path);
            Transform wornModel = prefab.transform.Find(wornPath);
            if (model == null)
            {
                throw new MissingReferenceException($"{prefab.name} has no part {path}");
            }

            Material material = model.GetComponent<MeshRenderer>().sharedMaterial;
            Material worn = wornModel == null ? material : wornModel.GetComponent<MeshRenderer>().sharedMaterial;
            return new PartSource(model.GetComponent<MeshFilter>().sharedMesh, material, worn, turn);
        }

        /// <param name="size">Width, thickness and length.</param>
        public MeshRenderer Place(Transform parent, Vector3 center, Quaternion rotation, Vector3 size, bool isWorn)
        {
            GameObject part = new GameObject("part") { layer = parent.gameObject.layer };
            part.transform.SetParent(parent, false);
            Vector3 sizeInModel = Absolute(Quaternion.Inverse(_turn) * size);
            Bounds bounds = _mesh.bounds;
            Vector3 scale = new Vector3(sizeInModel.x / bounds.size.x, sizeInModel.y / bounds.size.y, sizeInModel.z / bounds.size.z);
            Quaternion turned = rotation * _turn;
            part.transform.localRotation = turned;
            part.transform.localScale = scale;
            part.transform.localPosition = center - (turned * Vector3.Scale(bounds.center, scale));
            part.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = isWorn ? _wornMaterial : _material;
            return renderer;
        }

        /// <summary>From one point to another, for beams and posts.</summary>
        public MeshRenderer PlaceBetween(Transform parent, Vector3 from, Vector3 to, float width, float thickness, bool isWorn)
        {
            Vector3 line = to - from;
            Vector3 up = Mathf.Abs(Vector3.Dot(line.normalized, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
            return Place(parent, (from + to) * 0.5f, Quaternion.LookRotation(line, up), new Vector3(width, thickness, line.magnitude), isWorn);
        }

        private static Vector3 Absolute(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    }
}
