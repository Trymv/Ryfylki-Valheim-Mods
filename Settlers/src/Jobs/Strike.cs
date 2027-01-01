using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Settlers without a bed or food walk through the town with a sign that shows what is missing.</summary>
    internal sealed class Strike
    {
        /// <summary>Nobody goes on strike because the town is still loading, or because a player looks into the chest.</summary>
        private const float Patience = 10f;

        private readonly TownWalk _walk = new TownWalk();
        private float? _missingSince;
        private bool _hasDelivered;

        /// <summary>Those who do not work do not eat either, but they still want to sleep.</summary>
        public static StrikeReason ReasonOf(CommanderTable table, SettlerRecord settler)
        {
            if (table.Objects.FindBed(settler.BedId) == null)
            {
                return StrikeReason.Bed;
            }

            bool isStarving = !settler.IsOffDuty && FoodStore.IsHungry(settler) && !FoodStore.HasFood(table, settler);
            return isStarving ? StrikeReason.Food : StrikeReason.None;
        }

        /// <returns>False when nothing is missing, or only for a moment.</returns>
        public bool TryUpdate(SettlerMind mind, float dt)
        {
            StrikeReason reason = ReasonOf(mind.Table, mind.Settler);
            if (reason == StrikeReason.None)
            {
                _missingSince = null;
                End(mind);
                return false;
            }

            _missingSince = _missingSince ?? Time.time;
            if (Time.time - _missingSince.Value < Patience)
            {
                return false;
            }

            // They may carry the food that everybody waits for.
            _hasDelivered = _hasDelivered || Delivery.BringHome(mind, dt);
            if (_hasDelivered)
            {
                Demonstrate(mind, reason, dt);
            }

            return true;
        }

        /// <summary>Also for a break, such as a fight. Can be called at any time.</summary>
        public void End(SettlerMind mind)
        {
            _hasDelivered = false;
            mind.Body.PutSignDown();
        }

        private void Demonstrate(SettlerMind mind, StrikeReason reason, float dt)
        {
            mind.LeaveHome();
            mind.Body.Goal = null;
            mind.Body.HoldSign(reason);
            mind.Body.Status = reason == StrikeReason.Bed ? "On strike: needs a bed" : "On strike: hungry, and there is no food";
            _walk.Update(mind, dt);
        }
    }
}
