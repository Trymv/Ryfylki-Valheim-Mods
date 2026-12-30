using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jotunn.Entities;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Raids;

namespace RyfylkiSettlers.Cheats
{
    /// <summary>Starts a chosen raid at the town, at once or after a warning.</summary>
    internal sealed class RaidCommand : ConsoleCommand
    {
        private const float LongestWarning = 3600f;

        public override string Name => "ryfylki_raid";

        public override string Help => "[raid] [seconds of warning] - starts a raid at the town you are in. Without a raid: lists all of them";

        public override bool IsCheat => true;

        public override List<string> CommandOptionList() => RaidNames();

        public override void Run(string[] args)
        {
            if (args.Length == 0)
            {
                Console.instance.Print($"Raids: {string.Join(", ", RaidNames())}");
                return;
            }

            Console.instance.Print(Start(args));
        }

        /// <returns>What happened, for the player.</returns>
        private static string Start(string[] args)
        {
            CommanderTable table = Player.m_localPlayer == null ? null : Cities.At(Player.m_localPlayer.transform.position, RaidPlanner.Margin);
            if (table == null)
            {
                return "Go to a town first";
            }

            if (!ZNet.instance.IsServer())
            {
                return "Only the host can start a raid";
            }

            float seconds = 0f;
            bool isTimeGood = args.Length < 2 || (float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) && seconds >= 0f && seconds <= LongestWarning);
            if (!isTimeGood)
            {
                return $"The warning must be from 0 to {LongestWarning:0} seconds";
            }

            List<string> matches = FindRaids(args[0]);
            if (matches.Count != 1)
            {
                return matches.Count == 0 ? $"No raid is called {args[0]}. Raids: {string.Join(", ", RaidNames())}" : $"Which one? {string.Join(", ", matches)}";
            }

            RaidPlanner.PlanTest(matches[0], table.Record.Area, seconds);
            return $"{matches[0]} comes to {table.Record.Title} {(seconds > 0f ? $"in {seconds:0} seconds" : "now")}";
        }

        /// <summary>A part of the name is enough, when only one raid has it.</summary>
        private static List<string> FindRaids(string text)
        {
            List<string> names = RaidNames();
            string exact = names.Find(name => name.Equals(text, StringComparison.OrdinalIgnoreCase));
            return exact != null ? new List<string> { exact } : names.Where(name => name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        private static List<string> RaidNames()
        {
            RandEventSystem raids = RandEventSystem.instance;
            return raids == null ? new List<string>() : raids.m_events.Select(raid => raid.m_name).Where(raids.HaveEvent).Distinct().OrderBy(name => name).ToList();
        }
    }
}
