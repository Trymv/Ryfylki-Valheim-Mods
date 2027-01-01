using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildables.Geometry;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>Gives a clone of a stone block of the game a new shape: its looks, collider, snap points and snow.</summary>
    internal static class StoneBlockModel
    {
        private const string SnowPart = "floor_1x1_snow";
        private const string FarAwayPart = "stone_low";

        /// <summary>The blocks are 1 m high and thick, with their middle at zero.</summary>
        private const float Half = 0.5f;

        /// <summary>The three looks of a block share their models, so each model is changed only once.</summary>
        private static readonly Dictionary<(Mesh, StoneShape), Mesh> s_shaped = new Dictionary<(Mesh, StoneShape), Mesh>();

        public static void Shape(GameObject prefab, StoneShape shape)
        {
            Transform piece = prefab.transform;
            BoxCollider box = prefab.GetComponent<BoxCollider>();
            float halfLength = box.size.x * 0.5f;
            Transform snow = piece.Find(SnowPart) ?? throw new MissingReferenceException($"{prefab.name} has no part {SnowPart}");
            foreach (MeshFilter look in prefab.GetComponentsInChildren<MeshFilter>(true).Where(part => !part.transform.IsChildOf(snow)))
            {
                look.sharedMesh = FindShaped(look.sharedMesh, shape, halfLength);
            }

            if (shape == StoneShape.Thin)
            {
                MakeThin(piece, box, snow);
            }
            else
            {
                MakeStep(piece, box, snow, halfLength);
            }
        }

        /// <summary>Only the look, for the picture in the menu.</summary>
        public static GameObject CreateExample(GameObject prefab)
        {
            GameObject example = new GameObject(prefab.name);
            Transform look = Object.Instantiate(prefab.GetComponent<WearNTear>().m_new, example.transform, false).transform;

            // The picture would otherwise show both models at the same time.
            look.Find(FarAwayPart).gameObject.SetActive(false);
            return example;
        }

        private static void MakeThin(Transform piece, BoxCollider box, Transform snow)
        {
            box.size = new Vector3(box.size.x, box.size.y, Half);
            snow.localPosition = new Vector3(snow.localPosition.x, snow.localPosition.y, 0f);
            snow.localScale = Vector3.Scale(snow.localScale, new Vector3(1f, 1f, Half));
            foreach (Transform point in SnapPoints(piece))
            {
                point.localPosition = Vector3.Scale(point.localPosition, new Vector3(1f, 1f, Half));
            }
        }

        /// <summary>The colliders follow the look: low steps to walk on, and a wall that is too high for it.</summary>
        private static void MakeStep(Transform piece, BoxCollider box, Transform snow, float halfLength)
        {
            const float LowStep = StepProfile.LowStep;
            box.size = new Vector3(box.size.x, box.size.y, Half);
            box.center = new Vector3(0f, 0f, -Half * 0.5f);
            AddStep(piece, box, 0f, LowStep * 0.5f);
            AddStep(piece, box, StepProfile.Bottom, LowStep * 1.5f);

            snow.localPosition = new Vector3(snow.localPosition.x, snow.localPosition.y, -Half * 0.5f);
            snow.localScale = Vector3.Scale(snow.localScale, new Vector3(1f, 1f, Half));
            Transform snowOnUpperStep = CopySnow(piece, snow, new Vector3(0f, -Half, (Half + LowStep) * 0.5f));
            Transform snowOnLowerStep = CopySnow(piece, snow, new Vector3(0f, StepProfile.Bottom - Half, Half + (LowStep * 0.5f)));
            snowOnUpperStep.SetParent(snow, true);
            snowOnLowerStep.SetParent(snow, true);

            foreach (Transform point in SnapPoints(piece).Where(point => point.localPosition.y > 0f && point.localPosition.z > 0f))
            {
                point.localPosition = new Vector3(point.localPosition.x, Half, 0f);
            }

            int number = 1;
            foreach (float end in new[] { halfLength, -halfLength })
            {
                PieceParts.AddSnapPoint(piece, $"Inner corner {number}", new Vector3(end, 0f, 0f));
                PieceParts.AddSnapPoint(piece, $"Lower step {number}", new Vector3(end, StepProfile.Bottom, Half));
                number++;
            }
        }

        private static void AddStep(Transform piece, BoxCollider block, float top, float depth)
        {
            BoxCollider step = piece.gameObject.AddComponent<BoxCollider>();
            step.sharedMaterial = block.sharedMaterial;
            step.size = new Vector3(block.size.x, top + Half, StepProfile.LowStep);
            step.center = new Vector3(0f, (top - Half) * 0.5f, depth);
        }

        /// <param name="move">From the snow on the top, which is half a metre deep. The steps are half of that.</param>
        private static Transform CopySnow(Transform piece, Transform snow, Vector3 move)
        {
            Transform copy = Object.Instantiate(snow.gameObject, piece, false).transform;
            copy.name = "snow";
            copy.gameObject.SetActive(true);
            copy.localPosition = snow.localPosition + move;
            copy.localScale = Vector3.Scale(snow.localScale, new Vector3(1f, 1f, StepProfile.LowStep / Half));
            return copy;
        }

        private static List<Transform> SnapPoints(Transform piece) => piece.Cast<Transform>().Where(child => child.CompareTag(PieceParts.SnapTag)).ToList();

        private static Mesh FindShaped(Mesh mesh, StoneShape shape, float halfLength)
        {
            if (!s_shaped.TryGetValue((mesh, shape), out Mesh shaped))
            {
                SolidMesh block = Read(mesh);
                shaped = Write(shape == StoneShape.Thin ? ThinBlock.From(block) : StepBlock.From(block, halfLength), $"{mesh.name}_{shape}");
                s_shaped.Add((mesh, shape), shaped);
            }

            return shaped;
        }

        private static SolidMesh Read(Mesh mesh)
        {
            if (!mesh.isReadable)
            {
                throw new MissingReferenceException($"The model {mesh.name} cannot be read");
            }

            Vector3[] positions = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Vector2[] uvs = mesh.uv;
            SolidMesh block = new SolidMesh();
            for (int i = 0; i < positions.Length; i++)
            {
                block.Add(new SolidVertex { Position = positions[i], Normal = normals[i], Tangent = tangents[i], Uv = uvs[i] });
            }

            block.Triangles.AddRange(mesh.triangles);
            return block;
        }

        private static Mesh Write(SolidMesh block, string name)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(block.Vertices.ConvertAll(vertex => vertex.Position));
            mesh.SetNormals(block.Vertices.ConvertAll(vertex => vertex.Normal));
            mesh.SetTangents(block.Vertices.ConvertAll(vertex => vertex.Tangent));
            mesh.SetUVs(0, block.Vertices.ConvertAll(vertex => vertex.Uv));
            mesh.SetTriangles(block.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
