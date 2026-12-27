using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>A flat net of points that are evenly spread as seen from an eye one metre below its middle.</summary>
    internal sealed class SurfaceNet
    {
        /// <summary>How far out the last ring is. It only fills the part that is too far away to be seen.</summary>
        public const float OuterEdge = 2000f;

        private const int Rings = 44;
        private const int Directions = 72;
        private const float LastAngle = 1.5533f;

        public SurfaceNet()
        {
            for (int i = 0; i < Looks.Length; i++)
            {
                bool isOuter = i >= Rings * Directions;
                float angle = isOuter ? Mathf.Atan(OuterEdge) : LastAngle * (i / Directions) / (Rings - 1);
                float direction = 2f * Mathf.PI * (i % Directions) / Directions;
                Looks[i] = new Vector3(Mathf.Sin(angle) * Mathf.Cos(direction), Mathf.Cos(angle), Mathf.Sin(angle) * Mathf.Sin(direction));
                Places[i] = new Vector3(Looks[i].x / Looks[i].y, 0f, Looks[i].z / Looks[i].y);
            }

            for (int i = 0; i < Rings * Directions; i++)
            {
                int next = ((i / Directions) * Directions) + ((i + 1) % Directions);
                int[] corners = { i, i + Directions, next, next, i + Directions, next + Directions };
                corners.CopyTo(Triangles, i * corners.Length);
            }
        }

        /// <summary>The directions from the eye, with length 1.</summary>
        public Vector3[] Looks { get; } = new Vector3[(Rings + 1) * Directions];

        public Vector3[] Places { get; } = new Vector3[(Rings + 1) * Directions];

        public int[] Triangles { get; } = new int[Rings * Directions * 6];
    }
}
