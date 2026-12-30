using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>One side of a trapdoor, with a point for each rail of a ladder.</summary>
    internal sealed class TrapdoorSide
    {
        private readonly Transform _first;
        private readonly Transform _second;

        public TrapdoorSide(Transform first, Transform second)
        {
            _first = first;
            _second = second;
        }

        public Vector3 Middle => (_first.position + _second.position) * 0.5f;

        public bool IsAlong(Vector3 direction, float likeness) => Mathf.Abs(Vector3.Dot((_first.position - _second.position).normalized, direction)) > likeness;

        public Transform PointClosestTo(Vector3 place)
        {
            return (_first.position - place).sqrMagnitude <= (_second.position - place).sqrMagnitude ? _first : _second;
        }
    }
}
