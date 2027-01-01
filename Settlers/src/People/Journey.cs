using System.Collections.Generic;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>One walk to a place. Notices when the settler gets no further.</summary>
    internal sealed class Journey
    {
        private const float SecondsUntilStuck = 10f;

        /// <summary>The game first has to look at the ground, which can take some seconds in a new place.</summary>
        private const float SecondsWithoutWay = 5f;
        private const float LongestSeconds = 180f;
        private const float HighestStep = 2f;

        /// <summary>For places where somebody shall stand exactly, such as the top of a stair.</summary>
        private const float HighestStepWhenExact = 1.2f;
        private const float ExactDistance = 1f;
        private const float SameTargetDistance = 1f;

        /// <summary>The game looks for a new way to the same place only every fifth second.</summary>
        private const float PatienceWhileClimbing = 2f;

        /// <summary>Somebody who follows a player is put beside them instead of trying for long.</summary>
        private const float PatienceOutside = 0.7f;

        private readonly Vector3 _target;
        private readonly float _patienceForHills;
        private readonly VisitedPlaces _visited = new VisitedPlaces();
        private float _secondsWithoutProgress;
        private float _standingSeconds;
        private float _seconds;
        private float _secondsWithoutMap;
        private int _ladderPlans;
        private int _floorPlans;
        private readonly Queue<Vector3> _floorWay = new Queue<Vector3>();

        /// <param name="isOutside">With a player in the wild, where steep hills are normal.</param>
        public Journey(Vector3 target, Vector3 start, bool isOutside)
        {
            IsClimbing = isOutside;
            _patienceForHills = isOutside ? PatienceOutside : PatienceWhileClimbing;
            _target = target;
            _visited.Visit(start);
        }

        /// <summary>No normal way was found, so ladders and steep hills are allowed.</summary>
        public bool IsClimbing { get; private set; }

        /// <summary>The ladders on the way, or null.</summary>
        public LadderWalk Ladders { get; private set; }

        /// <returns>False when no ladder leads there, or when it was tried often enough.</returns>
        public bool TryTakeLadders(SettlerMind mind)
        {
            const int mostPlans = 3;
            Ladders = _ladderPlans < mostPlans ? LadderWalk.Plan(mind, _target, _ladderPlans == 0) : null;
            _ladderPlans++;
            return Ladders != null;
        }

        /// <summary>For the top of a tower or an upper floor, when the map has no way to a place that is near.</summary>
        /// <returns>False when there is none, or when it was tried often enough.</returns>
        public bool TryCrossFloor(Vector3 place)
        {
            const int mostPlans = 2;
            if (_floorPlans >= mostPlans || !Footing.IsHigh(place) || !FloorWalk.IsNear(place, _target))
            {
                return false;
            }

            _floorPlans++;
            FloorWalk.Find(place, _target).ForEach(_floorWay.Enqueue);
            return _floorWay.Count > 0;
        }

        /// <returns>False when the settler is not on such a way.</returns>
        public bool TryStepOnFloor(SettlerBody body)
        {
            if (_floorWay.Count == 0)
            {
                return false;
            }

            body.Glide(_floorWay.Dequeue(), 0f, FloorWalk.Speed);
            _secondsWithoutProgress = 0f;
            _standingSeconds = 0f;
            return true;
        }

        public void LeaveLadders()
        {
            Ladders = null;
            _secondsWithoutProgress = 0f;
            _standingSeconds = 0f;
        }

        /// <summary>Whether the settler waits for the map, instead of looking for another way.</summary>
        public bool MayWaitForMap(float dt)
        {
            const float longest = 40f;
            _secondsWithoutMap += dt;
            return _secondsWithoutMap < longest;
        }

        public bool IsTo(Vector3 target) => Utils.DistanceXZ(target, _target) < SameTargetDistance;

        public bool HasArrived(Vector3 position, float distance) => Utils.DistanceXZ(position, _target) <= distance && Mathf.Abs(position.y - _target.y) < (distance < ExactDistance ? HighestStepWhenExact : HighestStep);

        /// <param name="isStanding">The game has no way, or has come to the end of it.</param>
        public WalkResult Update(Vector3 position, bool isStanding, bool mayClimb, float dt)
        {
            _seconds += dt;
            _secondsWithoutProgress += dt;
            _standingSeconds = isStanding ? _standingSeconds + dt : 0f;
            if (_visited.Visit(position))
            {
                _secondsWithoutProgress = 0f;
            }

            float patience = IsClimbing ? _patienceForHills : 1f;
            bool isStuck = _standingSeconds > SecondsWithoutWay * patience || _secondsWithoutProgress > SecondsUntilStuck * patience || _seconds > LongestSeconds;
            if (!isStuck)
            {
                return WalkResult.Walking;
            }

            if (IsClimbing || !mayClimb)
            {
                return WalkResult.Stuck;
            }

            Climb();
            return WalkResult.Walking;
        }

        /// <summary>Starts again with ladders and steep hills.</summary>
        public void Climb()
        {
            IsClimbing = true;
            _secondsWithoutProgress = 0f;
            _standingSeconds = 0f;
            _seconds = 0f;
            _visited.Forget();
        }
    }
}
