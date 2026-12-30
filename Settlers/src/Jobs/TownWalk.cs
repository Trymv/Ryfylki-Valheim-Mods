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

        private readonly bool _isPatrol;
        private Vector3? _place;
        private float _standUntil;

        /// <param name="isPatrol">For guards, who stay on roads and floors.</param>
        public TownWalk(bool isPatrol = false) => _isPatrol = isPatrol;

        /// <returns>False when the settler knows no way to any of the places that were tried.</returns>
        public static bool TryFindPlace(SettlerMind mind, out Vector3 place, bool isPatrol = false)
        {
            Vector3? found = Enumerable.Range(0, FarTries + NearTries)
                .Select(attempt => OnGround(attempt < FarTries ? AnywhereInTown(mind) : NearSettler(mind)))
                .Select(point => isPatrol ? RoadSearch.NearestTo(point) : point)
                .Where(point => mind.Table.Record.Area.Contains(point) && !Footing.IsDeepWater(point))
                .Where(point => Pathfinding.instance.HavePath(mind.transform.position, point, GentlePaths.Walker))
                .Select(point => (Vector3?)point)
                .FirstOrDefault();
            place = found ?? mind.transform.position;
            return found.HasValue;
        }

        public void Update(SettlerMind mind, float dt)
        {
            if (Time.time < _standUntil)
            {
                mind.Stop();
                return;
            }

            if (!_place.HasValue)
            {
                // From a place without any way, such as a roof, only the table is always worth a try.
                _place = TryFindPlace(mind, out Vector3 found, _isPatrol) ? found : mind.Table.transform.position;
            }

            mind.Stroll();
            if (_isPatrol)
            {
                mind.StayOnRoads();
            }

            if (mind.WalkTo(_place.Value, WalkDistance, false, dt, true) != WalkResult.Walking)
            {
                _place = null;
                _standUntil = Time.time + Random.Range(ShortestStand, LongestStand);
            }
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
