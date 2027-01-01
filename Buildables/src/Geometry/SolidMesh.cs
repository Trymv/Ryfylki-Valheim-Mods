using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildables.Geometry
{
    /// <summary>One corner of a model, with everything the game needs to draw it.</summary>
    internal struct SolidVertex
    {
        public Vector3 Position;
        public Vector3 Normal;
        public Vector4 Tangent;
        public Vector2 Uv;

        public static SolidVertex Between(SolidVertex from, SolidVertex to, float share) => new SolidVertex
        {
            Position = Vector3.LerpUnclamped(from.Position, to.Position, share),
            Normal = Vector3.LerpUnclamped(from.Normal, to.Normal, share).normalized,
            Tangent = Vector4.LerpUnclamped(from.Tangent, to.Tangent, share),
            Uv = Vector2.LerpUnclamped(from.Uv, to.Uv, share)
        };
    }

    /// <summary>A closed model that can be cut along planes. It has no code of the game, so it can be tested outside it.</summary>
    internal sealed class SolidMesh
    {
        private const float OnPlane = 0.00001f;

        public List<SolidVertex> Vertices { get; } = new List<SolidVertex>();

        /// <summary>Three numbers for each triangle.</summary>
        public List<int> Triangles { get; } = new List<int>();

        public int Add(SolidVertex vertex)
        {
            Vertices.Add(vertex);
            return Vertices.Count - 1;
        }

        public Vector3 CenterOf(int firstCorner) => (PositionAt(firstCorner) + PositionAt(firstCorner + 1) + PositionAt(firstCorner + 2)) / 3f;

        public Vector3 PositionAt(int corner) => Vertices[Triangles[corner]].Position;

        /// <summary>Adds edges where the plane goes through the model. Nothing is removed.</summary>
        /// <param name="isSplit">Asked with the first corner of each triangle. All triangles are split without it.</param>
        public void Split(Vector3 normal, float distance, Predicate<int> isSplit = null)
        {
            List<bool> chosen = Enumerable.Range(0, Triangles.Count / 3).Select(triangle => isSplit == null || isSplit(triangle * 3)).ToList();
            List<int> old = new List<int>(Triangles);
            Dictionary<(int, int), int> cuts = new Dictionary<(int, int), int>();
            Triangles.Clear();
            for (int i = 0; i < old.Count; i += 3)
            {
                if (chosen[i / 3])
                {
                    SplitTriangle(old.GetRange(i, 3), new Plane(normal, -distance), cuts);
                }
                else
                {
                    Triangles.AddRange(old.GetRange(i, 3));
                }
            }
        }

        private void SplitTriangle(List<int> corners, Plane plane, Dictionary<(int, int), int> cuts)
        {
            List<int> front = new List<int>();
            List<int> back = new List<int>();
            for (int corner = 0; corner < 3; corner++)
            {
                AddToSides(corners[corner], corners[(corner + 1) % 3], plane, cuts, front, back);
            }

            AddFan(front);
            AddFan(back);
        }

        private void AddToSides(int from, int to, Plane plane, Dictionary<(int, int), int> cuts, List<int> front, List<int> back)
        {
            float fromSide = SideOf(plane, from);
            float toSide = SideOf(plane, to);
            if (fromSide >= 0f)
            {
                front.Add(from);
            }

            if (fromSide <= 0f)
            {
                back.Add(from);
            }

            if (fromSide * toSide < 0f)
            {
                int cut = FindCut(from, to, plane, cuts);
                front.Add(cut);
                back.Add(cut);
            }
        }

        private float SideOf(Plane plane, int vertex)
        {
            float side = plane.GetDistanceToPoint(Vertices[vertex].Position);
            return Mathf.Abs(side) < OnPlane ? 0f : side;
        }

        /// <summary>Always calculated from the same end, so that both triangles beside an edge get exactly the same point.</summary>
        private int FindCut(int from, int to, Plane plane, Dictionary<(int, int), int> cuts)
        {
            bool isInOrder = IsBefore(Vertices[from].Position, Vertices[to].Position);
            (int, int) edge = isInOrder ? (from, to) : (to, from);
            if (!cuts.TryGetValue(edge, out int cut))
            {
                float first = SideOf(plane, edge.Item1);
                float second = SideOf(plane, edge.Item2);
                cut = Add(SolidVertex.Between(Vertices[edge.Item1], Vertices[edge.Item2], first / (first - second)));
                cuts.Add(edge, cut);
            }

            return cut;
        }

        private static bool IsBefore(Vector3 one, Vector3 other)
        {
            int order = one.x.CompareTo(other.x);
            order = order != 0 ? order : one.y.CompareTo(other.y);
            return (order != 0 ? order : one.z.CompareTo(other.z)) < 0;
        }

        private void AddFan(List<int> corners)
        {
            for (int i = 2; i < corners.Count; i++)
            {
                Triangles.AddRange(new[] { corners[0], corners[i - 1], corners[i] });
            }
        }
    }
}
