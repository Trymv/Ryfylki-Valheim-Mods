using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>All mines of the world. Guests ask the host for those that are far away, see <see cref="MineNews"/>.</summary>
    internal static class MineList
    {
        private const float SecondsBetweenScans = 15f;

        private static readonly List<ZDO> s_found = new List<ZDO>();
        private static List<MineSite> s_sites = new List<MineSite>();
        private static ZDOMan s_world;
        private static int s_scanIndex;
        private static float s_nextScan;

        /// <summary>False until the whole world was searched once, and until a guest got all mines from the host.</summary>
        public static bool IsComplete { get; private set; }

        public static IEnumerable<MineSite> All => s_sites.Where(site => site.IsValid);

        /// <returns>Null when the mine is gone or not known here.</returns>
        public static MineSite Find(long mineId) => mineId == 0L ? null : All.FirstOrDefault(site => site.Id == mineId);

        /// <summary>For a mine that was just built or loaded.</summary>
        public static MineSite Add(ZDO data)
        {
            ForgetOldWorld();
            MineSite known = All.FirstOrDefault(site => site.IsSame(data));
            if (known == null)
            {
                known = new MineSite(data);
                s_sites.Add(known);
            }

            return known;
        }

        /// <summary>Looks at a part of the world in each frame, because a world has hundreds of thousands of objects.</summary>
        public static void Update()
        {
            ForgetOldWorld();
            if (s_world == null || Time.time < s_nextScan || (!Cities.All.Any() && !MineNews.IsAsked && !MinePins.AreShown))
            {
                return;
            }

            if (s_world.GetAllZDOsWithPrefabIterative(MinePiece.Name, s_found, ref s_scanIndex))
            {
                s_nextScan = Time.time + SecondsBetweenScans;
                s_scanIndex = 0;
                List<MineSite> known = All.ToList();
                s_sites = s_found.Select(data => known.Find(site => site.IsSame(data)) ?? new MineSite(data)).ToList();
                s_found.Clear();
                IsComplete = ZNet.instance.IsServer() || MineNews.Count <= s_sites.Count;
                if (!ZNet.instance.IsServer())
                {
                    MineNews.Ask();
                }
            }
        }

        private static void ForgetOldWorld()
        {
            if (s_world != ZDOMan.instance)
            {
                s_world = ZDOMan.instance;
                s_sites.Clear();
                s_found.Clear();
                s_scanIndex = 0;
                s_nextScan = 0f;
                IsComplete = false;
            }
        }
    }
}
