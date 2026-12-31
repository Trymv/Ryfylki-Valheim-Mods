using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>Stakewalls and sharp stakes, which the research Defensive Measures makes stronger.</summary>
    internal static class SpikedWalls
    {
        /// <summary>In metres. Such walls often stand outside of the town, where monsters can also attack them.</summary>
        public const float DistanceFromTown = 20f;

        private static readonly HashSet<string> s_names = new HashSet<string>
        {
            "stake_wall",
            "piece_stakewall_blackwood",
            "piece_sharpstakes",
            "piece_dvergr_sharpstakes",
            "piece_dvergr_stake_wall",
        };

        public static bool IsOne(WearNTear building) => s_names.Contains(Utils.GetPrefabName(building.gameObject));

        /// <returns>0 far from a town, or without any upgrade.</returns>
        public static int LevelAt(Vector3 place)
        {
            CommanderTable town = Cities.At(place);
            town = town != null ? town : Cities.At(place, DistanceFromTown);
            return town == null ? 0 : town.Record.SpikesLevel;
        }
    }
}
