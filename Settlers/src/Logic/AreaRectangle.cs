using System;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>A rectangle on the ground, turned around the upright axis. The height plays no part.</summary>
    public readonly struct AreaRectangle : IEquatable<AreaRectangle>
    {
        public AreaRectangle(Vector3 center, float width, float length, float yaw)
        {
            Center = center;
            Width = width;
            Length = length;
            Yaw = yaw;
        }

        public Vector3 Center { get; }

        /// <summary>The whole size along the own x axis.</summary>
        public float Width { get; }

        /// <summary>The whole size along the own z axis.</summary>
        public float Length { get; }

        public float Yaw { get; }

        public bool IsEmpty => Width <= 0f || Length <= 0f;

        private Quaternion Turn => TurnAround(Yaw);

        /// <summary>In square metres.</summary>
        public float Size => Width * Length;

        /// <param name="margin">Counts points this far outside too. Negative numbers make the area smaller.</param>
        public bool Contains(Vector3 point, float margin = 0f)
        {
            Vector3 offset = ToOwnDirection(point - Center);
            return !IsEmpty && Mathf.Abs(offset.x) <= Width * 0.5f + margin && Mathf.Abs(offset.z) <= Length * 0.5f + margin;
        }

        /// <summary>How far outside the area a point is, or 0 inside it.</summary>
        public float DistanceTo(Vector3 point)
        {
            Vector3 offset = ToOwnDirection(point - Center);
            float outsideX = Mathf.Max(0f, Mathf.Abs(offset.x) - Width * 0.5f);
            float outsideZ = Mathf.Max(0f, Mathf.Abs(offset.z) - Length * 0.5f);
            return Mathf.Sqrt(outsideX * outsideX + outsideZ * outsideZ);
        }

        /// <param name="shareX">From 0 to 1 along the width.</param>
        /// <param name="shareZ">From 0 to 1 along the length.</param>
        public Vector3 PointAt(float shareX, float shareZ)
        {
            return Center + Turn * new Vector3((shareX - 0.5f) * Width, 0f, (shareZ - 0.5f) * Length);
        }

        /// <summary>A direction in the world, seen from the area: x along the width and z along the length.</summary>
        public Vector3 ToOwnDirection(Vector3 direction) => TurnAround(-Yaw) * new Vector3(direction.x, 0f, direction.z);

        public Vector3 ToWorldDirection(Vector3 ownDirection) => Turn * ownDirection;

        public AreaRectangle MovedTo(Vector3 center) => new AreaRectangle(center, Width, Length, Yaw);

        public AreaRectangle TurnedBy(float degrees) => new AreaRectangle(Center, Width, Length, Mathf.Repeat(Yaw + degrees, 360f));

        /// <summary>The four corners in order around the area.</summary>
        public Vector3[] Corners() => new[] { PointAt(0f, 0f), PointAt(1f, 0f), PointAt(1f, 1f), PointAt(0f, 1f) };

        public bool Equals(AreaRectangle other)
        {
            return Center.Equals(other.Center) && Width.Equals(other.Width) && Length.Equals(other.Length) && Yaw.Equals(other.Yaw);
        }

        public override bool Equals(object obj) => obj is AreaRectangle other && Equals(other);

        public override int GetHashCode() => Center.GetHashCode() ^ (Width.GetHashCode() * 397) ^ (Length.GetHashCode() * 7919) ^ Yaw.GetHashCode();

        /// <summary>Written out, because Quaternion.Euler only works inside the game.</summary>
        private static Quaternion TurnAround(float yaw)
        {
            float half = yaw * Mathf.Deg2Rad * 0.5f;
            return new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half));
        }
    }
}
