using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    /// <summary>What each computer knows about the next raid, from the messages of the server.</summary>
    internal static class RaidNews
    {
        private const string PlanMessage = "RyfylkiRaidPlan";
        private const string DeathMessage = "RyfylkiPlayerDied";
        private const float SecondsToBelieve = 25f;
        private const float SecondsOfWarningBell = 10f;
        private const float SecondsOfRaidBell = 15f;
        private const float Margin = 5f;

        /// <summary>In metres outside the town, where players also get the message.</summary>
        private const float ListenDistance = 250f;

        private static ZRoutedRpc s_network;
        private static RandomEvent s_lastRaid;
        private static Vector3 s_place;
        private static float s_startsAt;
        private static float s_believedUntil;
        private static float s_ringsUntil;

        private static bool HasWarning => Time.time < s_believedUntil;

        public static void Update()
        {
            if (ZRoutedRpc.instance != s_network)
            {
                Connect();
            }

            RandomEvent raid = RandEventSystem.instance == null ? null : RandEventSystem.instance.GetCurrentRandomEvent();
            if (raid != s_lastRaid)
            {
                s_lastRaid = raid;
                if (raid != null && raid.m_time < SecondsOfRaidBell)
                {
                    s_place = raid.m_pos;
                    s_ringsUntil = Time.time + SecondsOfRaidBell;
                }
            }
        }

        /// <param name="seconds">0 when the raid starts or was given up.</param>
        public static void Send(Vector3 town, float seconds) => ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, PlanMessage, town, seconds);

        public static void SendDeath() => ZRoutedRpc.instance.InvokeRoutedRPC(DeathMessage);

        public static bool IsBellRinging(CommanderTable table) => Time.time < s_ringsUntil && IsAt(table);

        /// <summary>From the start of a raid until its end. Does not need a scout.</summary>
        public static bool IsUnderAttack(CommanderTable table)
        {
            // As far outside the border as a raid can be planned.
            const float margin = 30f;
            return s_lastRaid != null && table.Record.Area.Contains(s_lastRaid.m_pos, margin);
        }

        /// <returns>What the scout reports, or null.</returns>
        public static string Describe(CommanderTable table)
        {
            if (!table.Record.HasScout || !IsAt(table))
            {
                return null;
            }

            if (s_lastRaid != null)
            {
                return "The town is under attack!";
            }

            const float secondsInMinute = 60f;
            float seconds = s_startsAt - Time.time;
            string time = seconds < secondsInMinute ? "less than a minute" : $"about {Mathf.CeilToInt(seconds / secondsInMinute)} min";
            return HasWarning ? $"The scout saw enemies! They will be here in {time}" : null;
        }

        private static bool IsAt(CommanderTable table) => table.Record.Area.Contains(s_place, Margin);

        /// <summary>Once for each world that is played.</summary>
        private static void Connect()
        {
            s_network = ZRoutedRpc.instance;
            s_believedUntil = 0f;
            s_ringsUntil = 0f;
            RaidPlanner.Forget();
            if (s_network != null)
            {
                s_network.Register<Vector3, float>(PlanMessage, OnPlan);
                s_network.Register(DeathMessage, OnDeath);
            }
        }

        private static void OnDeath(long sender)
        {
            if (ZNet.instance.IsServer())
            {
                RaidPlanner.RememberDeath();
            }
        }

        private static void OnPlan(long sender, Vector3 town, float seconds)
        {
            bool isNew = !HasWarning && seconds > 0f;
            s_place = town;
            s_startsAt = Time.time + seconds;
            s_believedUntil = seconds > 0f ? Time.time + SecondsToBelieve : 0f;
            if (isNew)
            {
                s_ringsUntil = Time.time + SecondsOfWarningBell;
                Warn();
            }
        }

        private static void Warn()
        {
            CommanderTable table = Cities.At(s_place);
            Player player = Player.m_localPlayer;
            if (table != null && player != null && table.Record.HasScout && table.Record.Area.Contains(player.transform.position, ListenDistance))
            {
                player.Message(MessageHud.MessageType.Center, Describe(table));
            }
        }
    }
}
