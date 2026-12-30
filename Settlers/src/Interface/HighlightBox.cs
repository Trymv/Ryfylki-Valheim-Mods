using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace RyfylkiSettlers.Interface
{
    /// <summary>A coloured box around a thing, which is also seen through walls.</summary>
    internal sealed class HighlightBox
    {
        private const float Room = 0.06f;
        private const float LineWidth = 0.035f;
        private const float FillStrength = 0.3f;

        private static readonly Bounds s_person = new Bounds(new Vector3(0f, 0.95f, 0f), new Vector3(0.8f, 1.9f, 0.8f));

        /// <summary>One way along all twelve edges of a cube. A few are passed twice.</summary>
        private static readonly int[] s_edgePath = { 0, 1, 3, 2, 0, 4, 5, 7, 6, 4, 5, 1, 3, 7, 6, 2 };

        private readonly GameObject _root;
        private readonly LineRenderer _edges;
        private readonly Mesh _mesh = new Mesh { name = "Ryfylki highlight" };
        private Component _thing;
        private Color _color;

        public HighlightBox()
        {
            _root = new GameObject("Ryfylki highlight");
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = _root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SeeThrough.ThroughWalls;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _edges = MakeEdges();
        }

        /// <param name="thing">Null hides the box.</param>
        public void Show(Component thing, Color color)
        {
            _root.SetActive(thing != null);
            if (thing == null)
            {
                _thing = null;
                return;
            }

            _root.transform.SetPositionAndRotation(thing.transform.position, thing.transform.rotation);
            if (thing != _thing || color != _color)
            {
                _thing = thing;
                _color = color;
                MakeBox(thing is Character ? s_person : BoundsOf(thing));
            }
        }

        public void Remove()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_root);
        }

        /// <summary>The size of everything that is drawn, seen from the thing itself.</summary>
        private static Bounds BoundsOf(Component thing)
        {
            Matrix4x4 toThing = Matrix4x4.TRS(thing.transform.position, thing.transform.rotation, Vector3.one).inverse;
            Vector3[] corners = thing.GetComponentsInChildren<MeshRenderer>()
                .Where(part => part.enabled)
                .SelectMany(part => CornersOf(part.localBounds).Select(corner => toThing.MultiplyPoint3x4(part.transform.TransformPoint(corner))))
                .ToArray();
            if (corners.Length == 0)
            {
                return new Bounds(Vector3.up * 0.5f, Vector3.one);
            }

            Bounds bounds = new Bounds(corners[0], Vector3.zero);
            corners.ToList().ForEach(corner => bounds.Encapsulate(corner));
            bounds.Expand(Room);
            return bounds;
        }

        private static Vector3[] CornersOf(Bounds bounds)
        {
            return Enumerable.Range(0, 8)
                .Select(i => bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)))
                .ToArray();
        }

        private LineRenderer MakeEdges()
        {
            GameObject part = new GameObject("Edges");
            part.transform.SetParent(_root.transform, false);
            LineRenderer line = part.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = SeeThrough.ThroughWalls;
            line.widthMultiplier = LineWidth;
            return line;
        }

        private void MakeBox(Bounds bounds)
        {
            Vector3[] corners = CornersOf(bounds);
            Color fill = _color;
            fill.a = FillStrength;
            _mesh.Clear();
            _mesh.SetVertices(corners.ToList());
            _mesh.SetColors(Enumerable.Repeat(fill, corners.Length).ToList());
            _mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 }, 0);
            _mesh.RecalculateBounds();
            _edges.startColor = _color;
            _edges.endColor = _color;
            _edges.positionCount = s_edgePath.Length;
            _edges.SetPositions(s_edgePath.Select(i => corners[i]).ToArray());
        }
    }
}
