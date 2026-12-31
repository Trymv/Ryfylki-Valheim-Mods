using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Ways over one floor that the maps of the game are too rough for, such as around the hole of a ladder on top of a tower.
    /// Looking for one takes a few milliseconds, so it is not for every update.
    /// </summary>
    internal static class FloorWalk
    {
        /// <summary>In metres.</summary>
        public const float Farthest = 9f;
        public const float Speed = 2f;

        private const float SameHeight = 1f;
        private const float HighestStep = 0.4f;
        private const float ChestHeight = 1.2f;
        private const float StepBetween = 0.25f;

        public static bool IsNear(Vector3 from, Vector3 to) => Mathf.Abs(from.y - to.y) < SameHeight && Utils.DistanceXZ(from, to) < Farthest;

        public static FloorMap MapAround(Vector3 place) => new FloorMap(place, Farthest, TryStep);

        /// <returns>The corners of the way, with the goal as the last one. Empty when there is no way.</returns>
        public static List<Vector3> Find(Vector3 from, Vector3 to) => IsNear(from, to) ? FloorMap.Shorten(from, MapAround(from).WayTo(to), CanWalkStraight) : new List<Vector3>();

        private static Vector3? TryStep(Vector3 from, Vector3 point)
        {
            bool isFree = FreePlace.TryFindFloor(point, HighestStep, HighestStep, out Vector3 floor) && !Footing.IsBlocked(from + Vector3.up * ChestHeight, floor + Vector3.up * ChestHeight);
            return isFree ? floor : (Vector3?)null;
        }

        private static bool CanWalkStraight(Vector3 from, Vector3 to)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Utils.DistanceXZ(from, to) / StepBetween));
            return !Footing.IsBlocked(from + Vector3.up * ChestHeight, to + Vector3.up * ChestHeight)
                && Enumerable.Range(1, steps).All(step => FreePlace.TryFindFloor(Vector3.Lerp(from, to, (float)step / steps), HighestStep, HighestStep, out Vector3 _));
        }
    }
}
