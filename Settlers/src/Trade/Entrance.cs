using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Trade
{
    /// <summary>A gate that a player marked, or a place on the border of a town without gates, and the way out from there.</summary>
    internal sealed class Entrance
    {
        private const int PlacesWithoutGates = 8;

        /// <summary>The merchant appears and disappears about this far outside. Nearer where the land is not loaded or under water.</summary>
        private static readonly float[] s_distances = { 28f, 20f, 13f };

        private readonly AreaRectangle _town;

        private Entrance(AreaRectangle town, Vector3 gate)
        {
            _town = town;
            Gate = gate;
            DirectionOut = RaidRules.DirectionOut(town, gate);
        }

        public Vector3 Gate { get; }

        public Vector3 DirectionOut { get; }

        /// <summary>Where the town ends. A gate can be some metres inside.</summary>
        public Vector3 Border
        {
            get
            {
                const float step = 2f;
                Vector3 place = Gate;
                while (_town.Contains(place))
                {
                    place += DirectionOut * step;
                }

                return place;
            }
        }

        /// <returns>In a random order, so that the merchant does not always take the same gate.</returns>
        public static List<Entrance> Of(CommanderTable table)
        {
            AreaRectangle town = table.Record.Area;
            List<Vector3> gates = table.Record.Gates;
            float turn = Random.value;
            IEnumerable<Vector3> places = gates.Count > 0 ? gates : Enumerable.Range(0, PlacesWithoutGates).Select(i => RaidRules.PointOnBorder(town, Mathf.Repeat(turn + (float)i / PlacesWithoutGates, 1f)));
            return places.OrderBy(_ => Random.value).Select(place => new Entrance(town, place)).ToList();
        }

        /// <returns>False when there is only water, or land that is not loaded.</returns>
        public bool TryFindOutside(out Vector3 place)
        {
            place = Vector3.zero;
            bool isFound = false;
            for (int i = 0; !isFound && i < s_distances.Length; i++)
            {
                place = Border + DirectionOut * s_distances[i];
                isFound = ZoneSystem.instance.GetGroundHeight(place, out float height) && height > ZoneSystem.instance.m_waterLevel;
                place.y = height;
            }

            return isFound;
        }
    }
}
