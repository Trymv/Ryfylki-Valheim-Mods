using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Red, green and blue arrows out of the chosen corner. They are also seen through the ground and walls.</summary>
    internal sealed class CornerAxes : IDisposable
    {
        private const float NormalLength = 0.6f;
        private const float ChosenLength = 1f;
        private const float NormalWidth = 0.06f;
        private const float ChosenWidth = 0.1f;

        // After the green box, which is drawn in the normal see-through queue.
        private const int QueueAfterPreviews = 4000;

        private static readonly Color[] Colors = { new Color(1f, 0.15f, 0.1f), new Color(0.2f, 1f, 0.2f), new Color(0.2f, 0.45f, 1f) };

        private readonly List<Material> _materials = new List<Material>();
        private readonly Transform[] _arrows = new Transform[3];
        private GameObject _axes;
        private Mesh _arrowMesh;

        public static Color ColorOf(int axis) => Colors[axis];

        /// <param name="corner">Which way out is along each axis: -1 or 1.</param>
        /// <param name="chosenSide">The direction of the arrow that is shown larger.</param>
        public void Show(Vector3 position, Quaternion rotation, Vector3Int corner, Vector3Int chosenSide)
        {
            CreateObjectsIfMissing();
            _axes.SetActive(true);
            _axes.transform.SetPositionAndRotation(position, rotation);
            for (int axis = 0; axis < _arrows.Length; axis++)
            {
                Vector3 direction = Vector3.zero;
                direction[axis] = corner[axis];
                bool isChosen = chosenSide[axis] != 0;
                float width = isChosen ? ChosenWidth : NormalWidth;
                _arrows[axis].localRotation = Quaternion.FromToRotation(Vector3.forward, direction);
                _arrows[axis].localScale = new Vector3(width, width, isChosen ? ChosenLength : NormalLength);
            }
        }

        public void Hide()
        {
            if (_axes != null)
            {
                _axes.SetActive(false);
            }
        }

        public void Dispose()
        {
            Object.Destroy(_axes);
            Object.Destroy(_arrowMesh);
            _materials.ForEach(Object.Destroy);
        }

        private void CreateObjectsIfMissing()
        {
            // The objects disappear when the player leaves the world, so they may have to be made again.
            if (_axes != null)
            {
                return;
            }

            if (_arrowMesh == null)
            {
                _arrowMesh = CreateArrowMesh();
                _materials.AddRange(Colors.Select(CreateMaterial));
            }

            _axes = new GameObject("RyfylkiBuildingTools_CornerAxes");
            for (int axis = 0; axis < _arrows.Length; axis++)
            {
                _arrows[axis] = CreateArrow(_materials[axis]);
            }
        }

        private Transform CreateArrow(Material material)
        {
            GameObject arrow = new GameObject("Arrow");
            arrow.transform.SetParent(_axes.transform, false);
            arrow.AddComponent<MeshFilter>().sharedMesh = _arrowMesh;
            MeshRenderer renderer = arrow.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return arrow.transform;
        }

        private static Material CreateMaterial(Color color)
        {
            // Unity's own shader for simple lines, and the only one here that can ignore what is in front.
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            Material material = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { color = color, renderQueue = QueueAfterPreviews };
            material.SetInt("_ZTest", (int)CompareFunction.Always);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Cull", (int)CullMode.Off);
            return material;
        }

        /// <summary>A square rod with a pointed head, 1 long and 1 wide, along the z axis.</summary>
        private static Mesh CreateArrowMesh()
        {
            const float HeadStart = 0.7f;
            const float HeadWidth = 1.5f;
            Vector3[] corners = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            List<Vector3> vertices = corners
                .Concat(corners.Select(corner => corner + (Vector3.forward * HeadStart)))
                .Concat(corners.Select(corner => (corner * (2f * HeadWidth)) + (Vector3.forward * HeadStart)))
                .Append(Vector3.forward)
                .ToList();
            const int Tip = 12;
            List<int> triangles = new List<int> { 0, 1, 2, 0, 2, 3, 8, 9, 10, 8, 10, 11 };
            for (int i = 0; i < corners.Length; i++)
            {
                int next = (i + 1) % corners.Length;
                triangles.AddRange(new[] { i, next, next + 4, i, next + 4, i + 4, i + 8, next + 8, Tip });
            }

            Mesh mesh = new Mesh { name = "RyfylkiBuildingTools_Arrow" };
            mesh.SetVertices(vertices);
            mesh.SetColors(vertices.ConvertAll(_ => Color.white));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
