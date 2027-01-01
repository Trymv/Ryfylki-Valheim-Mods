using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using RyfylkiSettlers.City;

namespace RyfylkiSettlers.Cheats
{
    /// <summary>Makes a town as it was before any upgrade, to test the way there again.</summary>
    internal sealed class ResetCommand : ConsoleCommand
    {
        private const string Upgrades = "upgrades";
        private const string Items = "items";
        private const string All = "all";

        public override string Name => "ryfylki_reset";

        public override string Help => "[upgrades | items | all] - removes all upgrades of the town you are in, everything in its chests, or both. Cannot be undone";

        public override bool IsCheat => true;

        public override List<string> CommandOptionList() => new List<string> { Upgrades, Items, All };

        public override void Run(string[] args)
        {
            CommanderTable table = Player.m_localPlayer == null ? null : Cities.At(Player.m_localPlayer.transform.position);
            string what = args.Length == 1 ? args[0].ToLowerInvariant() : string.Empty;
            if (table == null || !CommandOptionList().Contains(what))
            {
                // Never guesses, because nothing brings the things back.
                Console.instance.Print(table == null ? "Go to a town first" : $"Write {Name} {Upgrades}, {Name} {Items} or {Name} {All}");
                return;
            }

            if (what != Items)
            {
                RemoveUpgrades(table);
            }

            if (what != Upgrades)
            {
                EmptyChests(table);
            }
        }

        private static void RemoveUpgrades(CommanderTable table)
        {
            table.Record.RemoveUpgrades();
            table.Save();
            PortalPermits.Research.Remove();
            DefensiveMeasures.Doors.Remove();
            DefensiveMeasures.Buildings.Remove();
            Console.instance.Print($"{table.Record.Title} has no upgrades any more, and is level 1. Portals, doors and buildings are as before for the whole world");
        }

        private static void EmptyChests(CommanderTable table)
        {
            table.Objects.Refresh(table.Record.Area);
            List<Container> chests = table.Objects.Chests.ToList();
            List<Container> free = chests.Where(ChestAccess.TryUse).ToList();
            free.ForEach(chest => chest.GetInventory().RemoveAll());
            string skipped = free.Count < chests.Count ? $". {chests.Count - free.Count} are open and were left alone" : string.Empty;
            Console.instance.Print($"{free.Count} chests in {table.Record.Title} are empty now{skipped}");
        }
    }
}
