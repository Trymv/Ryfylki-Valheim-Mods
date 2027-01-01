using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Settlers walk through each other, so without this all who wait in the same place would stand inside each other. Somebody
    /// who only stands around steps aside when another one stands there too.
    /// </summary>
    internal sealed class ElbowRoom
    {
        /// <summary>All in metres.</summary>
        private const float Narrow = 1f;
        private const float Wide = 1.4f;
        private const float SameFloor = 1.5f;
        private const float HighestStep = 0.5f;
        private const float ChestHeight = 1.2f;
        private const float ExactDistance = 0.4f;

        private const float SecondsBetweenLooks = 1f;
        private const float SecondsAfterStep = 4f;
        private const int Directions = 10;

        /// <summary>Asking the maps of the game for a way takes time.</summary>
        private const int MostWays = 10;

        private static readonly float[] s_distances = { 1.4f, 2f, 2.8f, 3.8f, 5f, 6.5f };

        private Vector3? _place;
        private float _nextLook;
        private float _lastCall;

        /// <summary>Call this in every update in which the settler only stands around.</summary>
        public void Stand(SettlerMind mind, float dt)
        {
            // After a walk somewhere else, the old place means nothing.
            _place = Time.time - _lastCall > SecondsBetweenLooks ? null : _place;
            _lastCall = Time.time;
            if (!_place.HasValue && Time.time >= _nextLook)
            {
                _nextLook = Time.time + SecondsBetweenLooks;
                if (MustStepAside(mind.Body))
                {
                    _place = FindFree(mind, mind.transform.position);
                    if (!_place.HasValue && TryStepStraight(mind))
                    {
                        return;
                    }
                }
            }

            mind.Body.ClaimPlace(_place ?? mind.transform.position);
            if (!_place.HasValue)
            {
                mind.Stop();
                return;
            }

            mind.Stroll();
            if (mind.WalkTo(_place.Value, ExactDistance, false, dt) != WalkResult.Walking)
            {
                _place = null;
                _nextLook = Time.time + SecondsAfterStep;
            }
        }

        /// <summary>Without asking whether there is a way.</summary>
        /// <param name="body">Null for somebody who is not in the world yet.</param>
        /// <param name="center">The place itself is never chosen.</param>
        /// <returns>Null when everything around it is full.</returns>
        public static Vector3? FindRoom(SettlerBody body, Vector3 center) => FreeFloors(body, center).Select(floor => (Vector3?)floor).FirstOrDefault();

        /// <returns>Null when everything around it is full, or when the game knows no way.</returns>
        private static Vector3? FindFree(SettlerMind mind, Vector3 center)
        {
            return FreeFloors(mind.Body, center)
                .Take(MostWays)
                .Where(floor => Pathfinding.instance.HavePath(mind.transform.position, floor, GentlePaths.Walker))
                .Select(floor => (Vector3?)floor)
                .FirstOrDefault();
        }

        /// <summary>For the time in which the game has no map yet, such as after the town was loaded.</summary>
        private bool TryStepStraight(SettlerMind mind)
        {
            const float farthest = 3f;
            const float speed = 1.4f;
            const float kneeHeight = 0.5f;
            Vector3 start = mind.transform.position;
            Vector3? place = Footing.IsHigh(start) ? null : FindRoom(mind.Body, start);
            bool isClear = place.HasValue
                && Vector3.Distance(place.Value, start) < farthest
                && !Footing.IsBlocked(start + Vector3.up * kneeHeight, place.Value + Vector3.up * kneeHeight);
            if (isClear)
            {
                mind.Stop();
                mind.Body.ClaimPlace(place.Value);
                mind.Body.Glide(place.Value, 0f, speed);
                _nextLook = Time.time + SecondsAfterStep;
            }

            return isClear;
        }

        private static IEnumerable<Vector3> FreeFloors(SettlerBody body, Vector3 center)
        {
            float start = Random.Range(0f, 360f);
            return s_distances
                .SelectMany(distance => Enumerable.Range(0, Directions).Select(turn => center + Quaternion.Euler(0f, start + turn * 360f / Directions, 0f) * Vector3.forward * distance))
                .Select(point => FreePlace.TryFindFloor(point, HighestStep, HighestStep, out Vector3 floor) ? floor : (Vector3?)null)
                .Where(floor => floor.HasValue)
                .Select(floor => floor.Value)
                .Where(floor => !FreePlace.IsOnFurniture(floor) && !IsTaken(body, floor) && !Footing.IsBlocked(center + Vector3.up * ChestHeight, floor + Vector3.up * ChestHeight));
        }

        private static bool IsTaken(SettlerBody body, Vector3 place) => SettlerBody.All.Any(other => other != body && (other.IsClaiming(place, Wide) || IsAt(other, place, Wide)));

        /// <summary>Of two who both only stand around, just one goes. Those who work there or pass by stay as they are.</summary>
        private static bool MustStepAside(SettlerBody body)
        {
            const float standing = 0.3f;
            return SettlerBody.All.Any(other => other != body
                && IsAt(other, body.transform.position, Narrow)
                && other.GetVelocity().magnitude < standing
                && (!other.HasClaim || other.SettlerId < body.SettlerId));
        }

        private static bool IsAt(SettlerBody other, Vector3 place, float distance)
        {
            Vector3 position = other.transform.position;
            return Mathf.Abs(position.y - place.y) < SameFloor && Utils.DistanceXZ(position, place) < distance;
        }
    }
}
