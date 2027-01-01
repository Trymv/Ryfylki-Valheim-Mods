using System.Linq;
using RyfylkiSettlers.City;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>What a settler does in their own house: sleep in the bed, or sit on a chair when there is one.</summary>
    internal sealed class HomeLife
    {
        private const float BedDistance = 2f;
        private const float ChairDistance = 1.8f;
        private const float FarthestChair = 10f;
        private const float HighestChair = 2.5f;
        private const float SecondsBetweenChairSearches = 5f;

        private Chair _chair;
        private float _nextSearch;
        private bool _isHome;

        /// <summary>Call this when the settler does something outside the house.</summary>
        public void Leave(SettlerMind mind)
        {
            _isHome = false;
            mind.Body.GetUp();
        }

        public void Sleep(SettlerMind mind, Bed bed, float dt)
        {
            mind.Body.HoldTool(null);
            if (mind.Body.IsAsleep)
            {
                mind.Body.Status = "Sleeping";
                return;
            }

            mind.Body.GetUp();
            mind.Body.Status = "Going to bed";
            if (mind.WalkHomeTo(bed.m_spawnPoint.position, BedDistance, false, dt))
            {
                mind.Body.LieDown(bed);
            }
        }

        /// <param name="status">What to show when the settler is there.</param>
        public void StayUp(SettlerMind mind, Bed bed, string status, bool run, float dt)
        {
            mind.Body.HoldTool(null);
            if (mind.Body.IsAsleep || !mind.Body.IsResting)
            {
                // Also when the chair was removed while somebody sat on it.
                mind.Body.GetUp();
            }

            if (mind.Body.IsResting)
            {
                mind.Body.Status = status;
                return;
            }

            FindChair(mind, bed);
            if (_chair != null)
            {
                mind.Body.Status = "Going home";
                if (mind.WalkHomeTo(_chair.m_attachPoint.position, ChairDistance, run, dt))
                {
                    mind.Body.SitDown(_chair);
                }
            }
            else
            {
                StandAtBed(mind, bed, status, run, dt);
            }
        }

        private void StandAtBed(SettlerMind mind, Bed bed, string status, bool run, float dt)
        {
            _isHome = _isHome || mind.WalkHomeTo(bed.m_spawnPoint.position, BedDistance, run, dt);
            mind.Body.Status = _isHome ? status : "Going home";
            if (_isHome)
            {
                mind.StandAround(dt);
            }
        }

        private void FindChair(SettlerMind mind, Bed bed)
        {
            if (_chair != null && !IsFree(_chair, mind.Body))
            {
                _chair = null;
            }

            if (Time.time >= _nextSearch)
            {
                _nextSearch = Time.time + SecondsBetweenChairSearches;
                _chair = mind.Table.Objects.Chairs
                    .Where(chair => IsInSameHouse(chair, bed, mind.Table) && IsFree(chair, mind.Body))
                    .OrderBy(chair => Vector3.Distance(chair.m_attachPoint.position, bed.transform.position))
                    .FirstOrDefault();
            }
        }

        /// <param name="body">Who asks. Null for nobody.</param>
        public static bool IsFree(Chair chair, SettlerBody body) => !chair.IsInUse() && SettlerBody.All.All(other => other == body || !other.IsSittingOn(chair));

        /// <summary>The game does not know houses. A chair belongs to one when the bed is the nearest bed, or nothing stands between them.</summary>
        private static bool IsInSameHouse(Chair chair, Bed bed, CommanderTable table)
        {
            Vector3 seat = chair.m_attachPoint.position;
            Vector3 place = bed.transform.position;
            if (Utils.DistanceXZ(seat, place) > FarthestChair || Mathf.Abs(seat.y - place.y) > HighestChair)
            {
                return false;
            }

            Bed nearest = table.Objects.Beds.OrderBy(other => Vector3.Distance(other.transform.position, seat)).First();
            return nearest == bed || !Physics.Linecast(seat + Vector3.up * 1.2f, place + Vector3.up * 1.5f, LayerMask.GetMask("piece"));
        }
    }
}
