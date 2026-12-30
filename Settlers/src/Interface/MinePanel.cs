using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Mining;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Chooses the mine of a miner.</summary>
    internal static class MinePanel
    {
        private const float ListWidth = 620f;

        public static void Draw(CommanderTable table, SettlerRecord settler)
        {
            MineSite current = MineList.Find(settler.MineId);
            List<MineSite> free = FreeMines(table, settler);
            string shown = current != null ? DescribeMine(table, current) : settler.MineId == 0L ? "Choose a mine" : "The mine is gone";
            Controls.DrawLine("Mine", () =>
            {
                if (free.Count == 0)
                {
                    Controls.DrawWideText("No free mine. Build one with the hammer, in the category Settlers", WindowStyles.Orange);
                    return;
                }

                DropDown.Draw("Mine", shown, free.Select(site => DescribeMine(table, site)).ToList(), ListWidth, choice => CityActions.Change(table, settler.Id, changed => changed.MineId = free[choice].Id));
                GUILayout.FlexibleSpace();
            });
            if (current != null)
            {
                Controls.DrawLine("Mine's name", () => DrawName(current));
                Controls.DrawLine("Work", DescribeWork(table, current));
            }
        }

        private static string DescribeWork(CommanderTable table, MineSite site)
        {
            if (MinerJob.IsNear(table, site))
            {
                return "Close to the town: goes inside for a while, and brings home what is found";
            }

            float onTheWay = 1f - MinerJob.ShareOfDay(table, site);
            return Research.TravelProblem(table, DistanceTo(table, site)) ?? $"Far away: leaves in the morning and is back before 18:00. The way takes {onTheWay * 100f:0}% of the day";
        }

        private static void DrawName(MineSite site)
        {
            string name = Controls.DrawField(site.Name, MineSite.LongestName, 260f);
            GUILayout.FlexibleSpace();
            if (name != site.Name)
            {
                site.Name = name;
            }
        }

        /// <summary>The nearest first, also those that are too far away, so none seems to be missing. Each mine has room for one miner.</summary>
        private static List<MineSite> FreeMines(CommanderTable table, SettlerRecord settler)
        {
            HashSet<long> taken = new HashSet<long>(Cities.All.SelectMany(city => city.Record.Settlers).Where(other => other.Id != settler.Id && other.Job == SettlerJob.Miner).Select(other => other.MineId));
            return MineList.All
                .Where(site => site.Id != 0L && !taken.Contains(site.Id))
                .OrderBy(site => DistanceTo(table, site))
                .ToList();
        }

        private static float DistanceTo(CommanderTable table, MineSite site) => table.Record.Area.DistanceTo(site.Place);

        private static string DescribeMine(CommanderTable table, MineSite site)
        {
            float distance = DistanceTo(table, site);
            string place = distance <= 0f ? "in the town" : $"{distance:0} m {Compass.DirectionOf(table.Record.Area.Center, site.Place)}";
            TravelTier needed = TravelTiers.For(distance);
            return $"{site.Describe()}, {place}{(needed.Level > table.Record.TravelLevel ? $" (needs {needed.Name})" : string.Empty)}";
        }
    }
}
