using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    /// <summary>All towns of the world, also those that are not loaded. Only the server knows them.</summary>
    internal static class KnownTowns
    {
        /// <summary>Looking through the whole world takes some time.</summary>
        private const float SecondsBetweenSearches = 60f;

        private static readonly List<long> s_tables = new List<long>();
        private static float s_nextSearch;

        public static void Forget()
        {
            s_tables.Clear();
            s_nextSearch = 0f;
        }

        /// <returns>The town that a point is in or beside, or null.</returns>
        public static ITown At(Vector3 point, float margin)
        {
            Search();
            return s_tables.Select(Cities.FindTown).FirstOrDefault(town => town != null && town.Record.Area.Contains(point, margin));
        }

        private static void Search()
        {
            if (Time.time < s_nextSearch)
            {
                return;
            }

            s_nextSearch = Time.time + SecondsBetweenSearches;
            List<ZDO> found = new List<ZDO>();
            int index = 0;
            bool isDone = false;
            while (!isDone)
            {
                isDone = ZDOMan.instance.GetAllZDOsWithPrefabIterative(TablePiece.Name, found, ref index);
            }

            s_tables.Clear();
            foreach (ZDO table in found.Distinct().Where(table => table.GetLong(ObjectId.Key) != 0L && table.GetByteArray(CommanderTable.CityKey) != null))
            {
                long tableId = table.GetLong(ObjectId.Key);
                Cities.Remember(tableId, table.m_uid);
                s_tables.Add(tableId);
            }
        }
    }
}
