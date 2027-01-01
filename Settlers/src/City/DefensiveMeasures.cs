using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>The research that makes what players built stronger, everywhere in the world. Doors have their own.</summary>
    internal static class DefensiveMeasures
    {
        /// <summary>In metres. Ballistas often stand on outer walls.</summary>
        public const float DistanceFromTown = 20f;

        public static WorldResearch Buildings { get; } = new WorldResearch("ryfylki_buildings_", UpgradeCosts.HighestDefensiveMeasures);

        public static WorldResearch Doors { get; } = new WorldResearch("ryfylki_doors_", UpgradeCosts.HighestDoors);

        public static bool IsFor(WearNTear building) => IsOfPlayers(building) && building.GetComponent<Door>() == null;

        /// <summary>Not the gates of ruins and camps.</summary>
        public static bool IsDoorOfPlayers(WearNTear building) => building.GetComponent<Door>() != null && IsOfPlayers(building);

        /// <returns>The town that this place belongs to, or else one close by. Null far from every town.</returns>
        public static CommanderTable TownAround(Vector3 place)
        {
            CommanderTable town = Cities.At(place);
            return town != null ? town : Cities.At(place, DistanceFromTown);
        }

        /// <summary>Until format 17 each town had its own levels. The best one counts for the world.</summary>
        public static void ShareLevelsOf(CommanderTable table)
        {
            CityRecord record = table.Record;
            if (record.DoorLevel > 0 || record.DefensiveLevel > 0)
            {
                Doors.RaiseTo(record.DoorLevel);
                Buildings.RaiseTo(record.DefensiveLevel);
                record.DoorLevel = 0;
                record.DefensiveLevel = 0;
                table.Save();
            }
        }

        private static bool IsOfPlayers(WearNTear building)
        {
            Piece piece = building.GetComponent<Piece>();
            return piece != null && piece.IsPlacedByPlayer();
        }
    }
}
