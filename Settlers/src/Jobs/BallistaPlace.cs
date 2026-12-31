using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Where a guard stands to fill a ballista. Many of them are on top of a parapet, where nobody can walk.</summary>
    internal static class BallistaPlace
    {
        private const int Directions = 12;
        private const int MostWays = 12;

        /// <summary>Each one is a map of a whole floor.</summary>
        private const int MostStarts = 4;

        /// <summary>All in metres.</summary>
        private const float Above = 0.5f;
        private const float Below = 2.6f;
        private const float EyeHeight = 1.6f;
        private const float MiddleOfBallista = 1f;

        /// <summary>From the middle of the ballista, which is more than two metres wide.</summary>
        private static readonly float[] s_distances = { 1.8f, 2.4f, 3f, 3.8f };

        /// <returns>The place of the ballista when there is no floor around it.</returns>
        public static Vector3 For(SettlerMind mind, Turret ballista)
        {
            Vector3 middle = ballista.transform.position;
            List<Vector3> places = s_distances
                .SelectMany(distance => Enumerable.Range(0, Directions).Select(turn => middle + Quaternion.Euler(0f, turn * 360f / Directions, 0f) * Vector3.forward * distance))
                .Select(point => FreePlace.TryFindFloor(point, Above, Below, out Vector3 floor) && !FreePlace.IsOnFurniture(floor) ? floor : (Vector3?)null)
                .Where(floor => floor.HasValue)
                .Select(floor => floor.Value)
                .Where(floor => CanReach(floor, ballista))
                .ToList();

            // The lowest floor comes first, because the higher ones are usually the top of the wall. All floors of one height count as
            // the same. Beside a wall at the edge of the town, nobody shall go out to the monsters.
            List<Vector3> best = places.OrderBy(floor => Mathf.Round(floor.y * 2f)).ThenBy(floor => !mind.Table.Record.Area.Contains(floor)).ThenBy(floor => Utils.DistanceXZ(floor, middle)).ToList();
            Vector3 post = mind.Settler.GuardPost;
            bool isPostHigh = mind.Settler.HasGuardPost && Footing.IsHigh(post);
            List<FloorMap> tops = StartsNear(mind, middle).Take(MostStarts).Select(FloorWalk.MapAround).ToList();
            return best.Where(floor => tops.Exists(top => top.Contains(floor)))
                .Concat(best.Where(floor => isPostHigh && TowerWatch.IsOnSameTop(post, floor)))
                .Concat(best.Take(MostWays).Where(floor => Pathfinding.instance.HavePath(mind.transform.position, floor, GentlePaths.Walker)))
                .Concat(best)
                .DefaultIfEmpty(middle)
                .First();
        }

        /// <summary>Where guards come to the floor of the ballista: by a ladder, or they stand there already.</summary>
        private static IEnumerable<Vector3> StartsNear(SettlerMind mind, Vector3 ballista)
        {
            return new[] { mind.transform.position }
                .Concat(mind.Table.Objects.Ladders.Select(ladder => ladder.Top).OrderBy(top => Vector3.Distance(top, ballista)))
                .Where(start => start.y - ballista.y < Above && ballista.y - start.y < Below && Utils.DistanceXZ(start, ballista) < FloorWalk.Farthest);
        }

        /// <summary>Not through a floor or a wall.</summary>
        private static bool CanReach(Vector3 floor, Turret ballista) => !Footing.IsBlocked(floor + Vector3.up * EyeHeight, ballista.transform.position + Vector3.up * MiddleOfBallista, ballista);
    }
}
