using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Finds the part of the texture for a new side where a model is cut. It copies a flat side that the model has
    /// already, because the rest of the texture can be empty or belong to something else.
    /// </summary>
    public sealed class CapTexture
    {
        private const float SmallestAlignment = 0.7f;
        private const float LargestError = 0.1f;

        private readonly Side _side;
        private readonly bool _isSameDirection;

        private CapTexture(Side side, bool isSameDirection)
        {
            _side = side;
            _isSameDirection = isSameDirection;
        }

        public int Submesh => _side.Submesh;

        /// <summary>Returns null when no side of the model has one simple piece of texture, such as a wall of planks.</summary>
        /// <param name="outward">The direction of the new side, level in the plan.</param>
        public static CapTexture Find(MeshData model, IReadOnlyList<MeshVertex> vertices, Vector3 outward)
        {
            Vector3 along = Vector3.Cross(Vector3.up, outward);
            Vector3[] directions = new[] { outward, -outward, along, -along, Vector3.up, Vector3.down };
            for (int i = 0; i < directions.Length; i++)
            {
                Side side = Side.Read(model, vertices, directions[i], outward);
                if (side != null)
                {
                    return new CapTexture(side, i < 2);
                }
            }

            return null;
        }

        /// <param name="corners">The corners of the new side.</param>
        public List<Vector2> UvsAt(IReadOnlyList<Vector3> corners, Vector3 outward)
        {
            // The same place on the end of the model, or the middle of a side that points another way.
            if (_isSameDirection)
            {
                return corners.Select(corner => _side.UvAt(_side.Flatten(corner))).ToList();
            }

            Vector3 along = Vector3.Cross(Vector3.up, outward);
            List<Vector2> flat = corners.Select(corner => new Vector2(Vector3.Dot(corner, along), corner.y)).ToList();
            Rect area = BoxAround(flat);
            float scale = Mathf.Min(1f, _side.Area.width / Mathf.Max(0.001f, area.width), _side.Area.height / Mathf.Max(0.001f, area.height));
            return flat.ConvertAll(point => _side.UvAt(_side.Area.center + ((point - area.center) * scale)));
        }

        private static Rect BoxAround(IReadOnlyCollection<Vector2> points)
        {
            return Rect.MinMaxRect(points.Min(point => point.x), points.Min(point => point.y), points.Max(point => point.x), points.Max(point => point.y));
        }

        /// <summary>All triangles of the model that point in one direction, and how the texture lies on them.</summary>
        private sealed class Side
        {
            private readonly Vector3 _right;
            private readonly Vector3 _up;
            private readonly Vector2 _middle;
            private readonly Vector2 _uvMiddle;
            private readonly Vector2 _uvPerRight;
            private readonly Vector2 _uvPerUp;
            private readonly Rect _uvArea;

            private Side(int submesh, Vector3 right, Vector3 up, List<(Vector2 Point, Vector2 Uv, float Weight)> samples)
            {
                Submesh = submesh;
                _right = right;
                _up = up;
                Area = BoxAround(samples.ConvertAll(sample => sample.Point));
                _uvArea = BoxAround(samples.ConvertAll(sample => sample.Uv));
                float weight = samples.Sum(sample => sample.Weight);
                _middle = samples.Aggregate(Vector2.zero, (sum, sample) => sum + (sample.Point * sample.Weight)) / weight;
                _uvMiddle = samples.Aggregate(Vector2.zero, (sum, sample) => sum + (sample.Uv * sample.Weight)) / weight;
                (_uvPerRight, _uvPerUp) = Fit(samples);
                float squaredError = samples.Sum(sample => (Unlimited(sample.Point) - sample.Uv).sqrMagnitude * sample.Weight) / weight;
                Error = Mathf.Sqrt(squaredError) / Mathf.Max(1e-5f, _uvArea.size.magnitude);
            }

            public int Submesh { get; }

            public Rect Area { get; }

            /// <summary>How badly one flat piece of texture describes the side, compared to its size.</summary>
            private float Error { get; }

            public static Side Read(MeshData model, IReadOnlyList<MeshVertex> vertices, Vector3 direction, Vector3 outward)
            {
                const float SmallestSize = 0.05f;
                Vector3 up = Mathf.Abs(direction.y) > 0.5f ? outward : Vector3.up;
                Vector3 right = Vector3.Cross(up, direction);
                return Enumerable.Range(0, model.Submeshes.Count)
                    .Select(submesh => (Submesh: submesh, Samples: SamplesOf(model.Submeshes[submesh], vertices, direction, right, up)))
                    .Where(found => found.Samples.Count > 0)
                    .OrderByDescending(found => found.Samples.Sum(sample => sample.Weight))
                    .Take(1)
                    .Select(found => new Side(found.Submesh, right, up, found.Samples))
                    .FirstOrDefault(side => side.Error < LargestError && side._uvArea.size.magnitude > 1e-4f
                        && side.Area.width > SmallestSize && side.Area.height > SmallestSize);
            }

            public Vector2 Flatten(Vector3 position) => new Vector2(Vector3.Dot(position, _right), Vector3.Dot(position, _up));

            /// <summary>Never outside the texture of this side.</summary>
            public Vector2 UvAt(Vector2 point)
            {
                Vector2 uv = Unlimited(point);
                return new Vector2(Mathf.Clamp(uv.x, _uvArea.xMin, _uvArea.xMax), Mathf.Clamp(uv.y, _uvArea.yMin, _uvArea.yMax));
            }

            private Vector2 Unlimited(Vector2 point)
            {
                Vector2 offset = point - _middle;
                return _uvMiddle + (_uvPerRight * offset.x) + (_uvPerUp * offset.y);
            }

            private static List<(Vector2 Point, Vector2 Uv, float Weight)> SamplesOf(
                List<int> indexes, IReadOnlyList<MeshVertex> vertices, Vector3 direction, Vector3 right, Vector3 up)
            {
                List<(Vector2, Vector2, float)> samples = new List<(Vector2, Vector2, float)>();
                for (int i = 0; i + 2 < indexes.Count; i += 3)
                {
                    MeshVertex[] corners = { vertices[indexes[i]], vertices[indexes[i + 1]], vertices[indexes[i + 2]] };
                    Vector3 normal = Vector3.Cross(
                        corners[1].PiecePosition - corners[0].PiecePosition, corners[2].PiecePosition - corners[0].PiecePosition);
                    float area = normal.magnitude;
                    if (area > 1e-7f && Vector3.Dot(normal, direction) > SmallestAlignment * area)
                    {
                        samples.AddRange(corners.Select(corner =>
                            (new Vector2(Vector3.Dot(corner.PiecePosition, right), Vector3.Dot(corner.PiecePosition, up)), corner.Uv, area)));
                    }
                }

                return samples;
            }

            /// <summary>The least squares method: the even mapping that comes closest to all corners.</summary>
            private (Vector2 PerRight, Vector2 PerUp) Fit(List<(Vector2 Point, Vector2 Uv, float Weight)> samples)
            {
                float xx = 0f;
                float xy = 0f;
                float yy = 0f;
                Vector2 uvX = Vector2.zero;
                Vector2 uvY = Vector2.zero;
                foreach ((Vector2 point, Vector2 uv, float weight) in samples)
                {
                    Vector2 offset = point - _middle;
                    Vector2 uvOffset = uv - _uvMiddle;
                    xx += weight * offset.x * offset.x;
                    xy += weight * offset.x * offset.y;
                    yy += weight * offset.y * offset.y;
                    uvX += uvOffset * (weight * offset.x);
                    uvY += uvOffset * (weight * offset.y);
                }

                float determinant = (xx * yy) - (xy * xy);
                return determinant < 1e-9f
                    ? (Vector2.zero, Vector2.zero)
                    : (((uvX * yy) - (uvY * xy)) / determinant, ((uvY * xx) - (uvX * xy)) / determinant);
            }
        }
    }
}
