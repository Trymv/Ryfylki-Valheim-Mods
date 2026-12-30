using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>A thrall who is out with the player of this computer, and what they were told to do.</summary>
    internal sealed class Companion
    {
        /// <summary>In metres. Close enough to step from the boat to the shore.</summary>
        private const float NearPlayer = 25f;

        public Companion(long tableId, long settlerId)
        {
            TableId = tableId;
            SettlerId = settlerId;
            Life = new ThrallLife(this);
            Ride = new BoatRide(this);
        }

        public long TableId { get; }

        public long SettlerId { get; }

        public ThrallLife Life { get; }

        public BoatRide Ride { get; }

        public ThrallOrder Order { get; private set; } = ThrallOrder.Defensive;

        /// <summary>Waits at a place in place of following.</summary>
        public bool IsStaying => Order == ThrallOrder.Stay;

        public Vector3 StayPlace { get; private set; }

        /// <summary>Otherwise the thrall only watches.</summary>
        public bool MayFight => Order != ThrallOrder.Passive;

        /// <summary>The cart to pull, also while the thrall let it go for a fight. Null for none.</summary>
        public Vagon Cart { get; set; }

        /// <summary>Where the thrall sits, or is on the way to. Null for none, and also when the boat was destroyed.</summary>
        public Ship Boat { get; private set; }

        /// <summary>From 0 to 1. The body is made again on the other side of a portal.</summary>
        public float HealthShare { get; set; } = 1f;

        /// <summary>Goes through the portal with the player.</summary>
        public bool ComesAlong { get; set; }

        /// <summary>Null while it is not in the world.</summary>
        public SettlerBody Body => SettlerBody.Of(SettlerId);

        public ITown Town => Cities.FindTown(TableId);

        public SettlerRecord Settler => Town?.Record.Find(SettlerId);

        public void Stay(Vector3 place)
        {
            Order = ThrallOrder.Stay;
            StayPlace = place;
        }

        /// <summary>One who waits defends the player again. Others go on as before.</summary>
        public void Follow() => Order = IsStaying ? ThrallOrder.Defensive : Order;

        public void Board(Ship boat)
        {
            CartPulling.Forget(this);
            Boat = boat;
        }

        /// <summary>Follows the player again, also when told to stay before, as that place can be far away now.</summary>
        public void LeaveBoat()
        {
            Boat = null;
            Follow();
            Player player = Player.m_localPlayer;
            if (Body != null && Body.IsResting)
            {
                Body.GetUp();
                bool isPlayerNear = Vector3.Distance(Body.transform.position, player.transform.position) < NearPlayer;
                if (isPlayerNear && ThrallLife.IsOnSafeGround(player))
                {
                    Body.PutAt(Companions.PlaceBeside(player));
                }
            }
        }

        public void Obey(ThrallOrder order)
        {
            if (order != ThrallOrder.Stay)
            {
                Order = order;
            }
            else if (Body != null)
            {
                Stay(Body.transform.position);
            }
        }
    }
}
