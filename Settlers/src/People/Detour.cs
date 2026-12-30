using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// A few steps to the side and a jump, for somebody who walks against a bush or a small tree. The way that the game found
    /// often goes on from there.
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

        private static readonly int s_solidLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        /// <summary>In degrees from the way that is blocked. The next attempt takes the next ones.</summary>
        private static readonly float[][] s_turns = { new[] { 50f, -50f }, new[] { 100f, -100f }, new[] { 150f, -150f, 180f } };

        private Vector3 _lastPlace;
        private Vector3 _blockedPlace;
        private float _blockedSeconds;
        private float _asideUntil;
        private Vector3 _direction;
        private int _attempts;

        /// <param name="target">Where the settler wants to go.</param>
        /// <param name="isWalking">False while the game has no way and the settler only stands.</param>
        /// <returns>The direction to step in now, or null to go on as usual.</returns>
        public Vector3? Update(SettlerBody body, Vector3 target, bool isWalking, float dt)
        {
            if (Time.time < _asideUntil)
            {
                return _direction;
            }

            Vector3 place = body.transform.position;
            if (!isWalking || Vector3.Distance(place, _lastPlace) > BlockedDistance)
            {
                _lastPlace = place;
                _blockedSeconds = 0f;
                _attempts = Vector3.Distance(place, _blockedPlace) > FreedDistance ? 0 : _attempts;
                return null;
            }

            _blockedSeconds += dt;
            if (_blockedSeconds < SecondsBlocked)
            {
                return null;
            }

            StartAside(body, target);
            return _direction;
        }

        private void StartAside(SettlerBody body, Vector3 target)
        {
            _blockedPlace = body.transform.position;
            Vector3 ahead = target - _blockedPlace;
            ahead.y = 0f;
            Vector3 eye = _blockedPlace + Vector3.up * EyeHeight;
            _direction = s_turns[_attempts % s_turns.Length]
                .Select(turn => Quaternion.Euler(0f, turn, 0f) * ahead.normalized)
                .OrderByDescending(direction => Footing.HasFloor(_blockedPlace + direction * FloorAhead))
                .ThenByDescending(direction => FreeDistance(eye, direction))
                .First();
            _attempts++;
            _blockedSeconds = 0f;
            _asideUntil = Time.time + SecondsAside;
            if (!Footing.IsHigh(_blockedPlace) && !Avoidance.IsSomebodyAt(body, _blockedPlace, PersonDistance))
            {
                // On a tower, a jump could end on the wrong side of the wall. Nobody jumps over other people.
                body.Jump();
            }
        }

        private static float FreeDistance(Vector3 eye, Vector3 direction) => Physics.SphereCast(eye, BodyRadius, direction, out RaycastHit hit, LookAhead, s_solidLayers) ? hit.distance : LookAhead;
    }
}
