using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>The research that makes everything that players built stronger, except doors, which have their own research.</summary>
    internal static class DefensiveMeasures
    {
        /// <summary>In metres. Outer walls often stand outside of the town, where monsters can also attack them.</summary>
        public const float DistanceFromTown = 20f;

        public static bool IsFor(WearNTear building)
        {
            Piece piece = building.GetComponent<Piece>();
            return piece != null && piece.IsPlacedByPlayer() && building.GetComponent<Door>() == null;
        }

        /// <returns>The town that this place belongs to, or else one close by. Null far from every town.</returns>
        public static CommanderTable TownAround(Vector3 place)
        {
            CommanderTable town = Cities.At(place);
            return town != null ? town : Cities.At(place, DistanceFromTown);
        }

        /// <returns>0 far from a town, or without any upgrade.</returns>
        public static int LevelAt(Vector3 place)
        {
            CommanderTable town = TownAround(place);
            return town == null ? 0 : town.Record.DefensiveLevel;
        }
    }
}
