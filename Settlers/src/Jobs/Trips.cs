using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Mining;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>A job that takes settlers out of the world for a while.</summary>
    internal interface ITripJob
    {
        /// <summary>What the settler brings back, for <see cref="SettlerRecord.TripWork"/> seconds of work.</summary>
        void AddLoot(CommanderTable table, SettlerRecord settler);
    }

    /// <summary>
    /// Settlers outside the town are only a time and a place in their record. So they come back although nobody was near, and
    /// nothing can be lost.
    /// </summary>
    internal static class Trips
    {
        public static double SecondsLeft(SettlerRecord settler) => settler.AwayUntil - ZNet.instance.GetTimeSeconds();

        /// <summary>A miner also waits until the mine is known again after a world is loaded, or the finds would be lost.</summary>
        public static bool IsOver(SettlerRecord settler) => settler.IsAway && SecondsLeft(settler) <= 0d && (settler.TripJob != SettlerJob.Miner || MineList.IsComplete);

        /// <summary>The body disappears where it stands.</summary>
        public static void Start(SettlerMind mind, TripTimes times)
        {
            SettlerRecord settler = mind.Settler;
            settler.AwayUntil = ZNet.instance.GetTimeSeconds() + times.AwaySeconds;
            settler.TripJob = settler.Job;
            settler.TripMineId = settler.MineId;
            settler.TripWork = times.WorkSeconds * mind.Efficiency * Research.YieldOf(mind.Table, settler.Job);
            settler.TripPlace = mind.transform.position;
            mind.Table.Save();
            mind.Body.Leave();
        }

        /// <summary>Call <see cref="CommanderTable.Save"/> after this.</summary>
        public static void Finish(CommanderTable table, SettlerRecord settler)
        {
            settler.WorkedUntil = System.Math.Max(settler.WorkedUntil, settler.AwayUntil);
            settler.AwayUntil = 0d;
            (JobList.Make(settler.TripJob) as ITripJob)?.AddLoot(table, settler);
        }

        public static string Describe(SettlerRecord settler)
        {
            const float secondsInMinute = 60f;
            string left = $"back in {Mathf.Max(1, Mathf.CeilToInt((float)SecondsLeft(settler) / secondsInMinute))} min";
            switch (settler.TripJob)
            {
                case SettlerJob.Miner:
                    return $"In the mine, {left}";
                case SettlerJob.Hunter:
                    return $"Hunting, {left}";
                case SettlerJob.Fisherman:
                    return $"Fishing, {left}";
                default:
                    return $"Gathering, {left}";
            }
        }
    }
}
