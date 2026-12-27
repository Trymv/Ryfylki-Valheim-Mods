using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>One of the see-through sheets that together are the water surface from below.</summary>
    internal sealed class SurfaceLayer
    {
        private readonly GameObject _sheet;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly float[] _strengths;
        private readonly Color[] _colors;

        /// <summary>The strengths tell how clear the sheet is at each point. They never change.</summary>
        public SurfaceLayer(Transform parent, SurfaceNet net, Texture2D texture, int queue, float[] strengths)
        {
            _strengths = strengths;
            _colors = new Color[net.Places.Length];
            _mesh = new Mesh { name = parent.name, vertices = net.Places, triangles = net.Triangles };
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * SurfaceNet.OuterEdge));
            _mesh.MarkDynamic();
            _sheet = new GameObject(parent.name);
            _sheet.transform.SetParent(parent, false);
            _sheet.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer model = _sheet.AddComponent<MeshRenderer>();
            _material = new Material(Shader.Find("Sprites/Default")) { renderQueue = queue, mainTexture = texture };
            model.sharedMaterial = _material;
            model.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            model.receiveShadows = false;
        }

        public void SetActive(bool isActive) => _sheet.SetActive(isActive);

        public void MoveTexture(Vector2[] positions) => _mesh.uv = positions;

        public void SetColors(Color[] colors)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                _colors[i] = colors[i];
                _colors[i].a = _strengths[i];
            }

            _mesh.colors = _colors;
        }

        /// <summary>The sheet itself is already gone when another world was loaded.</summary>
        public void Destroy()
        {
            Object.Destroy(_material);
            Object.Destroy(_mesh);
        }
    }
}
