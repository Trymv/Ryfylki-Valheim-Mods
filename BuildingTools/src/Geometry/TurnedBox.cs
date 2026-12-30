using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>A box in the world that can be turned in any direction. Used to find pieces that are inside each other.</summary>
    public readonly struct TurnedBox
    {
        private const float SmallestSide = 1e-4f;

        private readonly Vector3 _centre;
        private readonly Vector3 _x;
        private readonly Vector3 _y;
        private readonly Vector3 _z;
        private readonly Vector3 _half;

        /// <param name="x">Direction of the local x axis, with length 1. The same goes for y and z.</param>
        /// <param name="half">Half of the size along each axis.</param>
        public TurnedBox(Vector3 centre, Vector3 x, Vector3 y, Vector3 z, Vector3 half)
        {
            _centre = centre;
            _x = x;
            _y = y;
            _z = z;
            _half = half;
        }

        /// <summary>The upright box around it.</summary>
        public Bounds Around
        {
            get
            {
                Vector3 extents = new Vector3(ReachAlong(Vector3.right), ReachAlong(Vector3.up), ReachAlong(Vector3.forward));
                return new Bounds(_centre, extents * 2f);
            }
        }

        /// <param name="depth">How far they must be inside each other. Pieces that only touch do not overlap.</param>
        public bool IsInside(TurnedBox other, float depth)
        {
            Vector3 between = other._centre - _centre;
            for (int i = 0; i < 3; i++)
            {
                if (IsApartAlong(other, between, Axis(i), depth) || IsApartAlong(other, between, other.Axis(i), depth))
                {
                    return false;
                }

                for (int j = 0; j < 3; j++)
                {
                    Vector3 across = Vector3.Cross(Axis(i), other.Axis(j));
                    if (across.sqrMagnitude > SmallestSide && IsApartAlong(other, between, across.normalized, depth))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>True when a side of both lies in the same plane and faces the same way, so both would be drawn in one place.</summary>
        public bool HasSideInSamePlane(TurnedBox other, float tolerance)
        {
            const float SmallestParallel = 0.9986f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 normal = Axis(i);
                float middle = Vector3.Dot(other._centre - _centre, normal);
                for (int j = 0; j < 3; j++)
                {
                    bool isParallel = Mathf.Abs(Vector3.Dot(normal, other.Axis(j))) > SmallestParallel;
                    float difference = other._half[j] - _half[i];
                    if (isParallel && (Mathf.Abs(middle + difference) < tolerance || Mathf.Abs(middle - difference) < tolerance))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private Vector3 Axis(int index)
        {
            if (index == 0)
            {
                return _x;
            }

            return index == 1 ? _y : _z;
        }

        private bool IsApartAlong(TurnedBox other, Vector3 between, Vector3 direction, float depth)
        {
            return Mathf.Abs(Vector3.Dot(between, direction)) > ReachAlong(direction) + other.ReachAlong(direction) - depth;
        }

        private float ReachAlong(Vector3 direction)
        {
            return (Mathf.Abs(Vector3.Dot(_x, direction)) * _half.x)
                + (Mathf.Abs(Vector3.Dot(_y, direction)) * _half.y)
                + (Mathf.Abs(Vector3.Dot(_z, direction)) * _half.z);
        }
    }
}
