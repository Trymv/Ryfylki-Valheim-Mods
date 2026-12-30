using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Trade
{
    /// <summary>
    /// Looks for a place and a way for the merchant, a little at a time, because the game first needs some seconds to find out
    /// where a cart can go.
    /// </summary>
    internal sealed class MerchantPlanner
    {
        private const float SecondsForMaps = 15f;
        private const int WaysAtOnce = 6;

        private readonly CommanderTable _table;
        private List<Entrance> _entrances = new List<Entrance>();
        private List<Vector3> _places = new List<Vector3>();
        private float _startsAt = -1f;
        private float _lastAsked;
        private int _next;

        public MerchantPlanner(CommanderTable table) => _table = table;

        /// <summary>By the command, so the merchant does not wait for the day.</summary>
        public bool IsCalled { get; private set; }

        public void Call()
        {
            IsCalled = true;
            Reset();
        }

        /// <summary>For the next search.</summary>
        public void Reset() => _startsAt = -1f;

        /// <summary>Call this again and again until it is done.</summary>
        /// <param name="plan">Null when there is no place at all.</param>
        /// <returns>True when it is done.</returns>
        public bool TryPlanArrival(out MerchantPlan plan)
        {
            plan = null;
            if (!IsReady())
            {
                return false;
            }

            if (_next == 0)
            {
                _places = CartPlace.FindInside(_table);
            }

            int all = _places.Count * _entrances.Count;
            for (int i = 0; plan == null && _next < all && i < WaysAtOnce; i++)
            {
                plan = PlanInside(_places[_next / _entrances.Count], _entrances[_next % _entrances.Count]);
                _next++;
            }

            if (plan == null && _next < all)
            {
                return false;
            }

            plan = plan ?? _entrances.Select(PlanOutside).FirstOrDefault(found => found != null);
            IsCalled = IsCalled && plan == null;
            Reset();
            return true;
        }

        /// <param name="way">Null when there is none.</param>
        /// <returns>True when it is done.</returns>
        public bool TryPlanLeaving(Vector3 place, out List<Vector3> way)
        {
            way = null;
            if (!IsReady())
            {
                return false;
            }

            bool isOutside = !_table.Record.Area.Contains(place);
            way = _entrances.OrderBy(entrance => Utils.DistanceXZ(entrance.Gate, place)).Select(entrance => FindWayOut(place, entrance, isOutside)).FirstOrDefault(found => found != null);
            Reset();
            return true;
        }

        private bool IsReady()
        {
            // Nobody asked for a while, such as when the night came, and the game forgot its maps.
            bool isOld = Time.time - _lastAsked > SecondsForMaps;
            _lastAsked = Time.time;
            if (_startsAt < 0f || isOld)
            {
                _startsAt = Time.time + SecondsForMaps;
                _next = 0;
                _entrances = Entrance.Of(_table);
            }

            CartWays.AskForMaps(_table.Record.Area);
            return Time.time >= _startsAt;
        }

        private static MerchantPlan PlanInside(Vector3 place, Entrance entrance)
        {
            List<Vector3> way = entrance.TryFindOutside(out Vector3 outside) ? CartWays.Find(outside, entrance, place) : null;
            return way == null ? null : StandAtEnd(way);
        }

        /// <summary>The cart stops in the direction that it came from, so there must be room in that direction.</summary>
        private static MerchantPlan StandAtEnd(List<Vector3> points)
        {
            WalkedWay way = new WalkedWay(points);
            if (way.IsEmpty)
            {
                return null;
            }

            Vector3 place = points[points.Count - 1];
            float yaw = Quaternion.LookRotation(way.LastDirection).eulerAngles.y;
            return CartPlace.IsFree(ref place, yaw) ? new MerchantPlan(place, yaw, points) : null;
        }

        private MerchantPlan PlanOutside(Entrance entrance)
        {
            if (!CartPlace.TryFindOutside(_table, entrance, out Vector3 place, out float yaw))
            {
                return null;
            }

            // Without a way, the merchant simply stands there.
            List<Vector3> way = entrance.TryFindOutside(out Vector3 start) ? CartWays.FindDirect(start, place) : null;
            return (way == null ? null : StandAtEnd(way)) ?? new MerchantPlan(place, yaw, new List<Vector3>());
        }

        private static List<Vector3> FindWayOut(Vector3 place, Entrance entrance, bool isOutside)
        {
            if (!entrance.TryFindOutside(out Vector3 outside))
            {
                return null;
            }

            List<Vector3> way = isOutside ? CartWays.FindDirect(place, outside) : CartWays.Find(place, entrance, outside);
            way?.Insert(0, place);
            return way == null || new WalkedWay(way).IsEmpty ? null : way;
        }
    }

    /// <summary>Where the merchant will stand, and the way there. The way is empty when there is none.</summary>
    internal sealed class MerchantPlan
    {
        public MerchantPlan(Vector3 place, float yaw, List<Vector3> way)
        {
            Place = place;
            Yaw = yaw;
            Way = way;
        }

        public Vector3 Place { get; }

        public float Yaw { get; }

        public List<Vector3> Way { get; }
    }
}
