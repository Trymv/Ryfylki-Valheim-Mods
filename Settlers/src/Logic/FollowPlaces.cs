using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Where thralls walk behind their leader, so that everybody has a place of their own.</summary>
    public static class FollowPlaces
    {
        /// <summary>
        /// To the right of the leader and behind, in metres, the best first. Nobody is straight behind while there is another place,
        /// because the camera is there.
        /// </summary>
        private static readonly Vector2[] s_offsets =
        {
            new Vector2(-1.7f, 2f), new Vector2(1.7f, 2f), new Vector2(-1.7f, 3.9f), new Vector2(1.7f, 3.9f),
            new Vector2(-3.5f, 2.9f), new Vector2(3.5f, 2.9f), new Vector2(-1.7f, 5.8f), new Vector2(1.7f, 5.8f),
            new Vector2(-3.5f, 4.8f), new Vector2(3.5f, 4.8f), new Vector2(-3.5f, 1f), new Vector2(3.5f, 1f),
            new Vector2(0f, 2.5f), new Vector2(0f, 4.3f), new Vector2(0f, 6.4f), new Vector2(0f, 8.2f), new Vector2(0f, 10f),
            new Vector2(-1.7f, -2.5f), new Vector2(1.7f, -2.5f),
        };

        public static int Count => s_offsets.Length;

        /// <param name="heading">The way that the leader walks, flat and 1 m long.</param>
        /// <returns>All places at the height of the leader, the best first.</returns>
        public static IEnumerable<Vector3> Around(Vector3 leader, Vector3 heading)
        {
            Vector3 right = new Vector3(heading.z, 0f, -heading.x);
            return s_offsets.Select(offset => leader + right * offset.x - heading * offset.y);
        }

        /// <summary>Turns with the leader, but not at each small step.</summary>
        /// <param name="moved">Since the last time.</param>
        public static Vector3 TurnHeading(Vector3 heading, Vector3 moved)
        {
            Vector3 flat = new Vector3(moved.x, 0f, moved.z);
            Vector3 turned = heading + flat.normalized * 1.5f;
            return flat.magnitude < 0.01f ? heading : turned.normalized;
        }
    }
}
