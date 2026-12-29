using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>A flat surface of the preview, with a line along its edges.</summary>
    public sealed class PreviewFace
    {
        public PreviewFace(IReadOnlyList<Vector3> corners, IReadOnlyList<float> lineWidths, PreviewSolid solid = null)
        {
            Corners = corners;
            LineWidths = lineWidths;
            Solid = solid;
        }

        public IReadOnlyList<Vector3> Corners { get; }

        /// <summary>Width of the line from each corner to the next. Zero for no line.</summary>
        public IReadOnlyList<float> LineWidths { get; }

        /// <summary>The block that this is a side of, or null for a loose surface.</summary>
        public PreviewSolid Solid { get; }

        /// <summary>Works also when some corners are on one line.</summary>
        public Vector3 Normal => PreviewSolid.NormalOf(Corners);
    }

    /// <summary>A block with straight sides, made by moving a flat convex shape along a line.</summary>
    public sealed class PreviewSolid
    {
        private const float ThinnestBlock = 0.001f;

        private readonly IReadOnlyList<Vector3> _near;
        private readonly IReadOnlyList<Vector3> _far;

        private PreviewSolid(IReadOnlyList<Vector3> near, IReadOnlyList<Vector3> far)
        {
            _near = near;
            _far = far;
            Smallest = near[0];
            Largest = near[0];
            Vector3 middle = Vector3.zero;
            for (int i = 0; i < near.Count; i++)
            {
                Smallest = Vector3.Min(Smallest, Vector3.Min(near[i], far[i]));
                Largest = Vector3.Max(Largest, Vector3.Max(near[i], far[i]));
                middle += (near[i] - near[0]) + (far[i] - near[0]);
            }

            middle = near[0] + (middle / (near.Count * 2));
            Planes = new SidePlane[near.Count + 2];
            Planes[near.Count] = new SidePlane(near[0], OutwardNormal(near, middle));
            Planes[near.Count + 1] = new SidePlane(far[0], OutwardNormal(far, middle));
            for (int i = 0; i < near.Count; i++)
            {
                IReadOnlyList<Vector3> side = SideAt(i);
                Planes[i] = new SidePlane(side[0], OutwardNormal(side, middle));
            }
        }

        public Vector3 Smallest { get; }

        public Vector3 Largest { get; }

        public SidePlane[] Planes { get; }

        /// <summary>Returns null for something without any thickness.</summary>
        public static PreviewSolid Create(IReadOnlyList<Vector3> shape, Vector3 path)
        {
            return Mathf.Abs(Vector3.Dot(NormalOf(shape), path)) < ThinnestBlock
                ? null
                : new PreviewSolid(shape, shape.Select(corner => corner + path).ToList());
        }

        public static Vector3 NormalOf(IReadOnlyList<Vector3> corners)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 1; i < corners.Count - 1; i++)
            {
                sum += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
            }

            return sum.normalized;
        }

        public PreviewSolid Moved(System.Func<Vector3, Vector3> move) => new PreviewSolid(_near.Select(move).ToList(), _far.Select(move).ToList());

        /// <summary>The sides around the shape, and the shape itself at the end or at the start.</summary>
        public IEnumerable<PreviewFace> Faces(float lineWidth, bool isEndShown)
        {
            return new[] { isEndShown ? _far : _near }
                .Concat(Enumerable.Range(0, _near.Count).Select(SideAt))
                .Select(side => new PreviewFace(side, side.Select(_ => lineWidth).ToList(), this));
        }

        public bool IsCloseTo(PreviewSolid other, float distance)
        {
            return Smallest.x <= other.Largest.x + distance && other.Smallest.x <= Largest.x + distance
                && Smallest.y <= other.Largest.y + distance && other.Smallest.y <= Largest.y + distance
                && Smallest.z <= other.Largest.z + distance && other.Smallest.z <= Largest.z + distance;
        }

        private IReadOnlyList<Vector3> SideAt(int index)
        {
            int next = (index + 1) % _near.Count;
            return new[] { _near[index], _near[next], _far[next], _far[index] };
        }

        private static Vector3 OutwardNormal(IReadOnlyList<Vector3> side, Vector3 middle)
        {
            Vector3 normal = NormalOf(side);
            return Vector3.Dot(normal, side[0] - middle) < 0f ? -normal : normal;
        }
    }

    public readonly struct SidePlane
    {
        public SidePlane(Vector3 point, Vector3 normal)
        {
            Point = point;
            Normal = normal;
        }

        public Vector3 Point { get; }

        /// <summary>Points out of the block.</summary>
        public Vector3 Normal { get; }

        public float DistanceTo(Vector3 position) => Vector3.Dot(position - Point, Normal);
    }
}
