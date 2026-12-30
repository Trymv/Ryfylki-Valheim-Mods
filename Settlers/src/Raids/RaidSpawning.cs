using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    /// <summary>How many raiders come to a town, and where they appear. Runs on the computers of the players there.</summary>
    internal static class RaidSpawning
    {
        private const int Attempts = 40;
        private const float NearestDistance = 15f;
        private const float FurtherEachAttempt = 1.3f;
        private const float RandomDistance = 12f;
        private const float WidestAngle = 35f;

        /// <summary>Groups spread around the place, so its middle must be some metres outside.</summary>
        private const float Margin = 8f;

        private static List<SpawnSystem.SpawnData> s_normal;
        private static List<SpawnSystem.SpawnData> s_enlarged;
        private static int s_level;

        /// <summary>True while the game makes raiders, and not normal monsters.</summary>
        public static bool IsRaidList { get; set; }

        public static List<SpawnSystem.SpawnData> Enlarge(List<SpawnSystem.SpawnData> normal)
        {
            int level = normal == null ? 1 : FindTown()?.Record.Level ?? 1;
            if (level <= 1)
            {
                return normal;
            }

            if (s_normal != normal || s_level != level)
            {
                s_normal = normal;
                s_level = level;
                s_enlarged = normal.Select(kind => Enlarge(kind, RaidRules.SizeAt(level))).ToList();
            }

            return s_enlarged;
        }

        /// <summary>Outside a gate, or anywhere around the town when no gates are marked.</summary>
        public static bool TryFindPlace(SpawnSystem system, SpawnSystem.SpawnData kind, out Vector3 place)
        {
            place = Vector3.zero;
            CommanderTable table = FindTown();
            bool isFound = false;
            for (int i = 0; table != null && !isFound && i < Attempts; i++)
            {
                place = ChoosePlace(table.Record.Area, table.Record.Gates, NearestDistance + i * FurtherEachAttempt);
                isFound = Cities.At(place, Margin) == null && GameAccess.IsSpawnPointGood(system, kind, ref place);
            }

            return isFound;
        }

        private static Vector3 ChoosePlace(AreaRectangle town, List<Vector3> gates, float distance)
        {
            Vector3 gate = gates.Count > 0 ? gates[Random.Range(0, gates.Count)] : RaidRules.PointOnBorder(town, Random.value);
            Vector3 direction = Quaternion.Euler(0f, Random.Range(-WidestAngle, WidestAngle), 0f) * RaidRules.DirectionOut(town, gate);
            return gate + direction * (distance + Random.Range(0f, RandomDistance));
        }

        /// <returns>The town of the raid that goes on, or null. Fights with a boss are left alone.</returns>
        private static CommanderTable FindTown()
        {
            RandomEvent raid = RandEventSystem.instance.GetCurrentRandomEvent();
            return raid == null || raid != RandEventSystem.instance.GetActiveEvent() ? null : Cities.At(raid.m_pos, Margin);
        }

        private static SpawnSystem.SpawnData Enlarge(SpawnSystem.SpawnData normal, float size)
        {
            SpawnSystem.SpawnData larger = normal.Clone();
            larger.m_maxSpawned = Mathf.RoundToInt(normal.m_maxSpawned * size);
            larger.m_groupSizeMax = Mathf.RoundToInt(normal.m_groupSizeMax * size);
            larger.m_spawnInterval = normal.m_spawnInterval / size;
            return larger;
        }
    }
}
