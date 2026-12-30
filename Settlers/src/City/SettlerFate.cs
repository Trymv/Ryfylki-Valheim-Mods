using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Thralls;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>Death and revival, which also happen to thralls far from the town.</summary>
    internal static class SettlerFate
    {
        public static void RecordDeath(ITown town, long settlerId, Vector3 place)
        {
            SettlerRecord settler = town.Record.Find(settlerId);
            if (settler != null)
            {
                settler.IsAlive = false;
                settler.HasFallenBody = true;
                settler.DiedAt = ZNet.instance.GetTimeSeconds();
                settler.DeathPlace = place;
                town.Save();
                MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, $"{settler.Name} has died");
            }
        }

        public static void MarkAlive(ITown town, long settlerId)
        {
            SettlerRecord settler = town.Record.Find(settlerId);
            settler.IsAlive = true;
            settler.HasFallenBody = false;
            town.Save();
        }

        /// <summary>Without cost, where the settler died. Far from the town, a thrall follows the player again.</summary>
        public static void ReviveOnTheSpot(ITown town, SettlerBody body)
        {
            MarkAlive(town, body.SettlerId);
            body.Rise();
            if (!(town is CommanderTable))
            {
                Companions.Follow(town, body.TableId, body.SettlerId);
            }
        }

        /// <returns>How long the body of a dead settler still lies there.</returns>
        public static double SecondsToRevive(SettlerRecord settler)
        {
            const float secondsInMinute = 60f;
            return settler.DiedAt + SettlersPlugin.Options.ReviveMinutes.Value * secondsInMinute - ZNet.instance.GetTimeSeconds();
        }
    }
}
