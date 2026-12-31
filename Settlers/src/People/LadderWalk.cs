using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Leads a settler over all ladders between two floors. The maps of the game often have no way over small landings, and need
    /// long until they are ready.
    /// </summary>
    internal sealed class LadderWalk
    {
        private const float Speed = 2f;
        private const float NearFoot = 0.6f;
        private const float HeightAtFoot = 1f;

        /// <summary>From here the settler can go straight to the ladder, also without a way in the map.</summary>
        private const float StraightDistance = 2.5f;
        private const float SecondsWithoutWay = 12f;
        private const float LongestWalk = 90f;
        private const float EyeHeight = 1.7f;
        private const float StepBetween = 0.5f;

        /// <summary>The hole that a ladder comes up through can be between it and the place.</summary>
        private const float LeastFloor = 0.6f;

        private readonly List<Vector3> _ends;
        private int _next;
        private bool _hasLookedAtFloor;
        private float _standing;
        private float _seconds;

        private LadderWalk(List<Vector3> ends) => _ends = ends;

        public bool IsDone => _next >= _ends.Count;

        /// <summary>The place to walk to now, by the usual way. Only the first one is far away.</summary>
        public Vector3 Next => _ends[_next];

        /// <param name="mayGoDownFirst">Whether the target can be on another tower. Only once for each walk, or a place on the same tower
        /// without a way would send the settler down and up again.</param>
        /// <returns>Null when no ladder leads there.</returns>
        public static LadderWalk Plan(SettlerMind mind, Vector3 target, bool mayGoDownFirst)
        {
            Vector3 place = mind.transform.position;
            bool isOtherTower = mayGoDownFirst && Mathf.Abs(target.y - place.y) < HeightAtFoot && Footing.IsHigh(place);
            Vector3 goal = isOtherTower ? new Vector3(target.x, ZoneSystem.instance.GetGroundHeight(place), target.z) : target;
            List<Vector3> ends = LadderChain.Find(mind.Table.Objects.Ladders.ToList(), place, goal, IsSameFloor);
            return ends.Count == 0 ? null : new LadderWalk(ends);
        }

        /// <param name="isStanding">Whether the map has no way to <see cref="Next"/>.</param>
        public void Update(SettlerMind mind, bool isStanding, float dt)
        {
            _seconds += dt;
            _standing = isStanding ? _standing + dt : 0f;
            Vector3 place = mind.transform.position;
            if (isStanding && !_hasLookedAtFloor && _next == 0 && FloorWalk.IsNear(place, Next))
            {
                _hasLookedAtFloor = true;
                List<Vector3> way = FloorWalk.Find(place, Next);
                if (way.Count > 0)
                {
                    // The way ends at the foot of the ladder, so that one is not needed twice.
                    _ends.RemoveAt(0);
                    _ends.InsertRange(0, way);
                    mind.Body.Glide(Next, 0f, Speed);
                    _next++;
                    return;
                }
            }

            float distance = Utils.DistanceXZ(place, Next);
            bool isLevel = Mathf.Abs(place.y - Next.y) < HeightAtFoot;
            if (_next > 0 || (isLevel && distance < NearFoot) || (isLevel && isStanding && distance < StraightDistance && !Footing.IsBlocked(place + Vector3.up, Next + Vector3.up)))
            {
                mind.Body.Glide(Next, 0f, Speed);
                _next++;
            }
            else if (_standing > SecondsWithoutWay || _seconds > LongestWalk)
            {
                SettlersPlugin.Log.LogInfo($"{mind.Settler.Name} found no way from {place} to the ladder at {Next} and was put there.");
                mind.Body.PutAt(Next);
                _next++;
            }
        }

        private static bool IsSameFloor(Vector3 top, Vector3 place)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Utils.DistanceXZ(top, place) / StepBetween));
            int withFloor = Enumerable.Range(0, steps + 1).Count(step => Footing.HasFloor(Vector3.Lerp(top, place, (float)step / steps)));
            return withFloor >= (steps + 1) * LeastFloor && !Footing.IsBlocked(top + Vector3.up * EyeHeight, place + Vector3.up * EyeHeight);
        }
    }
}
