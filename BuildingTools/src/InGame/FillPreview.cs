using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    internal enum PreviewKind
    {
        Refused,
        Build,
        Swap,
        Remove,

        /// <summary>The box around what will be copied. Weaker, because the player must see what is inside.</summary>
        Selection,

        /// <summary>The side of that box which the wheel moves.</summary>
        ChosenSide
    }

    /// <summary>Shows a see-through layer where the pieces will be built.</summary>
    internal sealed class FillPreview : IDisposable
    {
        private static readonly Color AllowedFill = new Color(0.25f, 0.9f, 0.35f, 0.35f);
        private static readonly Color AllowedLine = new Color(0.6f, 1f, 0.65f, 0.9f);
        private static readonly Color RefusedFill = new Color(1f, 0.25f, 0.2f, 0.35f);
        private static readonly Color RefusedLine = new Color(1f, 0.5f, 0.4f, 0.9f);

        private static readonly Color RemoveFill = new Color(1f, 0.55f, 0.1f, 0.4f);
        private static readonly Color RemoveLine = new Color(1f, 0.8f, 0.4f, 0.9f);

        private static readonly Color SwapFill = new Color(0.25f, 0.6f, 1f, 0.35f);
        private static readonly Color SwapLine = new Color(0.65f, 0.85f, 1f, 0.9f);

        private static readonly Color SelectionFill = new Color(0.25f, 0.9f, 0.35f, 0.1f);

        private static readonly Color ChosenSideFill = new Color(1f, 0.9f, 0.2f, 0.2f);
        private static readonly Color ChosenSideLine = new Color(1f, 0.95f, 0.5f, 0.9f);

        private IReadOnlyList<PreviewFace> _shownFaces;
        private PreviewKind _shownKind;
        private GameObject _previewObject;
        private Mesh _mesh;
        private Material _material;

        public void Show(IReadOnlyList<PreviewFace> faces, PreviewKind kind, FloorFrame? frame = null)
        {
            if (faces.Count == 0)
            {
                Hide();
                return;
            }

            CreateObjectIfMissing();

            // Positions far from the middle of the map lose precision, so the mesh starts at the first corner.
            Vector3 origin = frame.HasValue ? Vector3.zero : faces[0].Corners[0];
            _previewObject.transform.SetPositionAndRotation(frame?.Origin ?? origin, frame?.Rotation ?? Quaternion.identity);
            _previewObject.SetActive(true);
            if (kind == _shownKind && AreSame(faces, _shownFaces))
            {
                return;
            }

            _shownFaces = faces;
            _shownKind = kind;
            PreviewMeshBuilder builder = new PreviewMeshBuilder(origin);
            (Color fill, Color line) = ColorsOf(kind);
            foreach (PreviewFace face in HiddenFaceRemover.VisibleParts(faces))
            {
                builder.AddFace(face, fill, line);
            }

            builder.WriteTo(_mesh);
        }

        /// <summary>Plans are made again many times each second, mostly with the same result.</summary>
        private static bool AreSame(IReadOnlyList<PreviewFace> faces, IReadOnlyList<PreviewFace> shownFaces)
        {
            return ReferenceEquals(faces, shownFaces)
                || (shownFaces != null && faces.Count == shownFaces.Count && faces.Zip(shownFaces, (face, shown) =>
                    face.Corners.SequenceEqual(shown.Corners) && face.LineWidths.SequenceEqual(shown.LineWidths)).All(isSame => isSame));
        }

        private static (Color Fill, Color Line) ColorsOf(PreviewKind kind)
        {
            switch (kind)
            {
                case PreviewKind.Build:
                    return (AllowedFill, AllowedLine);
                case PreviewKind.Swap:
                    return (SwapFill, SwapLine);
                case PreviewKind.Selection:
                    return (SelectionFill, AllowedLine);
                case PreviewKind.ChosenSide:
                    return (ChosenSideFill, ChosenSideLine);
                case PreviewKind.Remove:
                    return (RemoveFill, RemoveLine);
                default:
                    return (RefusedFill, RefusedLine);
            }
        }

        public void Hide()
        {
            if (_previewObject != null)
            {
                _previewObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            Object.Destroy(_previewObject);
            Object.Destroy(_mesh);
            Object.Destroy(_material);
        }

        private void CreateObjectIfMissing()
        {
            // The object disappears when the player leaves the world, so it may have to be made again.
            if (_previewObject != null)
            {
                return;
            }

            _shownFaces = null;
            _mesh = _mesh != null ? _mesh : new Mesh { name = "RyfylkiBuildingTools_Preview", indexFormat = IndexFormat.UInt32 };
            _material = _material != null ? _material : new Material(Shader.Find("Sprites/Default"));
            _previewObject = new GameObject("RyfylkiBuildingTools_Preview");
            _previewObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = _previewObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private sealed class PreviewMeshBuilder
        {
            private const float LineLift = 0.005f;

            private readonly Vector3 _origin;
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Color> _colors = new List<Color>();
            private readonly List<int> _triangles = new List<int>();

            public PreviewMeshBuilder(Vector3 origin)
            {
                _origin = origin;
            }

            public void AddFace(PreviewFace face, Color fillColor, Color lineColor)
            {
                AddPolygon(face.Corners, fillColor);
                Vector3 normal = face.Normal;
                Vector3 lift = normal * (normal.y < 0f ? -LineLift : LineLift);
                for (int i = 0; i < face.Corners.Count; i++)
                {
                    if (face.LineWidths[i] > 0f)
                    {
                        Vector3 start = face.Corners[i] + lift;
                        Vector3 end = face.Corners[(i + 1) % face.Corners.Count] + lift;
                        Vector3 side = Vector3.Cross(normal, (end - start).normalized) * (face.LineWidths[i] * 0.5f);
                        AddPolygon(new[] { start - side, end - side, end + side, start + side }, lineColor);
                    }
                }
            }

            public void WriteTo(Mesh mesh)
            {
                mesh.Clear();
                mesh.SetVertices(_vertices);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateBounds();
            }

            private void AddPolygon(IReadOnlyList<Vector3> corners, Color color)
            {
                int firstIndex = _vertices.Count;
                _vertices.AddRange(corners.Select(corner => corner - _origin));
                _colors.AddRange(corners.Select(_ => color));
                for (int i = 1; i < corners.Count - 1; i++)
                {
                    _triangles.AddRange(new[] { firstIndex, firstIndex + i, firstIndex + i + 1 });
                }
            }
        }
    }
}
