using RyfylkiSettlers.Jobs;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>The way of one settler out of a town that moves.</summary>
    internal sealed class Departure
    {
        private const float ArrivalDistance = 3f;

        private readonly Vector3 _exit;

        public Departure(SettlerMind mind)
        {
            _exit = TripJob.FindExit(mind.Table, null);
            mind.Body.StandUp();
            mind.Body.HoldTool(null);
            mind.Combat.PutWeaponsAway(mind);
            mind.Stop();
        }

        /// <summary>At the end the body is gone. Also where the way ends, when there is no way out.</summary>
        public void Update(SettlerMind mind, float dt)
        {
            mind.Body.Status = "Leaving the town";
            if (!mind.Settler.IsPacked && mind.WalkTo(_exit, ArrivalDistance, false, dt, true) != WalkResult.Walking)
            {
                mind.Settler.IsPacked = true;
                mind.Table.Save();
                mind.Body.Leave();
            }
        }
    }
}
