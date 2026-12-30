using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>
    /// Gives each thrall who follows the player a place of their own. Bodies walk through each other, so without this all of them
    /// would stand in the same spot.
    /// </summary>
    internal static class Formation
    {
        /// <summary>All in metres.</summary>
        private const float StepForNewPlaces = 1f;
        private const float StepForNewHeading = 2.5f;
        private const float AboveLeader = 1.5f;
        private const float BelowLeader = 2f;
        private const float ChestHeight = 1.1f;
        private const float StandingSpeed = 0.3f;

        /// <summary>Furniture and boats around the player can change while nobody moves.</summary>
        private const float SecondsBetweenSearches = 10f;

        private static readonly Dictionary<Companion, Vector3> s_places = new Dictionary<Companion, Vector3>();
        private static List<Companion> s_followers = new List<Companion>();
        private static Vector3 s_heading = Vector3.forward;
        private static Vector3 s_headingPlace;
        private static Vector3 s_searchPlace;
        private static float s_nextSearch;
        private static float s_lastMove;

        /// <summary>For more than a moment. Then everybody goes exactly to their place.</summary>
        public static bool IsLeaderStanding => Time.time - s_lastMove > 0.7f;

        /// <returns>False when there is not enough room around the player, or none is known.</returns>
        public static bool TryGetPlace(Companion companion, out Vector3 place) => s_places.TryGetValue(companion, out place);

        public static void Update(Player leader)
        {
            List<Companion> followers = Companions.All.Where(IsFollowing).ToList();
            if (followers.Count == 0 || leader.IsSwimming() || ThrallLife.IsOnShip(leader))
            {
                s_places.Clear();
                s_followers.Clear();
                return;
            }

            Vector3 place = leader.transform.position;
            s_lastMove = leader.GetVelocity().magnitude > StandingSpeed ? Time.time : s_lastMove;
            if (Utils.DistanceXZ(place, s_headingPlace) > StepForNewHeading)
            {
                s_heading = FollowPlaces.TurnHeading(s_heading, place - s_headingPlace);
                s_headingPlace = place;
            }

            bool isOld = Vector3.Distance(place, s_searchPlace) > StepForNewPlaces || Time.time >= s_nextSearch || !followers.SequenceEqual(s_followers);
            if (isOld && leader.IsOnGround())
            {
                s_searchPlace = place;
                s_nextSearch = Time.time + SecondsBetweenSearches;
                s_followers = followers;
                GivePlaces(place);
            }
        }

        private static bool IsFollowing(Companion companion) => !companion.IsStaying && companion.Boat == null && companion.Cart == null;

        private static void GivePlaces(Vector3 leader)
        {
            s_places.Clear();
            List<Vector3> free = FollowPlaces.Around(leader, s_heading)
                .Select(point => FloorAt(leader, point))
                .Where(floor => floor.HasValue)
                .Select(floor => floor.Value)
                .Take(s_followers.Count)
                .ToList();
            for (int i = 0; i < free.Count; i++)
            {
                s_places[s_followers[i]] = free[i];
            }
        }

        /// <returns>Null when nobody can stand there, or something is between that place and the player.</returns>
        private static Vector3? FloorAt(Vector3 leader, Vector3 point)
        {
            bool isFree = FreePlace.TryFindFloor(point, AboveLeader, BelowLeader, out Vector3 floor)
                && !Footing.IsBlocked(leader + Vector3.up * ChestHeight, floor + Vector3.up * ChestHeight)
                && !Footing.IsDeepWater(floor);
            return isFree ? floor : (Vector3?)null;
        }
    }
}
