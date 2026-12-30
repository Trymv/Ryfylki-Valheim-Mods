using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Where a settler stands to use something that is too high to walk to, such as a bird's nest on a roof: on the floor or the
    /// ground as near as possible, with a long arm.
    /// </summary>
    internal static class ReachPlace
    {
        private const int Directions = 10;
        private const int MostWays = 16;
        private const float Above = 0.5f;
        private const float Below = 1.5f;

        private static readonly float[] s_distances = { 1.2f, 2f, 3f, 4.5f };

        /// <returns>The place of the thing itself when a way leads there, or when nothing better was found.</returns>
        public static Vector3 For(SettlerMind mind, Component thing)
        {
            Vector3 goal = thing.transform.position;
            Vector3 start = mind.transform.position;
            return HasWay(start, goal)
                ? goal
                : PlacesAround(goal, start).Take(MostWays).Where(place => HasWay(start, place)).DefaultIfEmpty(goal).First();
        }

        private static bool HasWay(Vector3 start, Vector3 place) => Pathfinding.instance.HavePath(start, place, GentlePaths.Climber);

        /// <summary>The nearest first, beginning on the side of the settler.</summary>
        private static IEnumerable<Vector3> PlacesAround(Vector3 goal, Vector3 settler)
        {
            Vector3 towards = settler - goal;
            towards.y = 0f;
            Vector3 first = towards.sqrMagnitude < 0.01f ? Vector3.forward : towards.normalized;
            foreach (Vector3 point in s_distances.SelectMany(distance => Enumerable.Range(0, Directions).Select(turn => goal + Quaternion.Euler(0f, turn * 360f / Directions, 0f) * first * distance)))
            {
                if (FreePlace.TryFindFloor(point, Above, Below, out Vector3 floor))
                {
                    yield return floor;
                }

                if (ZoneSystem.instance.GetGroundHeight(point, out float height) && FreePlace.TryFindFloor(new Vector3(point.x, height, point.z), Above, Above, out Vector3 ground))
                {
                    yield return ground;
                }
            }
        }
    }
}
