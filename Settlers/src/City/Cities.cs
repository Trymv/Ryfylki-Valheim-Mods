using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>All commander tables that are loaded now, and the towns that were loaded before.</summary>
    internal static class Cities
    {
        private static readonly List<CommanderTable> s_tables = new List<CommanderTable>();
        private static readonly Dictionary<long, FarTown> s_known = new Dictionary<long, FarTown>();

        public static IEnumerable<CommanderTable> All => s_tables.Where(table => table != null && table.IsReady);

        public static void Add(CommanderTable table) => s_tables.Add(table);

        public static void Remove(CommanderTable table) => s_tables.Remove(table);

        /// <summary>So the town can be found when it is no longer loaded.</summary>
        public static void Remember(long tableId, ZDOID dataId)
        {
            if (!s_known.TryGetValue(tableId, out FarTown known) || !known.IsReady)
            {
                s_known[tableId] = new FarTown(tableId, dataId);
            }
        }

        public static CommanderTable Find(long tableId) => All.FirstOrDefault(table => ObjectId.Of(table) == tableId);

        /// <returns>The loaded town, or what is saved about it when it is far away. Null for an unknown one.</returns>
        public static ITown FindTown(long tableId)
        {
            CommanderTable loaded = Find(tableId);
            if (loaded != null)
            {
                return loaded;
            }

            return s_known.TryGetValue(tableId, out FarTown known) && known.IsReady ? known : null;
        }

        /// <returns>The town that a point is in, or null.</returns>
        public static CommanderTable At(Vector3 point, float margin = 0f) => All.FirstOrDefault(table => table.Record.Area.Contains(point, margin));
    }
}
