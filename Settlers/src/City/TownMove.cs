using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Thralls;

namespace RyfylkiSettlers.City
{
    /// <summary>Everybody walks out of the town. Then the table is removed, and the next one that the player builds gets the town.</summary>
    internal static class TownMove
    {
        /// <summary>Those who find no way out by then disappear where they are.</summary>
        public const float SecondsToLeave = 120f;

        public static void Start(Player player, CommanderTable table)
        {
            if (table.Record.IsLeaving)
            {
                return;
            }

            long tableId = ObjectId.GetOrMake(table);
            Companions.All.Where(companion => companion.TableId == tableId).ToList().ForEach(companion => Companions.End(companion, null));
            CityRecord record = table.Record;
            foreach (SettlerRecord settler in record.Settlers)
            {
                settler.CompanionOf = 0L;
                settler.HasFallenBody = false;
                if (settler.IsAway)
                {
                    // Already outside, and brings along what was found.
                    Trips.Finish(table, settler);
                    settler.IsPacked = true;
                }
            }

            record.LeavingSince = ZNet.instance.GetTimeSeconds();
            record.MovedBy = player.GetPlayerID();
            table.Save();
        }

        /// <summary>The player thought again.</summary>
        public static void Stop(CommanderTable table)
        {
            table.Record.LeavingSince = 0d;
            table.Record.Settlers.ForEach(settler => settler.IsPacked = false);
            table.Save();
        }

        /// <summary>Call this each second on the computer that owns the table.</summary>
        /// <returns>True when everybody is gone. The table does not exist any more then.</returns>
        public static bool TryFinish(CommanderTable table)
        {
            List<SettlerRecord> stillHere = table.Record.Settlers.Where(settler => settler.IsAlive && !settler.IsPacked).ToList();
            bool isTimeOver = ZNet.instance.GetTimeSeconds() - table.Record.LeavingSince > SecondsToLeave;
            if (stillHere.Count > 0 && !isTimeOver)
            {
                return false;
            }

            stillHere.ForEach(settler => settler.IsPacked = true);
            table.Save();
            table.Pack();
            return true;
        }
    }
}
