using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Finds what somebody looks at without asking the world, so also what is behind a wall.</summary>
    public static class LookedAt
    {
        public const int Nothing = -1;

        private const float NearestMiss = 1.3f;

        /// <summary>Far away things are small, so the aim may be further beside them.</summary>
        private const float MissForMetre = 0.05f;

        /// <param name="direction">With a length of 1.</param>
        /// <returns>The number of the place that is closest to the middle of the view, or <see cref="Nothing"/>.</returns>
        public static int Find(Vector3 eye, Vector3 direction, IReadOnlyList<Vector3> places)
        {
            return Enumerable.Range(0, places.Count)
                .Where(i => MissOf(eye, direction, places[i]) <= 1f)
                .OrderBy(i => MissOf(eye, direction, places[i]))
                .DefaultIfEmpty(Nothing)
                .First();
        }

        /// <returns>0 for a perfect aim and 1 for one that is just good enough.</returns>
        private static float MissOf(Vector3 eye, Vector3 direction, Vector3 place)
        {
            Vector3 toPlace = place - eye;
            float ahead = Vector3.Dot(toPlace, direction);
            float beside = (toPlace - direction * ahead).magnitude;
            return ahead <= 0f ? float.MaxValue : beside / Mathf.Max(NearestMiss, ahead * MissForMetre);
        }
    }
}
