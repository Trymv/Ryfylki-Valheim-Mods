using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>
    /// How far the texture moves for each metre in one direction, for every vertex of a model. Each side of a stone block has its own part of
    /// the texture, and all of that part is moved alike, so that uneven stones do not bend the texture.
    /// </summary>
    internal static class TextureSlide
    {
        /// <summary>The numbers of X, Y and Z together.</summary>
        private const int AllAxes = 3;

        /// <param name="axis">0 for X, 1 for Y and 2 for Z.</param>
        public static Vector2[] Along(SolidMesh mesh, int axis)
        {
            int[] groups = FindSides(mesh);
            Vector2[] slides = new Vector2[mesh.Vertices.Count];
            foreach (IGrouping<int, int> side in Enumerable.Range(0, groups.Length).GroupBy(vertex => groups[vertex]))
            {
                Vector2 slide = SlideOf(side.Select(vertex => mesh.Vertices[vertex]).ToList(), axis);
                foreach (int vertex in side)
                {
                    slides[vertex] = slide;
                }
            }

            return slides;
        }

        /// <summary>Vertices that are joined by triangles get the same number.</summary>
        private static int[] FindSides(SolidMesh mesh)
        {
            int[] parents = Enumerable.Range(0, mesh.Vertices.Count).ToArray();
            for (int i = 0; i < mesh.Triangles.Count; i += 3)
            {
                int first = FindRoot(parents, mesh.Triangles[i]);
                parents[FindRoot(parents, mesh.Triangles[i + 1])] = first;
                parents[FindRoot(parents, mesh.Triangles[i + 2])] = first;
            }

            return parents.Select((_, vertex) => FindRoot(parents, vertex)).ToArray();
        }

        private static int FindRoot(int[] parents, int vertex)
        {
            while (parents[vertex] != vertex)
            {
                vertex = parents[vertex];
            }

            return vertex;
        }

        /// <summary>The slope of the plane that fits the texture best, as the method of least squares gives it.</summary>
        private static Vector2 SlideOf(List<SolidVertex> side, int axis)
        {
            Vector3 normal = side.Aggregate(Vector3.zero, (sum, vertex) => sum + vertex.Normal);
            int facing = Enumerable.Range(0, 3).OrderByDescending(direction => Mathf.Abs(normal[direction])).First();
            if (facing == axis)
            {
                return Vector2.zero;
            }

            int across = AllAxes - facing - axis;
            Vector3 center = side.Aggregate(Vector3.zero, (sum, vertex) => sum + vertex.Position) / side.Count;
            float acrossAcross = 0f;
            float acrossAlong = 0f;
            float alongAlong = 0f;
            Vector2 acrossUv = Vector2.zero;
            Vector2 alongUv = Vector2.zero;
            foreach (SolidVertex vertex in side)
            {
                Vector3 offset = vertex.Position - center;
                acrossAcross += offset[across] * offset[across];
                acrossAlong += offset[across] * offset[axis];
                alongAlong += offset[axis] * offset[axis];
                acrossUv += vertex.Uv * offset[across];
                alongUv += vertex.Uv * offset[axis];
            }

            float determinant = (acrossAcross * alongAlong) - (acrossAlong * acrossAlong);
            return Mathf.Abs(determinant) < 0.0001f ? Vector2.zero : ((alongUv * acrossAcross) - (acrossUv * acrossAlong)) / determinant;
        }
    }
}
