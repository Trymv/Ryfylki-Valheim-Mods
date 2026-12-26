using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Reads the models of the game's pieces and turns cut models back into Unity meshes.</summary>
    internal static class MeshReader
    {
        private static readonly Dictionary<(Mesh Mesh, Matrix4x4 MeshToPiece), MeshData> MeshDataCache =
            new Dictionary<(Mesh Mesh, Matrix4x4 MeshToPiece), MeshData>();

        public static MeshData Read(Mesh mesh, Matrix4x4 meshToPiece)
        {
            if (!MeshDataCache.TryGetValue((mesh, meshToPiece), out MeshData meshData))
            {
                meshData = CreateMeshData(mesh, meshToPiece);
                MeshDataCache.Add((mesh, meshToPiece), meshData);
            }

            return meshData;
        }

        public static Mesh ToMesh(MeshData meshData, string name)
        {
            Mesh mesh = new Mesh { name = name };
            if (meshData.Vertices.Count > ushort.MaxValue)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }

            mesh.SetVertices(meshData.Vertices.ConvertAll(vertex => vertex.Position));
            mesh.SetNormals(meshData.Vertices.ConvertAll(vertex => vertex.Normal));
            mesh.SetTangents(meshData.Vertices.ConvertAll(vertex => vertex.Tangent));
            mesh.SetUVs(0, meshData.Vertices.ConvertAll(vertex => vertex.Uv));
            mesh.SetUVs(1, meshData.Vertices.ConvertAll(vertex => vertex.SecondUv));
            mesh.SetColors(meshData.Vertices.ConvertAll(vertex => vertex.Color));
            mesh.subMeshCount = meshData.Submeshes.Count;
            for (int submesh = 0; submesh < meshData.Submeshes.Count; submesh++)
            {
                mesh.SetTriangles(meshData.Submeshes[submesh], submesh);
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        private static MeshData CreateMeshData(Mesh mesh, Matrix4x4 meshToPiece)
        {
            Mesh readableMesh = mesh.isReadable ? mesh : CopyFromGraphicsCard(mesh);
            MeshData meshData = new MeshData { PieceToMesh = meshToPiece.inverse };
            Vector3[] positions = readableMesh.vertices;
            Vector3[] normals = readableMesh.normals;
            Vector4[] tangents = readableMesh.tangents;
            Vector2[] uvs = readableMesh.uv;
            Vector2[] secondUvs = readableMesh.uv2;
            Color[] colors = readableMesh.colors;
            for (int i = 0; i < positions.Length; i++)
            {
                meshData.Vertices.Add(new MeshVertex
                {
                    Position = positions[i],
                    PiecePosition = meshToPiece.MultiplyPoint3x4(positions[i]),
                    Normal = ValueOrDefault(normals, i, Vector3.up),
                    Tangent = ValueOrDefault(tangents, i, new Vector4(1f, 0f, 0f, 1f)),
                    Uv = ValueOrDefault(uvs, i, Vector2.zero),
                    SecondUv = ValueOrDefault(secondUvs, i, Vector2.zero),
                    Color = ValueOrDefault(colors, i, Color.white)
                });
            }

            meshData.Submeshes.AddRange(Enumerable.Range(0, readableMesh.subMeshCount)
                .Select(submesh => readableMesh.GetTriangles(submesh).ToList()));
            LogMesh(mesh, meshData);
            if (readableMesh != mesh)
            {
                Object.Destroy(readableMesh);
            }

            return meshData;
        }

        private static T ValueOrDefault<T>(T[] values, int index, T defaultValue)
        {
            return index < values.Length ? values[index] : defaultValue;
        }

        /// <summary>Most game models are not readable by scripts, but the graphics card still has them.</summary>
        private static Mesh CopyFromGraphicsCard(Mesh mesh)
        {
            Mesh copy = new Mesh { indexFormat = mesh.indexFormat };
            copy.SetVertexBufferParams(mesh.vertexCount, mesh.GetVertexAttributes());
            for (int stream = 0; stream < mesh.vertexBufferCount; stream++)
            {
                using (GraphicsBuffer vertexBuffer = mesh.GetVertexBuffer(stream))
                {
                    byte[] vertexBytes = ReadBytes(vertexBuffer);
                    copy.SetVertexBufferData(vertexBytes, 0, 0, vertexBytes.Length, stream);
                }
            }

            using (GraphicsBuffer indexBuffer = mesh.GetIndexBuffer())
            {
                byte[] indexBytes = ReadBytes(indexBuffer);
                copy.SetIndexBufferParams(indexBuffer.count, mesh.indexFormat);
                copy.SetIndexBufferData(indexBytes, 0, 0, indexBytes.Length);
            }

            copy.subMeshCount = mesh.subMeshCount;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                copy.SetSubMesh(submesh, mesh.GetSubMesh(submesh));
            }

            return copy;
        }

        private static byte[] ReadBytes(GraphicsBuffer buffer)
        {
            byte[] bytes = new byte[buffer.count * buffer.stride];
            buffer.GetData(bytes);
            return bytes;
        }

        private static void LogMesh(Mesh mesh, MeshData meshData)
        {
            if (BuildingToolsPlugin.Instance.IsLoggingDetails.Value)
            {
                int triangleCount = meshData.Submeshes.Sum(submesh => submesh.Count) / 3;
                BuildingToolsPlugin.Log.LogInfo(
                    $"Read model {mesh.name}: {meshData.Vertices.Count} vertices, {triangleCount} triangles, readable: {mesh.isReadable}, "
                    + $"parts {meshData.Submeshes.Count}, new sides: {string.Join(", ", new[] { Vector3.right, Vector3.forward }.Select(side => CapTexture.Find(meshData, meshData.Vertices, side) == null ? "own texture" : "copied"))}");
            }
        }
    }
}
