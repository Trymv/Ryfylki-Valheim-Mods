using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>A thrall walks to the boat that the player chose, sits down on a free seat, and stays there until told to leave.</summary>
    internal sealed class BoatRide
    {
        /// <summary>From the side of the boat. The step over the edge is done at once.</summary>
        private const float BoardingDistance = 2.5f;
        private const float WalkDistance = 1.5f;
        private const float RunDistance = 8f;

        /// <summary>For a boat in deep water, where no way leads to.</summary>
        private const float LongestJump = 20f;
        private const float SecondsUntilStuck = 7f;
        private const float MovedDistance = 1.5f;
        private const string SeatAnimation = "attach_chair";

        private readonly Companion _companion;
        private Vector3 _lastPlace;
        private float _secondsInPlace;

        public BoatRide(Companion companion) => _companion = companion;

        /// <returns>Why nobody can sit in this boat, or null.</returns>
        public static string Problem(Ship boat) => CountFreeSeats(boat) > 0 ? null : "There is no free seat in this boat";

        /// <summary>Without the seats that others are on their way to.</summary>
        public static int CountFreeSeats(Ship boat)
        {
            int expected = Companions.All.Count(companion => companion.Boat == boat && companion.Body != null && !companion.Body.IsResting);
            return Mathf.Max(0, FreeSeats(boat, null).Count() - expected);
        }

        public void Update(SettlerMind mind, float dt)
        {
            SettlerBody body = mind.Body;
            Chair seat = SeatsOf(_companion.Boat).FirstOrDefault(body.IsSittingOn);
            if (seat != null && !seat.IsInUse())
            {
                _secondsInPlace = 0f;
                body.Status = "Sitting in the boat";
                return;
            }

            // From a bed in the town, or because the player wants this seat.
            body.GetUp();
            mind.Combat.Relax(mind);
            body.Status = "Going to the boat";
            Vector3 edge = NearestPointOf(_companion.Boat, body.transform.position);
            float distance = Utils.DistanceXZ(body.transform.position, edge);
            bool isThere = distance < BoardingDistance;
            if (!isThere)
            {
                bool isStuck = mind.WalkTo(edge, WalkDistance, distance > RunDistance, dt, true) == WalkResult.Stuck;
                isStuck |= GetsNowhere(body, dt);
                if (isStuck && distance > LongestJump)
                {
                    GiveUp("finds no way to the boat");
                    return;
                }

                isThere = isStuck;
            }

            if (isThere)
            {
                mind.Stop();
                Board(body);
            }
        }

        private void Board(SettlerBody body)
        {
            _secondsInPlace = 0f;
            Chair free = FreeSeats(_companion.Boat, body).FirstOrDefault();
            if (free == null)
            {
                GiveUp("finds no free seat in the boat");
            }
            else
            {
                body.SitInBoat(free, _companion.Boat);
            }
        }

        private void GiveUp(string message)
        {
            _companion.LeaveBoat();
            Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{_companion.Settler?.Name ?? "The thrall"} {message}");
        }

        private bool GetsNowhere(SettlerBody body, float dt)
        {
            _secondsInPlace += dt;
            if (Vector3.Distance(body.transform.position, _lastPlace) > MovedDistance)
            {
                _lastPlace = body.transform.position;
                _secondsInPlace = 0f;
            }

            return _secondsInPlace > SecondsUntilStuck;
        }

        /// <summary>Worked out here, because the game's engine only answers for colliders that are switched on.</summary>
        private static Vector3 NearestPointOf(Ship boat, Vector3 point)
        {
            BoxCollider hull = boat.m_floatCollider;
            Vector3 half = hull.size * 0.5f;
            Vector3 local = hull.transform.InverseTransformPoint(point) - hull.center;
            Vector3 inside = new Vector3(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y), Mathf.Clamp(local.z, -half.z, half.z));
            return hull.transform.TransformPoint(inside + hull.center);
        }

        private static IEnumerable<Chair> SeatsOf(Ship boat) => boat.GetComponentsInChildren<Chair>().Where(chair => chair.m_attachPoint != null);

        /// <summary>Real seats first, and the places to hold on to the mast last.</summary>
        private static IEnumerable<Chair> FreeSeats(Ship boat, SettlerBody body) => SeatsOf(boat).Where(chair => HomeLife.IsFree(chair, body)).OrderBy(chair => chair.m_attachAnimation == SeatAnimation ? 0 : 1);
    }
}
