using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Mining;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Works inside the chosen mine: again and again for a while when it is close to the town, and otherwise until the evening.</summary>
    internal sealed class MinerJob : TripJob
    {
        private const float EntranceDistance = 0.9f;

        protected override string LeaveStatus => "Walking to the mine";

        public static bool IsNear(CommanderTable table, MineSite site) => table.Record.Area.DistanceTo(site.Place) <= SettlersPlugin.Options.FarthestWork.Value;

        /// <returns>What the way to the mine leaves for work, from 0 to 1.</returns>
        public static float ShareOfDay(CommanderTable table, MineSite site) => IsNear(table, site) ? 1f : TravelTiers.ShareOfDay(table.Record.TravelLevel, table.Record.Area.DistanceTo(site.Place));

        public override string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            string problem = JobList.ChestProblem(table, settler);
            if (problem != null)
            {
                return problem;
            }

            MineSite site = MineList.Find(settler.MineId);
            if (site == null)
            {
                return settler.MineId == 0L ? "Needs a mine" : MissingMine();
            }

            return Research.TravelProblem(table, table.Record.Area.DistanceTo(site.Place)) ?? DiggingProblem(table, settler, site.Vein);
        }

        public override void AddLoot(CommanderTable table, SettlerRecord settler) => MineList.Find(settler.TripMineId)?.Dig(settler.Carried, settler.TripWork, ToolBox.FindPickaxe(settler));

        /// <summary>A part of each day goes to the way when the mine is far away.</summary>
        public override void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            MineSite site = MineList.Find(settler.MineId);
            float share = site == null ? 1f : ShareOfDay(table, site);
            base.WorkAway(table, settler, workSeconds * share, time);
        }

        protected override ItemDrop.ItemData ToolOf(SettlerRecord settler) => ToolBox.FindPickaxe(settler);

        protected override Vector3 ExitOf(SettlerMind mind)
        {
            MineBuilding near = FindNearMine(mind);
            return near != null ? near.Entrance : FindExit(mind.Table, MineList.Find(mind.Settler.MineId)?.Place);
        }

        /// <summary>A mine near the town must always be reached.</summary>
        protected override bool WalkToExit(SettlerMind mind, Vector3 exit, float dt)
        {
            return FindNearMine(mind) != null ? mind.WalkHomeTo(exit, EntranceDistance, false, dt) : base.WalkToExit(mind, exit, dt);
        }

        protected override TripTimes PlanTrip(SettlerMind mind, float secondsUntilEvening)
        {
            MineSite site = MineList.Find(mind.Settler.MineId);
            if (site == null)
            {
                return default;
            }

            return FindNearMine(mind) != null
                ? TripPlan.Around(secondsUntilEvening, SettlersPlugin.Options.WorkSeconds.Value)
                : TripPlan.ToMine(secondsUntilEvening, ShareOfDay(mind.Table, site));
        }

        /// <summary>After a world is loaded, it takes a moment to find all mines.</summary>
        private static string MissingMine() => MineList.IsComplete ? "The mine is gone" : "Looking for the mine";

        private static string DiggingProblem(CommanderTable table, SettlerRecord settler, Vein vein)
        {
            ItemDrop.ItemData pickaxe = ToolBox.FindPickaxe(settler);
            if (pickaxe == null)
            {
                return "Needs a pickaxe in a tool slot";
            }

            if (vein == null)
            {
                return null;
            }

            bool isTooHard = vein.Kind.PickaxeTier > pickaxe.m_shared.m_toolTier;
            return Research.LevelProblem(table, SettlerJob.Miner, vein.Kind.Level) ?? (isTooHard ? $"Needs a better pickaxe for the {vein.Kind.Title.ToLowerInvariant()}" : null);
        }

        /// <returns>The mine when it is close to the town and loaded, or null.</returns>
        private static MineBuilding FindNearMine(SettlerMind mind)
        {
            MineSite site = MineList.Find(mind.Settler.MineId);
            return site != null && IsNear(mind.Table, site) ? MineBuilding.Find(site.Id) : null;
        }
    }
}
