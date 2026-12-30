using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Trade
{
    /// <summary>When the merchant comes and goes. Runs on the computer that owns the table.</summary>
    internal static class MerchantSchedule
    {
        private const float DaysOfVisit = 1f;
        private const float ShortestBreak = 3f;
        private const float LongestBreak = 5f;
        private const float LongestFirstBreak = 2f;

        private const float SecondsUntilNextTry = 60f;

        /// <summary>A visit that ended longer ago, while nobody was near, ends without a walk.</summary>
        private const double SecondsToSeeLeaving = 60d;

        private static float DayLength => EnvMan.instance.m_dayLengthSec;

        /// <summary>The highest biome whose boss is dead. The goods of the Meadows are always there.</summary>
        public static int GoodsLevel => ResearchTiers.All.Where(Research.IsBossDead).Select(tier => tier.Level).DefaultIfEmpty(1).Max();

        public static void Update(CommanderTable table, MerchantPlanner planner)
        {
            MerchantVisit visit = table.Record.Merchant;
            double now = ZNet.instance.GetTimeSeconds();
            if (visit.IsLeaving)
            {
                WalkOut(table, visit, planner, now);
            }
            else if (!SettlersPlugin.Options.DoesMerchantCome.Value)
            {
                Leave(table, visit, now);
            }
            else if (visit.ArrivesAt <= 0d)
            {
                visit.ArrivesAt = now + Random.Range(1f, LongestFirstBreak) * DayLength;
                table.Save();
            }
            else if (visit.IsHere && now >= visit.LeavesAt)
            {
                Leave(table, visit, visit.LeavesAt);
            }
            else if (!visit.IsHere && now >= visit.ArrivesAt && (EnvMan.IsDay() || planner.IsCalled))
            {
                WalkIn(table, visit, planner, now);
            }
        }

        /// <summary>For the command. Comes at night too.</summary>
        public static void CallNow(CommanderTable table)
        {
            table.MerchantPlanner.Call();
            table.Record.Merchant.Disappear();
            table.Record.Merchant.ArrivesAt = ZNet.instance.GetTimeSeconds();
            table.Save();
        }

        private static void WalkIn(CommanderTable table, MerchantVisit visit, MerchantPlanner planner, double now)
        {
            if (!planner.TryPlanArrival(out MerchantPlan plan))
            {
                return;
            }

            if (plan == null)
            {
                SettlersPlugin.Log.LogInfo("The merchant found no place at the town and tries again in a minute.");
                visit.ArrivesAt = now + SecondsUntilNextTry;
            }
            else
            {
                SettlersPlugin.Log.LogInfo($"The merchant comes to {plan.Place}, {(table.Record.Area.Contains(plan.Place) ? "inside" : "outside")} the town, on {People.RoadPaths.KindOf(plan.Place)} ground.");
                visit.Start(now, now + DaysOfVisit * DayLength, plan.Place, plan.Yaw, plan.Way, Random.Range(1, int.MaxValue));
            }

            table.Save();
        }

        /// <summary>The search takes a while. Without a way out, the merchant disappears after it.</summary>
        private static void WalkOut(CommanderTable table, MerchantVisit visit, MerchantPlanner planner, double now)
        {
            if (visit.WalkStartsAt > 0d)
            {
                if (now >= visit.WalkStartsAt + MerchantWalk.SecondsOf(visit))
                {
                    visit.Disappear();
                    table.Save();
                }
            }
            else if (planner.TryPlanLeaving(visit.Place, out List<Vector3> way))
            {
                if (way == null)
                {
                    SettlersPlugin.Log.LogInfo("The merchant found no way out of the town and disappears.");
                    visit.Disappear();
                }
                else
                {
                    visit.StartWalkOut(now, way);
                }

                table.Save();
            }
        }

        public static void SendAway(CommanderTable table) => Leave(table, table.Record.Merchant, ZNet.instance.GetTimeSeconds());

        public static string DescribeTimeLeft(MerchantVisit visit)
        {
            const float hoursInDay = 24f;
            double hours = (visit.LeavesAt - ZNet.instance.GetTimeSeconds()) / DayLength * hoursInDay;
            return hours < 1d ? "less than an hour" : $"{hours:0} hours";
        }

        /// <summary>Somebody who arrived a moment ago is announced.</summary>
        public static bool IsNew(MerchantVisit visit)
        {
            const double secondsOfNews = 20d;
            return ZNet.instance.GetTimeSeconds() - visit.WalkStartsAt < secondsOfNews;
        }

        /// <param name="leftAt">The break counts from then, also when nobody was near the town.</param>
        private static void Leave(CommanderTable table, MerchantVisit visit, double leftAt)
        {
            if (visit.IsHere)
            {
                visit.End(leftAt + Random.Range(ShortestBreak, LongestBreak) * DayLength);
                table.MerchantPlanner.Reset();
                if (ZNet.instance.GetTimeSeconds() - leftAt > SecondsToSeeLeaving)
                {
                    visit.Disappear();
                }

                table.Save();
            }
        }
    }
}
