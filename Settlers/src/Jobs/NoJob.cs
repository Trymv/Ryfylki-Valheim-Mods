using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Settlers without a job pay a tax in the morning. The rest of the day they are in the town or at home.</summary>
    internal sealed class NoJob : IJob, IAbsentJob
    {
        private const string Reason = "No job";
        private const float ShortestStay = 90f;
        private const float LongestStay = 240f;

        private readonly FreeTime _outside = new FreeTime(Reason);
        private const float ChestDistance = 2f;
        private const float SecondsBetweenTries = 60f;
        private const string PutInAnimation = "interact";

        private bool _isAtHome = Random.value < 0.5f;
        private float _until;
        private float _nextTry;

        public bool WorksAtNight => false;

        public bool CanFight(SettlerMind mind) => false;

        public string Problem(SettlerMind mind) => mind.Table.Objects.FindBed(mind.Settler.BedId) == null ? "Needs a bed" : null;

        public bool WaitsAtHome(SettlerMind mind) => false;

        public string JobProblem(CommanderTable table, SettlerRecord settler) => Tax.ChestProblem(table);

        public void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time) => Tax.PayFor(table, settler, time);

        public void Update(SettlerMind mind, float dt)
        {
            if (Time.time >= _nextTry && Tax.IsDue(mind.Table, mind.Settler))
            {
                BringTax(mind, dt);
                return;
            }

            if (Time.time >= _until)
            {
                _isAtHome = !_isAtHome;
                _until = Time.time + Random.Range(ShortestStay, LongestStay);
            }

            // What is left from the last job goes to the chest first.
            if (_isAtHome && mind.Settler.Carried.Count == 0)
            {
                mind.StayHome($"{Reason}: at home", dt);
            }
            else
            {
                _outside.Update(mind, dt);
            }
        }

        private void BringTax(SettlerMind mind, float dt)
        {
            Container chest = mind.Table.Objects.FindChest(mind.Table.Record.FoodChestId);
            mind.LeaveHome();
            mind.HoldTorch();
            mind.Body.Status = "Bringing the tax to the shared chest";
            if (mind.WalkHomeTo(chest.transform.position, ChestDistance, false, dt) && ChestAccess.TryUse(chest))
            {
                mind.Body.PlayAnimation(PutInAnimation);
                bool isPaid = Tax.TryPay(mind.Table, mind.Settler, chest);
                _nextTry = isPaid ? 0f : Time.time + SecondsBetweenTries;
            }
        }

        public bool FinishDay(SettlerMind mind, float dt) => _outside.FinishDay(mind, dt);
    }
}
