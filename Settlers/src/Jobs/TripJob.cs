using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Walks out of the town, is gone for a while, brings home what was found, and rests.</summary>
    internal abstract class TripJob : IJob, ITripJob, IAbsentJob
    {
        private const float DistanceOutside = 12f;
        private const float ArrivalDistance = 3f;
        private const float WaterLevel = 30.5f;
        private const int Directions = 12;

        private Step _step = Step.Start;
        private float _restUntil;
        private Vector3 _exit;

        private enum Step
        {
            Start,
            BringHome,
            Rest,
            WalkOut,
        }

        public bool WorksAtNight => false;

        public bool CanFight(SettlerMind mind) => false;

        public bool WaitsAtHome(SettlerMind mind) => false;

        public string Problem(SettlerMind mind) => JobList.CommonProblem(mind.Table, mind.Settler) ?? JobProblem(mind.Table, mind.Settler);

        public abstract string JobProblem(CommanderTable table, SettlerRecord settler);

        /// <summary>As one long trip.</summary>
        public virtual void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            settler.TripMineId = settler.MineId;
            settler.TripWork = workSeconds;
            AddLoot(table, settler);
        }

        public abstract void AddLoot(CommanderTable table, SettlerRecord settler);

        public bool FinishDay(SettlerMind mind, float dt)
        {
            _step = Step.Start;
            return Delivery.BringHome(mind, dt);
        }

        public void Update(SettlerMind mind, float dt)
        {
            switch (_step)
            {
                case Step.BringHome:
                    BringHome(mind, dt);
                    break;
                case Step.Rest:
                    Rest(mind, dt);
                    break;
                case Step.WalkOut:
                    WalkOut(mind, dt);
                    break;
                default:
                    Begin(mind, dt);
                    break;
            }
        }

        protected abstract string LeaveStatus { get; }

        /// <summary>For the hands on the way out. Can be null.</summary>
        protected abstract ItemDrop.ItemData ToolOf(SettlerRecord settler);

        protected abstract TripTimes PlanTrip(SettlerMind mind, float secondsUntilEvening);

        /// <summary>Where the settler disappears.</summary>
        protected virtual Vector3 ExitOf(SettlerMind mind) => FindExit(mind.Table, null);

        /// <returns>True when the settler is there, or as near as possible.</returns>
        protected virtual bool WalkToExit(SettlerMind mind, Vector3 exit, float dt) => mind.WalkTo(exit, ArrivalDistance, false, dt) != WalkResult.Walking;

        private void Begin(SettlerMind mind, float dt)
        {
            if (mind.Settler.Carried.Count > 0)
            {
                // Just came back from a trip.
                _step = Step.BringHome;
                return;
            }

            if (!PlanNow(mind).IsPossible)
            {
                mind.StayHome("Too late to leave today", dt);
                return;
            }

            _exit = ExitOf(mind);
            _step = Step.WalkOut;
        }

        private void BringHome(SettlerMind mind, float dt)
        {
            mind.LeaveHome();
            if (Delivery.BringHome(mind, dt))
            {
                _restUntil = Time.time + WorkMath.RestSeconds(SettlersPlugin.Options.RestSeconds.Value, mind.Efficiency);
                _step = Step.Rest;
            }
        }

        private void Rest(SettlerMind mind, float dt)
        {
            float secondsLeft = _restUntil - Time.time;
            if (secondsLeft > 0f)
            {
                mind.StayHome($"Resting for {Mathf.CeilToInt(secondsLeft)} s", dt);
            }
            else
            {
                _step = Step.Start;
            }
        }

        private void WalkOut(SettlerMind mind, float dt)
        {
            mind.LeaveHome();
            mind.Body.HoldTool(ToolOf(mind.Settler));
            mind.Body.Status = LeaveStatus;
            if (!WalkToExit(mind, _exit, dt))
            {
                return;
            }

            // Also when there is no way out. The settler then leaves from here.
            TripTimes times = PlanNow(mind);
            _step = Step.Start;
            if (times.IsPossible)
            {
                Trips.Start(mind, times);
            }
        }

        private TripTimes PlanNow(SettlerMind mind) => PlanTrip(mind, TripPlan.SecondsUntilEvening(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec));

        /// <param name="destination">Where the settler goes, or null for any direction.</param>
        protected static Vector3 FindExit(CommanderTable table, Vector3? destination)
        {
            Vector3 middle = table.Record.Area.Center;
            float start = Random.Range(0f, 360f);
            if (destination.HasValue)
            {
                Vector3 towards = destination.Value - middle;
                start = Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg;
            }

            Vector3 exit = PointOutside(table, start);
            for (int i = 1; i < Directions && exit.y < WaterLevel; i++)
            {
                exit = PointOutside(table, start + i * 360f / Directions);
            }

            return exit;
        }

        private static Vector3 PointOutside(CommanderTable table, float degrees)
        {
            Vector3 direction = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
            Vector3 point = table.Record.Area.Center;
            while (table.Record.Area.Contains(point))
            {
                point += direction;
            }

            point += direction * DistanceOutside;
            point.y = ZoneSystem.instance.GetGroundHeight(point);
            return point;
        }
    }
}
