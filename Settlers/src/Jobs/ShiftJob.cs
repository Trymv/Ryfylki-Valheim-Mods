using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Work in or near the town: one errand after the other, then bringing everything home, and a rest.</summary>
    internal abstract class ShiftJob : IJob, IAbsentJob
    {
        private const float SecondsBetweenLooks = 20f;

        private Step _step = Step.Work;
        private Errand _errand;
        private bool _isShiftStarted;
        private bool _isTired;
        private float _breakTime;
        private float _restUntil;

        private enum Step
        {
            Work,
            BringHome,
            Rest,
        }

        public bool WorksAtNight => false;

        /// <summary>Why there is nothing to do. Set it when no errand is found.</summary>
        protected string IdleReason { get; set; }

        /// <summary>Whether the settler rests at home after some time, also when there is more to do.</summary>
        protected virtual bool TakesBreaks => true;

        public bool CanFight(SettlerMind mind) => false;

        public bool WaitsAtHome(SettlerMind mind) => false;

        public string Problem(SettlerMind mind) => JobList.CommonProblem(mind.Table, mind.Settler) ?? JobProblem(mind.Table, mind.Settler);

        public abstract string JobProblem(CommanderTable table, SettlerRecord settler);

        public abstract void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time);

        public bool FinishDay(SettlerMind mind, float dt)
        {
            _isShiftStarted = false;
            DropErrand(mind);
            _step = Step.Work;
            return Deliver(mind, dt);
        }

        public void Update(SettlerMind mind, float dt)
        {
            if (_step != Step.Rest)
            {
                mind.LeaveHome();
            }

            switch (_step)
            {
                case Step.BringHome:
                    BringHome(mind, dt);
                    break;
                case Step.Rest:
                    Rest(mind, dt);
                    break;
                default:
                    Work(mind, dt);
                    break;
            }
        }

        /// <returns>What to do now, or null when there is nothing.</returns>
        protected abstract Errand FindErrand(SettlerMind mind);

        /// <summary>Whether what the settler carries goes to the chest before the next errand.</summary>
        protected virtual bool MustDeliver(SettlerMind mind) => false;

        /// <returns>True when it is done.</returns>
        protected virtual bool Deliver(SettlerMind mind, float dt) => Delivery.BringHome(mind, dt);

        private void DropErrand(SettlerMind mind)
        {
            _errand = null;
            mind.Body.Goal = null;
        }

        private void Work(SettlerMind mind, float dt)
        {
            if (!_isShiftStarted)
            {
                _isShiftStarted = true;
                _breakTime = Time.time + SettlersPlugin.Options.WorkSeconds.Value;
            }

            if (_errand != null)
            {
                if (_errand.Update(mind, dt) != ErrandState.Running)
                {
                    DropErrand(mind);
                }

                return;
            }

            _isTired = TakesBreaks && Time.time >= _breakTime;
            if (!_isTired && !MustDeliver(mind))
            {
                IdleReason = null;
                _errand = FindErrand(mind);
            }

            if (_errand == null)
            {
                _step = Step.BringHome;
            }
        }

        private void BringHome(SettlerMind mind, float dt)
        {
            if (Deliver(mind, dt))
            {
                _restUntil = Time.time + SecondsToRest(mind);
                _step = Step.Rest;
            }
        }

        private float SecondsToRest(SettlerMind mind)
        {
            if (_isTired)
            {
                return WorkMath.RestSeconds(SettlersPlugin.Options.RestSeconds.Value, mind.Efficiency);
            }

            return IdleReason == null ? 0f : SecondsBetweenLooks;
        }

        private void Rest(SettlerMind mind, float dt)
        {
            float secondsLeft = _restUntil - Time.time;
            if (secondsLeft > 0f)
            {
                mind.StayHome(_isTired ? $"Resting for {Mathf.CeilToInt(secondsLeft)} s" : IdleReason, dt);
                return;
            }

            _isShiftStarted = _isShiftStarted && !_isTired;
            _step = Step.Work;
        }
    }
}
