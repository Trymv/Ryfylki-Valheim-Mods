using RyfylkiSettlers.People;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Thralls walk around in the town until a player takes them along.</summary>
    internal sealed class ThrallJob : IJob
    {
        /// <summary>In metres outside the town.</summary>
        private const float Margin = 5f;

        private readonly FreeTime _inTown = new FreeTime("Waiting for orders");

        /// <summary>Until the thrall is at the table. Otherwise they would turn around at the edge of the town, on the wrong side of its wall.</summary>
        private bool _isGoingBack;

        public bool WorksAtNight => false;

        public bool CanFight(SettlerMind mind) => false;

        public string Problem(SettlerMind mind) => null;

        public bool WaitsAtHome(SettlerMind mind) => false;

        public void Update(SettlerMind mind, float dt)
        {
            _isGoingBack = _isGoingBack || !mind.Table.Record.Area.Contains(mind.transform.position, Margin);
            if (!_isGoingBack)
            {
                _inTown.Update(mind, dt);
                return;
            }

            mind.LeaveHome();
            mind.HoldTorch();
            mind.Body.Status = "Going back to town";
            _isGoingBack = !mind.WalkHomeTo(mind.Table.transform.position, 3f, false, dt);
        }

        public bool FinishDay(SettlerMind mind, float dt) => _inTown.FinishDay(mind, dt);
    }
}
