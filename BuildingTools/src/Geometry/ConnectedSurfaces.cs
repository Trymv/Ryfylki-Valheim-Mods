using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>One side of a floor or roof piece in the world.</summary>
    public readonly struct SurfaceEdge
    {
        public SurfaceEdge(Vector3 start, Vector3 end)
        {
            Start = start;
            End = end;
        }

        public Vector3 Start { get; }

        public Vector3 End { get; }
    }

    /// <summary>Finds the pieces that lie side by side with a first piece, and with each other.</summary>
    public static class ConnectedSurfaces
    {
        private const float LargestGap = 0.06f;
        private const float ShortestSharedSide = 0.15f;

        /// <param name="edgesOfPieces">The sides of every piece.</param>
        /// <param name="first">Index of the piece to start with.</param>
        /// <param name="isBlocked">Tells whether a wall stands on the middle of a shared side.</param>
        public static List<int> Find(
            IReadOnlyList<IReadOnlyList<SurfaceEdge>> edgesOfPieces, int first, Func<Vector3, bool> isBlocked)
        {
            List<Bounds> bounds = edgesOfPieces.Select(BoundsOf).ToList();
            List<int> found = new List<int> { first };
            HashSet<int> remaining = new HashSet<int>(Enumerable.Range(0, edgesOfPieces.Count));
            remaining.Remove(first);
            for (int i = 0; i < found.Count; i++)
            {
                int current = found[i];
                List<int> neighbours = remaining
                    .Where(other => bounds[current].Intersects(bounds[other]))
                    .Where(other => AreConnected(edgesOfPieces[current], edgesOfPieces[other], isBlocked))
                    .ToList();
                found.AddRange(neighbours);
                remaining.ExceptWith(neighbours);
            }

            return found;
        }

        private static Bounds BoundsOf(IReadOnlyList<SurfaceEdge> edges)
        {
            Bounds bounds = new Bounds(edges[0].Start, Vector3.zero);
            foreach (SurfaceEdge edge in edges)
            {
                bounds.Encapsulate(edge.Start);
                bounds.Encapsulate(edge.End);
            }

            bounds.Expand(LargestGap);
            return bounds;
        }

        private static bool AreConnected(
            IReadOnlyList<SurfaceEdge> first, IReadOnlyList<SurfaceEdge> second, Func<Vector3, bool> isBlocked)
        {
            return first.Any(edge => second.Any(other =>
            {
                Vector3? middle = MiddleOfSharedSide(edge, other);
                return middle.HasValue && !isBlocked(middle.Value);
            }));
        }

        private static Vector3? MiddleOfSharedSide(SurfaceEdge edge, SurfaceEdge other)
        {
            Vector3 direction = (edge.End - edge.Start).normalized;
            float otherStart = Vector3.Dot(other.Start - edge.Start, direction);
            float otherEnd = Vector3.Dot(other.End - edge.Start, direction);
            bool isOnSameLine = Vector3.Distance(edge.Start + (direction * otherStart), other.Start) < LargestGap
                && Vector3.Distance(edge.Start + (direction * otherEnd), other.End) < LargestGap;
            float from = Mathf.Max(0f, Mathf.Min(otherStart, otherEnd));
            float to = Mathf.Min(Vector3.Distance(edge.Start, edge.End), Mathf.Max(otherStart, otherEnd));
            return isOnSameLine && to - from > ShortestSharedSide
                ? edge.Start + (direction * ((from + to) * 0.5f))
                : (Vector3?)null;
        }
    }
}
