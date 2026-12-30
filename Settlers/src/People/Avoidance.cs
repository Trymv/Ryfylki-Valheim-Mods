using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Trade;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Settlers walk around players and each other. They also never push anybody: in a narrow door they rather walk through each
    /// other than block it.
    /// </summary>
    internal static class Avoidance
    {
        /// <summary>In metres. From here on a settler turns a little, so that the way around somebody is short.</summary>
        private const float SeenDistance = 4f;
        private const float HighestDifference = 2f;

        /// <summary>Between the middles of two people who pass each other.</summary>
        private const float Clearance = 1f;

        /// <summary>Somebody this near to the way ahead is in the way.</summary>
        private const float HalfWidthOfWay = 0.85f;

        /// <summary>People beside or behind a settler are passed already.</summary>
        private const float Beside = 0.3f;

        /// <summary>Two who meet head-on both go to their own right.</summary>
        private const float HeadOnOffset = 0.25f;

        /// <summary>Nobody walks in circles around somebody who stands exactly where they must go.</summary>
        private const float GoalDistance = 0.8f;

        /// <summary>Behind somebody who walks at least this much of the own speed in the same direction, a settler just follows.</summary>
        private const float ShareOfSpeed = 0.7f;

        /// <param name="next">The next bend of the way, or its end.</param>
        /// <param name="agentTypeId">The map that the settler walks by.</param>
        /// <returns>The same direction, or one that leads past the first person in the way.</returns>
        public static Vector3 Around(SettlerBody body, Vector3 direction, Vector3 next, int agentTypeId)
        {
            Vector3 ahead = Flat(direction).normalized;
            Character other = ahead == Vector3.zero ? null : FindInWay(body, ahead, next);
            if (other == null)
            {
                return direction;
            }

            Vector3 place = body.transform.position;
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            float offset = Vector3.Dot(right, other.transform.position - place);
            Vector3 side = right * (offset > HeadOnOffset ? -1f : 1f);
            foreach (Vector3 passing in new[] { side, -side }.Select(way => other.transform.position + way * Clearance))
            {
                if (RoadPaths.HasRoom(place, passing, agentTypeId))
                {
                    return Flat(passing - place).normalized * direction.magnitude;
                }
            }

            // No room on either side, so they walk through each other.
            return direction;
        }

        public static bool IsSomebodyAt(SettlerBody body, Vector3 place, float distance) => OthersThan(body).Any(other => Mathf.Abs(other.transform.position.y - place.y) < HighestDifference && Utils.DistanceXZ(other.transform.position, place) < distance);

        /// <summary>Must be repeated, because the game makes new bodies all the time.</summary>
        public static void IgnoreOthers(SettlerBody body)
        {
            Player.GetAllPlayers().ForEach(player => Ignore(body, player));
            SettlerBody.All.ForEach(other => Ignore(body, other));
            MerchantStand.Colliders.ForEach(other => Ignore(body, other));
        }

        /// <summary>For somebody who was made a moment ago, and for the animals of the town.</summary>
        public static void IgnoreAfterTouch(SettlerBody body, Collider touched)
        {
            Character other = touched.GetComponentInParent<Character>();
            if (other != null && (other is SettlerBody || other.IsPlayer() || other.IsTamed()))
            {
                Ignore(body, touched);
            }
        }

        private static IEnumerable<Character> OthersThan(SettlerBody body) => Player.GetAllPlayers().Concat<Character>(SettlerBody.All.Where(other => other != body && !other.IsHeldInPlace));

        private static Character FindInWay(SettlerBody body, Vector3 ahead, Vector3 next)
        {
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            return OthersThan(body)
                .Select(other => (Other: other, Towards: other.transform.position - body.transform.position))
                .Where(found => Mathf.Abs(found.Towards.y) < HighestDifference && Mathf.Abs(Vector3.Dot(right, found.Towards)) < HalfWidthOfWay)
                .Select(found => (found.Other, Distance: Vector3.Dot(ahead, found.Towards)))
                .Where(found => found.Distance > Beside && found.Distance < SeenDistance)
                .Where(found => Utils.DistanceXZ(found.Other.transform.position, next) > GoalDistance && !IsAheadAndWalking(body, found.Other, ahead))
                .OrderBy(found => found.Distance)
                .Select(found => found.Other)
                .FirstOrDefault();
        }

        private static bool IsAheadAndWalking(SettlerBody body, Character other, Vector3 ahead)
        {
            const float standing = 0.5f;
            float speed = Vector3.Dot(other.GetVelocity(), ahead);
            return speed > standing && speed > Vector3.Dot(body.GetVelocity(), ahead) * ShareOfSpeed;
        }

        private static Vector3 Flat(Vector3 direction) => new Vector3(direction.x, 0f, direction.z);

        private static void Ignore(SettlerBody body, Character other)
        {
            if (other != body)
            {
                Ignore(body, other.GetCollider());
            }
        }

        private static void Ignore(SettlerBody body, Collider other)
        {
            Collider own = body.GetCollider();
            if (own != null && other != null)
            {
                Physics.IgnoreCollision(own, other, true);
            }
        }
    }
}
