using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Trade;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>Opens doors in front of settlers and closes them again. Doors that a player opened are left alone.</summary>
    internal sealed class DoorKeeper
    {
        private const string UseDoor = "UseDoor";
        private const float SecondsBetweenChecks = 0.2f;
        private const float OpenDistance = 2.5f;

        /// <summary>How many metres of the way of a settler count. They open doors only a moment before they are there.</summary>
        private const float FarthestStep = 2.5f;

        /// <summary>Some doors do not tell how wide they are.</summary>
        private const float NormalHalfWidth = 1f;
        private const float Tolerance = 0.3f;
        private const float DoorwayDistance = 1.5f;
        private const float HighestStep = 2f;
        private const float SmallestSpeed = 0.3f;

        /// <summary>How much of a walk must go across the doorway, so doors stay closed when somebody walks past along the wall.</summary>
        private const float SmallestCrossing = 0.35f;

        private readonly CommanderTable _table;
        private readonly HashSet<Door> _opened = new HashSet<Door>();
        private readonly Dictionary<Door, Doorway> _doorways = new Dictionary<Door, Doorway>();
        private float _wait;

        public DoorKeeper(CommanderTable table)
        {
            _table = table;
        }

        public void Update(float seconds)
        {
            _wait -= seconds;
            if (_wait > 0f)
            {
                return;
            }

            _wait = SecondsBetweenChecks;
            Kills.Update();
            _opened.RemoveWhere(door => door == null);
            _doorways.Keys.Where(door => door == null).ToList().ForEach(door => _doorways.Remove(door));
            List<SettlerBody> settlers = SettlerBody.All.Where(body => !body.IsAsleep).ToList();
            settlers.ForEach(settler => _table.Objects.Torches.ToList().ForEach(settler.WalkThrough));
            foreach (Door door in _table.Objects.Doors)
            {
                Check(door, settlers);
            }
        }

        /// <summary>Early, because the cart is long and a gate is slow.</summary>
        private bool IsMerchantAt(Door door)
        {
            const float distance = 3.5f;
            MerchantStand merchant = MerchantStand.Of(_table);
            return merchant != null && merchant.IsWalking
                && merchant.PlacesOnGround.Any(place => Mathf.Abs(place.y - door.transform.position.y) < HighestStep && Utils.DistanceXZ(place, door.transform.position) < distance)
                && Mathf.Abs(Vector3.Dot(merchant.transform.forward, door.transform.forward)) > SmallestCrossing;
        }

        public static bool IsOpen(Door door)
        {
            ZNetView view = door.GetComponent<ZNetView>();
            return view != null && view.IsValid() && view.GetZDO().GetInt(ZDOVars.s_state) != 0;
        }

        private static bool IsNear(Door door, SettlerBody settler, float distance)
        {
            Vector3 offset = settler.transform.position - door.transform.position;
            return Mathf.Abs(offset.y) < HighestStep && new Vector2(offset.x, offset.z).magnitude < distance;
        }

        /// <summary>Whether the way of the settler leads through the door, and not only past it.</summary>
        private bool IsGoingThrough(Door door, SettlerBody settler)
        {
            SettlerMind mind = settler.IsOwner() ? settler.GetComponent<SettlerMind>() : null;
            if (mind == null)
            {
                // Another computer moves this settler, and their way is not known here.
                return IsWalkingTowards(door, settler);
            }

            return IsNear(door, settler, OpenDistance) && settler.GetVelocity().magnitude > SmallestSpeed && DoorwayOf(door).IsCrossedBy(mind.WayAhead, FarthestStep);
        }

        private Doorway DoorwayOf(Door door)
        {
            if (!_doorways.TryGetValue(door, out Doorway doorway))
            {
                List<Transform> corners = new List<Transform>();
                door.GetComponentInParent<Piece>()?.GetSnapPoints(corners);
                float halfWidth = corners.Select(corner => Mathf.Abs(Vector3.Dot(corner.position - door.transform.position, door.transform.right))).DefaultIfEmpty(NormalHalfWidth).Max();
                doorway = new Doorway(door.transform.position, door.transform.right, door.transform.forward, Mathf.Max(halfWidth, NormalHalfWidth) + Tolerance);
                _doorways[door] = doorway;
            }

            return doorway;
        }

        private static bool IsWalkingTowards(Door door, SettlerBody settler)
        {
            Vector3 velocity = settler.GetVelocity();
            Vector3 way = door.transform.position - settler.transform.position;
            velocity.y = 0f;
            way.y = 0f;
            return IsNear(door, settler, OpenDistance)
                && velocity.magnitude > SmallestSpeed
                && Vector3.Dot(velocity.normalized, way.normalized) > 0f
                && Mathf.Abs(Vector3.Dot(velocity.normalized, door.transform.forward)) > SmallestCrossing;
        }

        /// <summary>Somebody who stands still beside an open door, such as a guard at a gate, does not keep it open.</summary>
        private bool IsInUse(Door door, List<SettlerBody> settlers)
        {
            bool isSettlerPassing = settlers.Exists(settler => IsGoingThrough(door, settler) || (IsNear(door, settler, DoorwayDistance) && settler.GetVelocity().magnitude > SmallestSpeed));
            return isSettlerPassing || Player.IsPlayerInRange(door.transform.position, DoorwayDistance);
        }

        private void Check(Door door, List<SettlerBody> settlers)
        {
            settlers.ForEach(settler => settler.WalkThrough(door));
            SettlerBody user = settlers.Find(settler => IsGoingThrough(door, settler));
            bool isMerchantThere = IsMerchantAt(door);
            if ((user != null || isMerchantThere) && !IsOpen(door))
            {
                _opened.Add(door);
                Use(door, user != null ? user.transform.position : MerchantStand.Of(_table).PlacesOnGround[0]);
            }
            else if (user == null && !isMerchantThere && _opened.Contains(door) && !IsInUse(door, settlers))
            {
                _opened.Remove(door);
                if (IsOpen(door))
                {
                    Use(door, null);
                }
            }
        }

        /// <param name="user">Where they stand. The door opens away from there, as it does for a player.</param>
        private static void Use(Door door, Vector3? user)
        {
            bool isForward = user.HasValue && Vector3.Dot(door.transform.forward, (user.Value - door.transform.position).normalized) < 0f;
            door.GetComponent<ZNetView>().InvokeRPC(UseDoor, isForward);
        }
    }
}
