using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    /// <summary>
    /// Runs on the server only. The game chooses when a raid comes and which one. This only lets it come to towns, and waits a
    /// while before it starts, so a scout can warn.
    /// </summary>
    internal static class RaidPlanner
    {
        private const float SecondsBetweenChecks = 1f;
        private const float SecondsBetweenNews = 10f;

        /// <summary>The raid is given up when everybody left the town for so long.</summary>
        private const float SecondsToWait = 600f;

        /// <summary>In metres outside the border, where somebody still counts as in the town.</summary>
        public const float Margin = 30f;

        private static string s_raid;
        private static AreaRectangle s_town;
        private static float s_startsAt;
        private static float s_lastDeath = float.NegativeInfinity;
        private static float s_nextCheck;
        private static float s_nextNews;

        /// <summary>True while the game looks for a raid by itself, and not when somebody writes a command.</summary>
        public static bool IsChosenByGame { get; set; }

        public static bool HasPlan => s_raid != null;

        public static void Forget()
        {
            s_raid = null;
            s_lastDeath = float.NegativeInfinity;
            KnownTowns.Forget();
        }

        public static bool MayRaid(Vector3 place) => !HasPlan && Time.time > s_lastDeath + RaidRules.SecondsAfterDeath && KnownTowns.At(place, Margin) != null;

        /// <returns>False when there is no town, so the raid may start as usual.</returns>
        public static bool TryPlan(RandomEvent raid, Vector3 place)
        {
            ITown town = KnownTowns.At(place, Margin);
            if (town == null || HasPlan)
            {
                return HasPlan;
            }

            s_raid = raid.m_name;
            s_town = town.Record.Area;
            s_startsAt = Time.time + RaidRules.SecondsOfWarning;
            s_nextNews = 0f;
            SettlersPlugin.Log.LogInfo($"Raid \"{s_raid}\" comes to {town.Record.Title} in {RaidRules.SecondsOfWarning:0} s.");
            return true;
        }

        /// <summary>For the command. Comes in place of a raid that was planned before.</summary>
        public static void PlanTest(string raid, AreaRectangle town, float seconds)
        {
            s_raid = raid;
            s_town = town;
            s_startsAt = Time.time + seconds;
            s_nextCheck = 0f;
            s_nextNews = 0f;
        }

        public static void RememberDeath()
        {
            s_lastDeath = Time.time;
            if (HasPlan)
            {
                s_startsAt = RaidRules.StartAfterDeath(s_startsAt, s_lastDeath);
                s_nextNews = 0f;
            }
        }

        public static void Update()
        {
            if (!HasPlan || Time.time < s_nextCheck || ZNet.instance == null || !ZNet.instance.IsServer())
            {
                return;
            }

            s_nextCheck = Time.time + SecondsBetweenChecks;
            if (Time.time >= s_startsAt)
            {
                StartOrGiveUp();
            }
            else if (Time.time >= s_nextNews)
            {
                s_nextNews = Time.time + SecondsBetweenNews;
                RaidNews.Send(s_town.Center, s_startsAt - Time.time);
            }
        }

        private static void StartOrGiveUp()
        {
            bool isSomebodyThere = ZNet.instance.GetAllCharacterZDOS().Any(player => s_town.Contains(player.GetPosition(), Margin));
            if (isSomebodyThere || Time.time > s_startsAt + SecondsToWait)
            {
                string raid = s_raid;
                s_raid = null;
                RaidNews.Send(s_town.Center, 0f);
                if (isSomebodyThere)
                {
                    RandEventSystem.instance.SetRandomEventByName(raid, s_town.Center);
                }
            }
        }
    }
}
