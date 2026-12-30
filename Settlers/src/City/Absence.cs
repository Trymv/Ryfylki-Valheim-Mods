using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Mining;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>
    /// The game only runs the places near players. When a town is loaded again, this does the work of the time in between: one
    /// settler after the other, with real food, seeds, bait and ingredients, until something runs out or the chest is full.
    /// </summary>
    internal sealed class Absence
    {
        private const double ShortestAbsence = 60d;
        private const float SecondsBetweenMarks = 15f;
        private const double SmallestSliceOfDay = 0.25;
        private const double SmallestReport = 0.25;

        private readonly CommanderTable _table;
        private readonly double _loadedAt = ZNet.instance.GetTimeSeconds();
        private Dictionary<long, Before> _waiting;
        private float _nextMark;
        private double _mostDays;

        public Absence(CommanderTable table) => _table = table;

        /// <summary>Call this each second on the computer that owns the table, the first time before any settler moves.</summary>
        public void Update()
        {
            _waiting = _waiting ?? FindWaiting();
            SettlerRecord settler = _table.Record.Settlers.FirstOrDefault(known => _waiting.ContainsKey(known.Id) && !known.IsAway && IsLoaded(known));
            if (settler != null)
            {
                CatchUp(settler, _waiting[settler.Id]);
                _waiting.Remove(settler.Id);
                _table.Save();
            }
            else if (_mostDays > SmallestReport && !_table.Record.Settlers.Any(known => _waiting.ContainsKey(known.Id)))
            {
                Report();
            }

            if (Time.time >= _nextMark)
            {
                _nextMark = Time.time + SecondsBetweenMarks;
                MarkOthers();
            }
        }

        private static double DayLength => EnvMan.instance.m_dayLengthSec;

        /// <summary>
        /// As they were when the town was loaded. Until it is their turn they already walk around, eat and work, and that must not
        /// change what happened before.
        /// </summary>
        private Dictionary<long, Before> FindWaiting()
        {
            if (!SettlersPlugin.Options.DoesWorkWhileAway.Value)
            {
                return new Dictionary<long, Before>();
            }

            return _table.Record.Settlers
                .Where(settler => settler.WorkedUntil > 0d)
                .Select(settler => (settler.Id, Before: new Before(Math.Max(settler.WorkedUntil, settler.AwayUntil), settler.FedUntil)))
                .Where(settler => settler.Before.WorkedUntil < _loadedAt - ShortestAbsence)
                .ToDictionary(settler => settler.Id, settler => settler.Before);
        }

        /// <summary>Remembers that the others worked up to now.</summary>
        private void MarkOthers()
        {
            double now = ZNet.instance.GetTimeSeconds();
            _table.Record.Settlers.Where(settler => !_waiting.ContainsKey(settler.Id)).ToList().ForEach(settler => settler.WorkedUntil = Math.Max(settler.WorkedUntil, now));
            _table.Save();
        }

        /// <summary>Whether everything that the settler needs for the work is there again.</summary>
        private bool IsLoaded(SettlerRecord settler)
        {
            bool isMineKnown = settler.Job != SettlerJob.Miner || MineList.IsComplete;
            bool hasWorkArea = settler.Job == SettlerJob.Forester || settler.Job == SettlerJob.Farmer || settler.Job == SettlerJob.Fisherman;
            Container chest = _table.Objects.FindChest(settler.ChestId);
            return isMineKnown
                && (chest == null || !ChestAccess.IsOpen(chest))
                && LoadedPlaces.IsLoaded(_table.Record.Area)
                && (!hasWorkArea || settler.WorkArea.IsEmpty || LoadedPlaces.IsLoaded(settler.WorkArea));
        }

        private void CatchUp(SettlerRecord settler, Before before)
        {
            double start = Math.Max(before.WorkedUntil, _loadedAt - SettlersPlugin.Options.MostDaysAway.Value * DayLength);
            double fedNow = settler.FedUntil;
            settler.FedUntil = before.FedUntil;
            double end = settler.IsAlive && !settler.IsOffDuty ? Work(settler, start) : start;
            settler.FedUntil = Math.Max(settler.FedUntil, fedNow);
            if (settler.Job == SettlerJob.Guard)
            {
                GuardPay.PayUntil(_table, settler, start, end);
            }

            double days = (end - start) / DayLength;
            _mostDays = Math.Max(_mostDays, days);
            settler.WorkedUntil = ZNet.instance.GetTimeSeconds();
            SettlersPlugin.Log.LogInfo($"{settler.Name} ({settler.Job}) worked {days:0.0} of {(_loadedAt - start) / DayLength:0.0} days while nobody was near.");
        }

        /// <returns>Until when the settler could work.</returns>
        private double Work(SettlerRecord settler, double start)
        {
            IAbsentJob job = JobList.Make(settler.Job) as IAbsentJob;
            Bed bed = _table.Objects.FindBed(settler.BedId);
            bool canWork = job != null && JobList.HomeProblem(_table, settler) == null;
            int comfort = canWork ? Homes.ComfortOf(bed) : 1;
            double time = start;
            while (canWork && time < _loadedAt)
            {
                canWork = (!FoodStore.IsHungry(settler, time) || FoodStore.TryEat(_table, settler, time)) && job.JobProblem(_table, settler) == null;
                if (canWork)
                {
                    double next = Math.Min(_loadedAt, time + SliceFor(settler, time));
                    float efficiency = WorkMath.Efficiency(settler.MealValue, comfort, SettlersPlugin.Options.ComfortBonus.Value) * (job is ITripJob ? Research.YieldOf(_table, settler.Job) : 1f);
                    float workSeconds = DayPlan.DaylightSeconds(time, next, DayLength) * TripPlan.ShareOfWork * efficiency;
                    job.WorkAway(_table, settler, workSeconds, new WorkTime(time, next));
                    time = next;
                    canWork = TryDeliver(settler);
                }
            }

            return time;
        }

        /// <summary>Until the next meal, but at most one day at once.</summary>
        private static double SliceFor(SettlerRecord settler, double time) => Math.Max(SmallestSliceOfDay * DayLength, Math.Min(DayLength, settler.FedUntil - time));

        /// <returns>False when there was no room for everything.</returns>
        private bool TryDeliver(SettlerRecord settler)
        {
            Container chest = _table.Objects.FindChest(settler.ChestId);
            if (settler.Carried.Count > 0 && ChestAccess.TryUse(chest))
            {
                ChestAccess.PutIn(chest, settler.Carried);
            }

            // Those without a job may have no chest for what is left from the last one.
            return settler.Carried.Count == 0 || settler.Job == SettlerJob.None;
        }

        private void Report()
        {
            MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, $"{_table.Record.Title}: the settlers did {_mostDays:0.#} days of work while you were away");
            _mostDays = 0d;
        }

        /// <summary>What was true for a settler when the last player left.</summary>
        private sealed class Before
        {
            public Before(double workedUntil, double fedUntil)
            {
                WorkedUntil = workedUntil;
                FedUntil = fedUntil;
            }

            public double WorkedUntil { get; }

            public double FedUntil { get; }
        }
    }
}
