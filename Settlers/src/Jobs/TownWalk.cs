using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Walks from one place in the town to another, with a look around in between.</summary>
    internal sealed class TownWalk
    {
        private const float WalkDistance = 1.5f;
        private const float ShortestStand = 3f;
        private const float LongestStand = 8f;

        /// <summary>How far inside the edge of the town the walks stay, as a share of its sides.</summary>
        private const float Inset = 0.08f;

        /// <summary>The game often does not know the way to the other end of a large town, so some places are near.</summary>
        private const int FarTries = 4;
        private const int NearTries = 4;
        private const float NearDistance = 20f;

        /// <summary>In metres. Shorter walks, and those back to where the settler came from, look like walking back and forth.</summary>
        private const float ShortestWalk = 6f;
        private const float DistanceFromLastPlace = 12f;

        /// <summary>After a large town was loaded, the game needs up to a minute to make its maps. Until then nothing has a way.</summary>
        private const float SecondsForMaps = 60f;
        private const float SecondsBetweenLooks = 2f;

        private readonly bool _isPatrol;
        private Vector3? _place;
        private Vector3? _cameFrom;
        private bool _mayClimb;
        private float? _lostSince;
        private float _standUntil;

        /// <param name="isPatrol">For guards, who stay on roads and floors.</param>
        public TownWalk(bool isPatrol = false) => _isPatrol = isPatrol;

        /// <param name="cameFrom">Where the last walk began, if there was one.</param>
        /// <returns>False when the settler knows no way to any of the places that were tried.</returns>
        public static bool TryFindPlace(SettlerMind mind, out Vector3 place, bool isPatrol = false, Vector3? cameFrom = null)
        {
            Vector3 start = mind.transform.position;
            List<Vector3> places = Enumerable.Range(0, FarTries + NearTries)
                .Select(attempt => OnGround(attempt < FarTries ? AnywhereInTown(mind) : NearSettler(mind)))
                .Select(point => isPatrol ? RoadSearch.NearestTo(point) : point)
                .Where(point => mind.Table.Record.Area.Contains(point) && !Footing.IsDeepWater(point))
                .OrderByDescending(point => isPatrol && RoadSearch.IsRoadOrFloor(point))
                .ThenByDescending(point => IsWorthTheWalk(point, start, cameFrom))
                .ToList();

            // Steep stairs can be the only way out of a house. Whoever climbed in must also find out again. In the open, the
            // climber would only lead over rocks and walls.
            Vector3? found = places.Where(point => HasWay(mind, point, GentlePaths.Walker))
                .Concat(places.Where(point => !Footing.IsInTheOpen(start) && HasWay(mind, point, GentlePaths.Climber)))
                .Select(point => (Vector3?)point)
                .FirstOrDefault();
            place = found ?? mind.transform.position;
            return found.HasValue;
        }

        public void Update(SettlerMind mind, float dt)
        {
            if (Time.time < _standUntil)
            {
                mind.StandAround(dt);
                return;
            }

            if (!_place.HasValue && !TryChoosePlace(mind))
            {
                mind.StandAround(dt);
                return;
            }

            mind.Stroll();
            mind.Body.ClaimPlace(_place.Value);
            if (_isPatrol)
            {
                mind.StayOnRoads();
            }

            if (mind.WalkTo(_place.Value, WalkDistance, false, dt, _mayClimb) != WalkResult.Walking)
            {
                _place = null;
                _standUntil = Time.time + Random.Range(ShortestStand, LongestStand);
            }
        }

        /// <returns>False when the settler stays here for now, such as while the game makes its maps.</returns>
        private bool TryChoosePlace(SettlerMind mind)
        {
            Vector3 start = mind.transform.position;
            bool isInTheOpen = Footing.IsInTheOpen(start);
            bool isFound = TryFindPlace(mind, out Vector3 place, _isPatrol, _cameFrom);
            _lostSince = isFound ? null : _lostSince ?? Time.time;
            if (Time.time - _lostSince < SecondsForMaps)
            {
                _standUntil = Time.time + SecondsBetweenLooks;
                return false;
            }

            _lostSince = null;
            _mayClimb = !isFound || !isInTheOpen;
            _cameFrom = start;
            _place = isFound ? place : PlaceBesideTable(mind);
            return _place.HasValue;
        }

        private static bool IsWorthTheWalk(Vector3 place, Vector3 start, Vector3? cameFrom)
        {
            return Utils.DistanceXZ(place, start) > ShortestWalk && !(cameFrom.HasValue && Utils.DistanceXZ(place, cameFrom.Value) < DistanceFromLastPlace);
        }

        private static bool HasWay(SettlerMind mind, Vector3 place, Pathfinding.AgentType kind) => Pathfinding.instance.HavePath(mind.transform.position, place, kind);

        /// <summary>
        /// From a place without any way, such as a roof, only the table is always worth a try. Everybody gets an own place there,
        /// because nobody can stand in the middle of the table and all would end in the same spot in front of it.
        /// </summary>
        /// <returns>Null for those who are there already, and when there is no room.</returns>
        private static Vector3? PlaceBesideTable(SettlerMind mind)
        {
            const float besideTable = 8f;
            const float sameFloor = 2f;
            Vector3 table = mind.Table.transform.position;
            Vector3 place = mind.transform.position;
            bool isAtTable = Utils.DistanceXZ(place, table) < besideTable && Mathf.Abs(place.y - table.y) < sameFloor;
            return isAtTable ? null : ElbowRoom.FindRoom(mind.Body, table);
        }

        private static Vector3 AnywhereInTown(SettlerMind mind) => mind.Table.Record.Area.PointAt(Random.Range(Inset, 1f - Inset), Random.Range(Inset, 1f - Inset));

        private static Vector3 NearSettler(SettlerMind mind)
        {
            Vector2 offset = Random.insideUnitCircle * NearDistance;
            return mind.transform.position + new Vector3(offset.x, 0f, offset.y);
        }

        private static Vector3 OnGround(Vector3 point) => ZoneSystem.instance.GetGroundHeight(point, out float height) ? new Vector3(point.x, height, point.z) : point;
    }
}
