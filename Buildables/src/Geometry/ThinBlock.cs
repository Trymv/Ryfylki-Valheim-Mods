using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>
    /// Makes a block of 1 m half as thick, by taking out the middle. The front and the back keep their uneven surface, and the
    /// stones on the other sides keep their size.
    /// </summary>
    internal static class ThinBlock
    {
        public const float Removed = 0.5f;

        /// <summary>Farther out than this the surface is moved as it is, and closer to the middle it is pressed together.</summary>
        private const float KeptFrom = 0.4f;

        public static SolidMesh From(SolidMesh block)
        {
            block.Split(Vector3.forward, 0f);
            Vector2[] slides = TextureSlide.Along(block, 2);
            SolidMesh thin = new SolidMesh();
            Dictionary<(int, bool), int> moved = new Dictionary<(int, bool), int>();
            for (int i = 0; i < block.Triangles.Count; i++)
            {
                bool isFront = block.CenterOf(i - (i % 3)).z > 0f;
                int vertex = block.Triangles[i];
                if (!moved.TryGetValue((vertex, isFront), out int newVertex))
                {
                    newVertex = thin.Add(Move(block.Vertices[vertex], slides[vertex], isFront ? 1f : -1f));
                    moved.Add((vertex, isFront), newVertex);
                }

                thin.Triangles.Add(newVertex);
            }

            return thin;
        }

        private static SolidVertex Move(SolidVertex vertex, Vector2 slide, float side)
        {
            const float RemovedOnSide = Removed * 0.5f;
            float depth = vertex.Position.z * side;
            float newDepth = depth > KeptFrom ? depth - RemovedOnSide : depth * (KeptFrom - RemovedOnSide) / KeptFrom;

            // The texture comes from the place that would be here if the middle had been cut out.
            float textureDepth = newDepth + RemovedOnSide;
            vertex.Position.z = newDepth * side;
            vertex.Uv += slide * ((textureDepth - depth) * side);
            return vertex;
        }
    }
}
