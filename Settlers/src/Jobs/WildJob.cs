using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Settlers who look for things in the wild around the town, in the shares that the player chose.</summary>
    internal abstract class WildJob : TripJob
    {
        protected abstract SettlerJob Job { get; }

        /// <summary>How many a normal settler finds.</summary>
        protected abstract float FindsEachSecond { get; }

        /// <summary>Everything in this world that settlers with this job can look for.</summary>
        protected abstract IReadOnlyList<WildKind> Kinds { get; }

        /// <summary>For the biomes around the town, and the research of the town.</summary>
        /// <param name="around">The biomes near the town.</param>
        /// <param name="verb">What it does there, such as live or grow.</param>
        public static string PlaceProblem(CommanderTable table, SettlerJob job, WildKind kind, Heightmap.Biome around, string verb)
        {
            Heightmap.Biome near = kind.Biome & around;
            return near == 0 ? $"Does not {verb} near this town" : Research.ProblemOf(table, job, near);
        }

        public override string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            string problem = JobList.ChestProblem(table, settler);
            if (problem != null)
            {
                return problem;
            }

            if (!ShareSources.HasChosen(settler, Job))
            {
                return "Choose what to look for";
            }

            return ToolProblem(settler) ?? ProblemOfAll(table, settler);
        }

        public override void AddLoot(CommanderTable table, SettlerRecord settler) => AddFinds(table, settler, ZNet.instance.GetTimeSeconds());

        public override void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            settler.TripWork = workSeconds;
            AddFinds(table, settler, time.Start);
        }

        protected abstract void AddFind(SettlerRecord settler, string kind);

        /// <param name="when">In seconds of the world's clock, because some days are better than others.</param>
        private void AddFinds(CommanderTable table, SettlerRecord settler, double when)
        {
            float luck = DailyLuck.At(settler.Id, when, EnvMan.instance.m_dayLengthSec);
            List<string> available = Available(table, settler);
            int finds = WorkMath.WholeAmount(CountFinds(settler.TripWork) * luck, Random.value);
            for (int i = 0; i < finds; i++)
            {
                string found = WeightedChoice.Pick(settler.SharesOf(Job).Amounts, available, Random.value);
                if (found != null)
                {
                    AddFind(settler, found);
                }
            }
        }

        protected virtual string ToolProblem(SettlerRecord settler) => null;

        /// <returns>Why the settler cannot bring this now, or null.</returns>
        protected abstract string ProblemOfKind(CommanderTable table, SettlerRecord settler, WildKind kind);

        /// <summary>The kinds that can be found now, chosen or not.</summary>
        private List<string> Available(CommanderTable table, SettlerRecord settler) => Kinds.Where(kind => ProblemOfKind(table, settler, kind) == null).Select(kind => kind.Name).ToList();

        protected override TripTimes PlanTrip(SettlerMind mind, float secondsUntilEvening) => TripPlan.ForDay(secondsUntilEvening);

        private float CountFinds(float workSeconds) => FindsEachSecond * workSeconds;

        /// <returns>Null when at least one of the chosen kinds can be found, and otherwise what is wrong with the most wanted one.</returns>
        private string ProblemOfAll(CommanderTable table, SettlerRecord settler)
        {
            Dictionary<string, int> shares = settler.SharesOf(Job).Amounts;
            List<string> problems = Kinds
                .Where(kind => shares.TryGetValue(kind.Name, out int share) && share > 0)
                .OrderByDescending(kind => shares[kind.Name])
                .Select(kind => ProblemOfKind(table, settler, kind))
                .ToList();
            return problems.Contains(null) ? null : problems.FirstOrDefault() ?? "Finds nothing of that near the town";
        }
    }
}
