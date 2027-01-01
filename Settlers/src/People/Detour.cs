using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// A jump over something low, or a few steps to the side, for somebody who walks against a bush or a small tree. The way that
    /// the game found often goes on from there.
    /// </summary>
    internal sealed class Detour
    {
        private const float SecondsBlocked = 1.5f;
        private const float SecondsAside = 1.1f;
        private const float BlockedDistance = 0.5f;
        private const float FreedDistance = 4f;
        private const float LookAhead = 3f;
        private const float FloorAhead = 1.5f;
        private const float PersonDistance = 2f;
        private const float EyeHeight = 0.7f;
        private const float BodyRadius = 0.3f;

        /// <summary>A walk that began later than this is a new one.</summary>
        private const float SecondsOfPause = 0.5f;

        private static readonly int s_solidLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        /// <summary>In degrees from the way that is blocked. The next attempt takes the next ones.</summary>
        private static readonly float[][] s_turns = { new[] { 50f, -50f }, new[] { 100f, -100f }, new[] { 150f, -150f, 180f } };

        private Vector3 _lastPlace;
        private Vector3 _blockedPlace;
        private float _blockedSeconds;
        private float _asideUntil;
        private Vector3 _direction;
        private int _attempts;
        private bool _hasJumped;
        private float _lastUpdate;

        /// <param name="next">The next bend of the way, or its end.</param>
        /// <param name="isWalking">False while the game has no way and the settler only stands.</param>
        /// <param name="isOutside">With a player in the wild, where a jump is also a way up a steep hill.</param>
        /// <returns>The direction to step in now, or null to go on as usual.</returns>
        public Vector3? Update(SettlerBody body, Vector3 next, bool isWalking, bool isOutside, float dt)
        {
            _blockedSeconds = Time.time - _lastUpdate > SecondsOfPause ? 0f : _blockedSeconds;
            _lastUpdate = Time.time;
            if (Time.time < _asideUntil)
            {
                return _direction;
            }

            Vector3 place = body.transform.position;
            if (!isWalking || Vector3.Distance(place, _lastPlace) > BlockedDistance)
            {
                _lastPlace = place;
                _blockedSeconds = 0f;
                if (Vector3.Distance(place, _blockedPlace) > FreedDistance)
                {
                    _attempts = 0;
                    _hasJumped = false;
                }

                return null;
            }

            _blockedSeconds += dt;
            if (_blockedSeconds < SecondsBlocked)
            {
                return null;
            }

            _blockedPlace = place;
            _blockedSeconds = 0f;
            _asideUntil = Time.time + SecondsAside;
            Vector3 ahead = next - place;
            ahead.y = 0f;
            ahead.Normalize();

            // On a tower, a jump could end on the wrong side of the wall. Nobody jumps over other people.
            bool mayJump = !Footing.IsHigh(place) && !Avoidance.IsSomebodyAt(body, place, PersonDistance);
            if (mayJump && !_hasJumped && IsLowObstacle(place, ahead))
            {
                _hasJumped = true;
                _direction = ahead;
                body.Jump();
                return _direction;
            }

            ChooseSide(ahead);
            if (mayJump && isOutside)
            {
                body.Jump();
            }

            return _direction;
        }

        /// <summary>Something that a jump helps against. Anything else only looks like jumping for no reason.</summary>
        private static bool IsLowObstacle(Vector3 place, Vector3 ahead)
        {
            const float radius = 0.2f;
            const float kneeHeight = 0.45f;
            const float heightOfJump = 1.2f;
            const float reach = 1f;
            const float landing = 1.4f;
            const float steepestGround = 0.7f;
            return Physics.SphereCast(place + Vector3.up * kneeHeight, radius, ahead, out RaycastHit hit, reach, s_solidLayers, QueryTriggerInteraction.Ignore)
                && hit.normal.y < steepestGround
                && !Physics.SphereCast(place + Vector3.up * heightOfJump, radius, ahead, out RaycastHit _, landing, s_solidLayers, QueryTriggerInteraction.Ignore);
        }

        private void ChooseSide(Vector3 ahead)
        {
            Vector3 eye = _blockedPlace + Vector3.up * EyeHeight;
            _direction = s_turns[_attempts % s_turns.Length]
                .Select(turn => Quaternion.Euler(0f, turn, 0f) * ahead)
                .OrderByDescending(direction => Footing.HasFloor(_blockedPlace + direction * FloorAhead))
                .ThenByDescending(direction => FreeDistance(eye, direction))
                .First();
            _attempts++;
        }

        private static float FreeDistance(Vector3 eye, Vector3 direction) => Physics.SphereCast(eye, BodyRadius, direction, out RaycastHit hit, LookAhead, s_solidLayers) ? hit.distance : LookAhead;
    }
}
