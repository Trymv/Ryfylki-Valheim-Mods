using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// The even slope over the edges of the steps of one piece. It is measured once, by looking down on the piece at many
    /// points. Spiral stairs have no such slope.
    /// </summary>
    internal sealed class StairRamp
    {
        private const int MeasuredPoints = 25;
        private const int FewestPoints = 5;
        private const float SideStep = 0.25f;
        private const float SideMargin = 0.15f;
        private const float LeastSlope = 0.2f;
        private const float MostSlope = 4f;
        private const float DeepestStep = 0.75f;
        private const float RoomAbove = 0.5f;
        private const float Upright = 0.99f;
        private const float HighestAboveLine = 0.4f;
        private const float NarrowHalfWidth = 0.8f;
        private const float NearTheSides = 0.6f;

        private readonly Transform _piece;
        private Vector3 _up;
        private Vector3 _side;
        private float _slope;
        private float _height;
        private float _start;
        private float _end;
        private float _top;
        private float _firstStep;
        private float _sideMiddle;
        private float _halfWidth;

        private StairRamp(Transform piece) => _piece = piece;

        public Collider[] Parts { get; private set; }

        public float Slope => _slope;

        public bool Exists => _piece != null;

        /// <summary>Null when the piece has no even slope.</summary>
        public static StairRamp Measure(Piece piece)
        {
            // A damaged piece can switch to other parts later, so those are known too.
            Collider[] allParts = piece.GetComponentsInChildren<Collider>(true).Where(part => !part.isTrigger).ToArray();
            Collider[] parts = allParts.Where(part => part.enabled && part.gameObject.activeInHierarchy).ToArray();
            if (parts.Length == 0 || piece.transform.up.y < Upright)
            {
                return null;
            }

            Bounds size = FindSize(piece.transform, parts);
            StairRamp ramp = MeasureAlong(piece.transform, parts, size, Vector3.forward, Vector3.right) ?? MeasureAlong(piece.transform, parts, size, Vector3.right, Vector3.forward);
            if (ramp != null)
            {
                ramp.Parts = allParts;
            }

            return ramp;
        }

        /// <summary>
        /// The height at which a round body with this radius rests on the edges of the steps. False when the point is not over
        /// the slope. It starts a little before the first step, where the body begins to touch it.
        /// </summary>
        public bool TryFindHeight(Vector3 point, float radius, out float height)
        {
            Vector3 local = _piece.InverseTransformPoint(point);
            float along = Vector3.Dot(local, _up);
            float across = Vector3.Dot(local, _side) - _sideMiddle;
            float lift = radius * (Mathf.Sqrt(1f + (_slope * _slope)) - 1f);
            float line = _height + (_slope * along) + lift;
            height = _piece.position.y + Mathf.Min(line, _top);
            return along >= _start - ((lift + _firstStep) / _slope) && along <= _end && Mathf.Abs(across) <= _halfWidth + SideMargin;
        }

        private static StairRamp MeasureAlong(Transform piece, Collider[] parts, Bounds size, Vector3 direction, Vector3 side)
        {
            float sideMiddle = Vector3.Dot(size.center, side);
            float length = Vector3.Dot(size.size, direction);
            float halfWidth = Vector3.Dot(size.extents, side);
            List<Vector2> steps = MeasureLine(piece, parts, size, direction, side, sideMiddle);
            if (steps.Count < FewestPoints)
            {
                return null;
            }

            float slope = FindSlope(steps);
            bool isTurned = slope < 0f;
            if (isTurned)
            {
                slope = -slope;
                steps = steps.ConvertAll(step => new Vector2(-step.x, step.y));
            }

            float lineHeight = steps.Max(step => step.y - (slope * step.x));
            bool isEven = steps.TrueForAll(step => lineHeight + (slope * step.x) - step.y < DeepestStep);
            bool isSameAtSides = halfWidth < NarrowHalfWidth || new[] { -NearTheSides, NearTheSides }.All(part =>
                MeasureLine(piece, parts, size, direction, side, sideMiddle + (part * halfWidth))
                    .TrueForAll(step => IsNearLine(isTurned ? new Vector2(-step.x, step.y) : step, slope, lineHeight)));
            if (!isEven || !isSameAtSides || slope < LeastSlope || slope > MostSlope)
            {
                return null;
            }

            float start = steps.Min(step => step.x);
            return new StairRamp(piece)
            {
                _up = isTurned ? -direction : direction,
                _side = side,
                _slope = slope,
                _height = lineHeight,
                _start = start,
                _firstStep = Mathf.Max(0f, lineHeight + (slope * start) - size.min.y),
                _end = steps.Max(step => step.x) + (length * 0.5f / MeasuredPoints),
                _top = steps.Max(step => step.y),
                _sideMiddle = sideMiddle,
                _halfWidth = halfWidth
            };
        }

        /// <summary>Corner stairs are even in the middle but not at both sides.</summary>
        private static bool IsNearLine(Vector2 step, float slope, float lineHeight)
        {
            float below = lineHeight + (slope * step.x) - step.y;
            return below < DeepestStep && below > -HighestAboveLine;
        }

        private static List<Vector2> MeasureLine(Transform piece, Collider[] parts, Bounds size, Vector3 direction, Vector3 side, float sidePlace)
        {
            float first = Vector3.Dot(size.min, direction);
            float length = Vector3.Dot(size.size, direction);
            List<Vector2> steps = new List<Vector2>();
            for (int i = 0; i < MeasuredPoints; i++)
            {
                float along = first + (length * (i + 0.5f) / MeasuredPoints);
                if (TryFindStep(piece, parts, size, (direction * along) + (side * sidePlace), side, out float height))
                {
                    steps.Add(new Vector2(along, height));
                }
            }

            return steps;
        }

        /// <summary>The highest of three points across, because a ladder can have gaps.</summary>
        private static bool TryFindStep(Transform piece, Collider[] parts, Bounds size, Vector3 place, Vector3 side, out float height)
        {
            height = float.MinValue;
            float rayLength = size.size.y + (2f * RoomAbove);
            foreach (float shift in new[] { -SideStep, 0f, SideStep })
            {
                Vector3 start = place + (side * shift);
                start.y = size.max.y + RoomAbove;
                Ray ray = new Ray(piece.TransformPoint(start), -piece.up);
                foreach (Collider part in parts)
                {
                    height = part.Raycast(ray, out RaycastHit hit, rayLength) ? Mathf.Max(height, piece.InverseTransformPoint(hit.point).y) : height;
                }
            }

            return height > float.MinValue;
        }

        private static float FindSlope(List<Vector2> steps)
        {
            float middleX = steps.Average(step => step.x);
            float middleY = steps.Average(step => step.y);
            float spread = steps.Sum(step => (step.x - middleX) * (step.x - middleX));
            return spread <= 0f ? 0f : steps.Sum(step => (step.x - middleX) * (step.y - middleY)) / spread;
        }

        /// <summary>In the directions of the piece itself, so a turned piece does not look larger than it is.</summary>
        private static Bounds FindSize(Transform piece, Collider[] parts)
        {
            Vector3 smallest = Vector3.positiveInfinity;
            Vector3 largest = Vector3.negativeInfinity;
            foreach (Collider part in parts)
            {
                Bounds own = OwnBounds(part, out Matrix4x4 toWorld);
                Matrix4x4 toPiece = piece.worldToLocalMatrix * toWorld;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 direction = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    Vector3 point = toPiece.MultiplyPoint3x4(own.center + Vector3.Scale(own.extents, direction));
                    smallest = Vector3.Min(smallest, point);
                    largest = Vector3.Max(largest, point);
                }
            }

            Bounds size = new Bounds();
            size.SetMinMax(smallest, largest);
            return size;
        }

        private static Bounds OwnBounds(Collider part, out Matrix4x4 toWorld)
        {
            toWorld = part.transform.localToWorldMatrix;
            if (part is BoxCollider box)
            {
                return new Bounds(box.center, box.size);
            }

            if (part is MeshCollider mesh && mesh.sharedMesh != null)
            {
                return mesh.sharedMesh.bounds;
            }

            toWorld = Matrix4x4.identity;
            return part.bounds;
        }
    }
}
