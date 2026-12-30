using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Interface;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>Sends all thralls who follow the player into one boat, and calls them back.</summary>
    internal static class BoatCrew
    {
        /// <summary>In metres from the player, when the horn offers the orders for a boat.</summary>
        private const float NearDistance = 30f;

        public static bool IsAnybodyAboard => Companions.All.Any(companion => companion.Boat != null);

        public static bool IsAnybodyFollowing => Companions.All.Any(IsFollowing);

        public static bool IsBoatNear(Player player) => Ship.Instances.OfType<Ship>().Any(boat => boat != null && Vector3.Distance(boat.transform.position, player.transform.position) < NearDistance);

        /// <param name="asked">The thrall whose page the player looks at, who also comes when told to stay before. Null for none.</param>
        public static void Choose(Companion asked) => Selections.Start(null, new ObjectSelection<Ship>("a boat", BoatRide.Problem, boat => Board(boat, asked)));

        public static void LeaveAll()
        {
            List<Companion> aboard = Companions.All.Where(companion => companion.Boat != null).ToList();
            aboard.ForEach(companion => companion.LeaveBoat());
            Say(aboard.Count == 0 ? "None of your thralls is in a boat" : "Your thralls leave the boat");
        }

        private static bool IsFollowing(Companion companion) => companion.Boat == null && !companion.IsStaying;

        private static void Board(Ship boat, Companion asked)
        {
            List<Companion> all = Companions.All
                .Where(companion => companion.Boat == null && (companion == asked || !companion.IsStaying) && companion.Body != null)
                .OrderBy(companion => companion == asked ? 0 : 1)
                .ThenBy(companion => Vector3.Distance(companion.Body.transform.position, boat.transform.position))
                .ToList();
            int seats = BoatRide.CountFreeSeats(boat);
            all.Take(seats).ToList().ForEach(companion => companion.Board(boat));
            Say(Describe(all.Count, Mathf.Max(0, all.Count - seats)));
        }

        private static string Describe(int all, int left)
        {
            if (all == 0)
            {
                return "No thrall is following you";
            }

            if (left == 0)
            {
                return all == 1 ? "Your thrall goes aboard" : $"All {all} thralls go aboard";
            }

            return $"The boat is full: {left}/{all} thralls found no seat and stay with you";
        }

        private static void Say(string text) => Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
    }
}
