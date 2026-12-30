using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>The opening that a door closes, seen from above.</summary>
    public readonly struct Doorway
    {
        private readonly Vector3 _middle;
        private readonly Vector3 _across;
        private readonly Vector3 _through;
        private readonly float _halfWidth;

        /// <param name="across">Along the closed door.</param>
        /// <param name="through">The direction to walk through it.</param>
        public Doorway(Vector3 middle, Vector3 across, Vector3 through, float halfWidth)
        {
            _middle = middle;
            _across = across;
            _through = through;
            _halfWidth = halfWidth;
        }

        /// <param name="way">The corners of a way, from where somebody stands.</param>
        /// <param name="farthest">How many metres of the way count.</param>
        public bool IsCrossedBy(IReadOnlyList<Vector3> way, float farthest)
        {
            float walked = 0f;
            bool isCrossed = false;
            for (int i = 1; i < way.Count && walked < farthest && !isCrossed; i++)
            {
                Vector3 step = way[i] - way[i - 1];
                step.y = 0f;
                float length = step.magnitude;
                float share = length < 0.001f ? 0f : Mathf.Min(1f, (farthest - walked) / length);
                isCrossed = IsCrossed(way[i - 1], way[i - 1] + step * share);
                walked += length;
            }

            return isCrossed;
        }

        private bool IsCrossed(Vector3 from, Vector3 to)
        {
            float before = Vector3.Dot(from - _middle, _through);
            float after = Vector3.Dot(to - _middle, _through);
            if (before * after > 0f || Mathf.Approximately(before, after))
            {
                return false;
            }

            Vector3 crossing = Vector3.Lerp(from, to, before / (before - after));
            return Mathf.Abs(Vector3.Dot(crossing - _middle, _across)) <= _halfWidth;
        }
    }
}
