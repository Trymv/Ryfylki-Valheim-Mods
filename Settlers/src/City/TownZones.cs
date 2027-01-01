using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>
    /// Which squares of the world stay loaded because a player is near a town. Normally the game only lets things live within
    /// about 100 m of a player, and settlers at the other end of a large town would stand still or disappear.
    /// </summary>
    internal static class TownZones
    {
        private const float SecondsBetweenScans = 30f;
        private const float SecondsBetweenLooks = 1f;

        private static readonly HashSet<Vector2s> s_none = new HashSet<Vector2s>();
        private static readonly List<ZDO> s_found = new List<ZDO>();

        /// <summary>For each square that somebody was in since the last look.</summary>
        private static readonly Dictionary<Vector2s, HashSet<Vector2s>> s_around = new Dictionary<Vector2s, HashSet<Vector2s>>();
        private static readonly Dictionary<ZDOID, KnownTown> s_towns = new Dictionary<ZDOID, KnownTown>();
        private static ZDOMan s_world;
        private static int s_scanIndex;
        private static float s_nextScan;
        private static float s_nextLook;

        /// <param name="center">The square that a player is in.</param>
        /// <returns>All squares of the towns near it. Empty far from every town.</returns>
        public static HashSet<Vector2s> Around(Vector2s center)
        {
            if (s_towns.Count == 0)
            {
                return s_none;
            }

            if (!s_around.TryGetValue(center, out HashSet<Vector2s> zones))
            {
                zones = new HashSet<Vector2s>(s_towns.Values.Where(town => ZoneMath.IsNear(town.Area, center.x, center.y)).SelectMany(town => town.Zones));
                s_around[center] = zones;
            }

            return zones;
        }

        public static void Update()
        {
            ForgetOldWorld();
            if (s_world == null)
            {
                return;
            }

            if (!SettlersPlugin.Options.IsWholeTownLoaded.Value)
            {
                s_towns.Clear();
                s_around.Clear();
                s_nextScan = 0f;
                return;
            }

            Scan();
            if (Time.time >= s_nextLook)
            {
                s_nextLook = Time.time + SecondsBetweenLooks;
                LookAtTowns();
            }
        }

        /// <summary>A part of the world in each frame, because a world has hundreds of thousands of objects.</summary>
        private static void Scan()
        {
            if (Time.time >= s_nextScan && s_world.GetAllZDOsWithPrefabIterative(TablePiece.Name, s_found, ref s_scanIndex))
            {
                s_nextScan = Time.time + SecondsBetweenScans;
                s_scanIndex = 0;
                s_found.Where(table => !s_towns.ContainsKey(table.m_uid)).Select(table => table.m_uid).Distinct().ToList().ForEach(id => s_towns[id] = new KnownTown());
                s_found.Clear();
            }
        }

        private static void LookAtTowns()
        {
            foreach (ZDOID id in s_towns.Keys.ToList())
            {
                ZDO table = s_world.GetZDO(id);
                if (table == null || table.GetPrefab() != TablePiece.Name.GetStableHashCode())
                {
                    s_towns.Remove(id);
                }
                else
                {
                    s_towns[id].Read(table);
                }
            }

            s_around.Clear();
        }

        private static void ForgetOldWorld()
        {
            if (s_world != ZDOMan.instance)
            {
                s_world = ZDOMan.instance;
                s_found.Clear();
                s_towns.Clear();
                s_around.Clear();
                s_scanIndex = 0;
                s_nextScan = 0f;
                s_nextLook = 0f;
            }
        }

        private sealed class KnownTown
        {
            private uint? _revision;
            private Vector3 _place;

            public AreaRectangle Area { get; private set; }

            public List<Vector2s> Zones { get; private set; } = new List<Vector2s>();

            public void Read(ZDO table)
            {
                if (_revision == table.DataRevision && _place == table.GetPosition())
                {
                    return;
                }

                _revision = table.DataRevision;
                AreaRectangle area = CityRecord.ReadArea(table.GetByteArray(CommanderTable.CityKey));
                if (!area.Equals(Area) || _place != table.GetPosition())
                {
                    _place = table.GetPosition();
                    Area = area;
                    Zones = ZoneMath.ZonesOf(area, _place).Select(zone => new Vector2s(zone.X, zone.Y)).ToList();
                }
            }
        }
    }
}
