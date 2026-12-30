using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>
    /// Splits what grows while nobody is near between those who take it. The work of the absence is done by one settler after the
    /// other, so without this each of them would get everything.
    /// </summary>
    internal static class SharedWork
    {
        /// <returns>The part, from 0 to 1, of something in the town that everybody with this job uses.</returns>
        public static float ShareOfAll(CommanderTable table, SettlerJob job) => ShareFor(WorkersOf(table, job).Count);

        /// <returns>Tells for a place which part of what grows there belongs to each settler whose work area it is in.</returns>
        public static Func<Vector3, float> ShareByPlace(CommanderTable table, SettlerJob job)
        {
            List<SettlerRecord> workers = WorkersOf(table, job);
            return place => ShareFor(workers.Count(worker => worker.WorkArea.Contains(place)));
        }

        private static float ShareFor(int workers) => 1f / Mathf.Max(1, workers);

        private static List<SettlerRecord> WorkersOf(CommanderTable table, SettlerJob job)
        {
            return table.Record.Settlers
                .Where(settler => settler.Job == job && settler.IsAlive && !settler.IsOffDuty && Takes(settler) && JobList.HomeProblem(table, settler) == null)
                .Where(settler => (JobList.Make(job) as IAbsentJob)?.JobProblem(table, settler) == null)
                .ToList();
        }

        private static bool Takes(SettlerRecord settler) => settler.Job != SettlerJob.Forester || !settler.DoesOnlyPlant;
    }
}
