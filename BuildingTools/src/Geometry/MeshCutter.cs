using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    public struct MeshVertex
    {
        /// <summary>Position in the coordinates of the mesh itself.</summary>
        public Vector3 Position;

        /// <summary>Position relative to the floor piece, which is what the cutting lines refer to.</summary>
        public Vector3 PiecePosition;

        public Vector3 Normal;
        public Vector4 Tangent;
        public Vector2 Uv;
        public Vector2 SecondUv;
        public Color Color;

        public static MeshVertex Lerp(MeshVertex from, MeshVertex to, float share)
        {
            return new MeshVertex
            {
                Position = Vector3.LerpUnclamped(from.Position, to.Position, share),
                PiecePosition = Vector3.LerpUnclamped(from.PiecePosition, to.PiecePosition, share),
                Normal = Vector3.LerpUnclamped(from.Normal, to.Normal, share).normalized,
                Tangent = Vector4.LerpUnclamped(from.Tangent, to.Tangent, share),
                Uv = Vector2.LerpUnclamped(from.Uv, to.Uv, share),
                SecondUv = Vector2.LerpUnclamped(from.SecondUv, to.SecondUv, share),
                Color = Color.LerpUnclamped(from.Color, to.Color, share)
            };
        }
    }

    public sealed class MeshData
    {
        public List<MeshVertex> Vertices { get; } = new List<MeshVertex>();

        public List<List<int>> Submeshes { get; } = new List<List<int>>();

        /// <summary>Turns a direction relative to the piece into the coordinates of the mesh.</summary>
        public Matrix4x4 PieceToMesh { get; set; } = Matrix4x4.identity;
    }

    /// <summary>Cuts a tile's own model to the shape of its parts, so planks, texture and bevels stay as they are.</summary>
    public static class MeshCutter
    {
        private const float CapTextureScale = 0.5f;
        private const float CutTolerance = 5e-4f;

        public static MeshData Cut(MeshData source, IEnumerable<TilePart> parts)
        {
            MeshData result = new MeshData { PieceToMesh = source.PieceToMesh };
            result.Submeshes.AddRange(source.Submeshes.Select(_ => new List<int>()));
            if (source.Vertices.Count == 0)
            {
                return result;
            }

            foreach (TilePart part in parts)
            {
                List<MeshVertex> movedVertices = MoveModel(source, part);
                int firstVertexOfPart = result.Vertices.Count;
                AddCutTriangles(source, movedVertices, part.Polygon, result);
                AddCaps(source, movedVertices, firstVertexOfPart, part.Polygon, result);
            }

            return result;
        }

        private static List<MeshVertex> MoveModel(MeshData source, TilePart part)
        {
            Vector3 pieceOffset = new Vector3(part.ModelOffset.x, part.ModelHeight, part.ModelOffset.y);
            Vector3 meshOffset = source.PieceToMesh.MultiplyVector(pieceOffset);
            return source.Vertices.ConvertAll(vertex =>
            {
                vertex.Position += meshOffset;
                vertex.PiecePosition += pieceOffset;
                return vertex;
            });
        }

        private static void AddCutTriangles(
            MeshData source,
            List<MeshVertex> vertices,
            ConvexPolygon polygon,
            MeshData result)
        {
            Dictionary<int, int> newIndexes = new Dictionary<int, int>();
            for (int submesh = 0; submesh < source.Submeshes.Count; submesh++)
            {
                List<int> indexes = source.Submeshes[submesh];
                for (int i = 0; i + 2 < indexes.Count; i += 3)
                {
                    int[] corners = new[] { indexes[i], indexes[i + 1], indexes[i + 2] };
                    AddCutTriangle(corners, vertices, polygon, newIndexes, result, result.Submeshes[submesh]);
                }
            }
        }

        private static void AddCutTriangle(
            int[] corners,
            List<MeshVertex> vertices,
            ConvexPolygon polygon,
            Dictionary<int, int> newIndexes,
            MeshData result,
            List<int> resultIndexes)
        {
            List<MeshVertex> outline = corners.Select(corner => vertices[corner]).ToList();
            bool isUncut = true;
            for (int edge = 0; edge < polygon.Points.Count && outline.Count > 0; edge++)
            {
                // The model may stick out a little past its own grid square. Leave that as the game has it.
                if (polygon.EdgeKinds[edge] != EdgeKind.TileBorder)
                {
                    outline = ClipToEdge(outline, polygon.Points[edge], polygon.PointAfter(edge), ref isUncut);
                }
            }

            if (isUncut)
            {
                resultIndexes.AddRange(corners.Select(corner => ReuseVertex(corner, vertices, newIndexes, result)));
            }
            else
            {
                AddFan(outline, result, resultIndexes);
            }
        }

        private static List<MeshVertex> ClipToEdge(
            List<MeshVertex> outline,
            Vector2 edgeStart,
            Vector2 edgeEnd,
            ref bool isUncut)
        {
            Vector2 direction = (edgeEnd - edgeStart).normalized;
            float[] distances = outline
                .Select(vertex => PolygonMath.Cross(direction, SeenFromAbove(vertex) - edgeStart))
                .ToArray();
            if (distances.All(distance => distance >= 0f))
            {
                return outline;
            }

            isUncut = false;
            List<MeshVertex> clipped = new List<MeshVertex>(outline.Count + 1);
            for (int i = 0; i < outline.Count; i++)
            {
                int next = (i + 1) % outline.Count;
                bool isInside = distances[i] >= 0f;
                if (isInside)
                {
                    clipped.Add(outline[i]);
                }

                if (isInside != distances[next] >= 0f)
                {
                    float share = distances[i] / (distances[i] - distances[next]);
                    clipped.Add(MeshVertex.Lerp(outline[i], outline[next], share));
                }
            }

            return clipped;
        }

        private static Vector2 SeenFromAbove(MeshVertex vertex)
        {
            return new Vector2(vertex.PiecePosition.x, vertex.PiecePosition.z);
        }

        private static int ReuseVertex(
            int corner,
            List<MeshVertex> vertices,
            Dictionary<int, int> newIndexes,
            MeshData result)
        {
            if (!newIndexes.TryGetValue(corner, out int newIndex))
            {
                newIndex = result.Vertices.Count;
                result.Vertices.Add(vertices[corner]);
                newIndexes.Add(corner, newIndex);
            }

            return newIndex;
        }

        private static void AddFan(List<MeshVertex> outline, MeshData result, List<int> resultIndexes)
        {
            if (outline.Count < 3)
            {
                return;
            }

            int firstIndex = result.Vertices.Count;
            result.Vertices.AddRange(outline);
            for (int i = 1; i < outline.Count - 1; i++)
            {
                resultIndexes.Add(firstIndex);
                resultIndexes.Add(firstIndex + i);
                resultIndexes.Add(firstIndex + i + 1);
            }
        }

        private static void AddCaps(MeshData source, List<MeshVertex> model, int firstVertexOfPart, ConvexPolygon polygon, MeshData result)
        {
            List<MeshVertex> vertices = result.Vertices.Skip(firstVertexOfPart).ToList();
            for (int edge = 0; edge < polygon.Points.Count; edge++)
            {
                if (polygon.EdgeKinds[edge] == EdgeKind.RoomBoundary)
                {
                    AddCap(source, model, vertices, polygon.Points[edge], polygon.PointAfter(edge), result);
                }
            }
        }

        /// <summary>Closes the hole of a cut with the outline of the model at the cutting line.</summary>
        private static void AddCap(MeshData source, List<MeshVertex> model, List<MeshVertex> vertices, Vector2 start, Vector2 end, MeshData result)
        {
            Vector2 direction = (end - start).normalized;
            List<MeshVertex> verticesOnCut = vertices
                .Where(vertex => Mathf.Abs(PolygonMath.Cross(direction, SeenFromAbove(vertex) - start)) < CutTolerance)
                .ToList();
            if (verticesOnCut.Count < 3)
            {
                return;
            }

            List<Vector2> outline = PolygonMath.ConvexHull(verticesOnCut
                .Select(vertex => new Vector2(Vector2.Dot(SeenFromAbove(vertex) - start, direction), vertex.PiecePosition.y)));
            MeshVertex reference = verticesOnCut[0];
            Vector3 along = new Vector3(direction.x, 0f, direction.y);
            Vector3 outward = new Vector3(direction.y, 0f, -direction.x);
            Vector4 tangent = result.PieceToMesh.MultiplyVector(along).normalized;
            tangent.w = -1f;

            // Unity shows the side of a triangle from which its corners run clockwise.
            outline.Reverse();
            List<MeshVertex> cap = outline.ConvertAll(point =>
            {
                MeshVertex corner = reference;
                corner.PiecePosition = new Vector3(start.x, point.y, start.y) + (along * point.x);
                corner.Position = reference.Position
                    + result.PieceToMesh.MultiplyVector(corner.PiecePosition - reference.PiecePosition);
                corner.Normal = result.PieceToMesh.MultiplyVector(outward).normalized;
                corner.Tangent = tangent;
                corner.Uv = reference.Uv + ((point - outline[0]) * CapTextureScale);
                return corner;
            });
            CapTexture texture = CapTexture.Find(source, model, outward);
            if (texture != null)
            {
                List<Vector2> uvs = texture.UvsAt(cap.ConvertAll(corner => corner.PiecePosition), outward);
                cap = cap.Select((corner, i) =>
                {
                    corner.Uv = uvs[i];
                    return corner;
                }).ToList();
            }

            AddFan(cap, result, result.Submeshes[texture?.Submesh ?? 0]);
        }
    }
}
