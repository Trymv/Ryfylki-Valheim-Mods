using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Interface;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>For costs that are too large for one inventory: also takes from the chests in the town.</summary>
    internal static class TownPurse
    {
        private const float SecondsToRemember = 0.5f;

        /// <summary>What is in the chests. The window asks for many things in each frame, and a town can have a hundred chests.</summary>
        private static readonly Dictionary<string, int> s_known = new Dictionary<string, int>();
        private static CommanderTable s_knownTable;
        private static float s_knownUntil;

        public static bool CanPay(Player player, CommanderTable table, (string Item, int Amount) part)
        {
            return player.NoCostCheat() || CityActions.CountItem(player, part.Item) + CountInChests(table, part.Item) >= part.Amount;
        }

        /// <summary>First from the inventory, then from the shared chest, and then from the others.</summary>
        public static bool TryPay(Player player, CommanderTable table, IReadOnlyList<(string Item, int Amount)> cost)
        {
            s_known.Clear();
            if (cost.Any(part => !CanPay(player, table, part)))
            {
                player.Message(MessageHud.MessageType.Center, $"You need {CityActions.Describe(cost)}");
                return false;
            }

            if (!player.NoCostCheat())
            {
                Container shared = table.Objects.FindChest(table.Record.FoodChestId);
                List<Container> chests = ChestsOf(table).Where(ChestAccess.TryUse).OrderBy(chest => chest == shared ? 0 : 1).ToList();
                cost.ToList().ForEach(part => Take(player, chests, part.Item, part.Amount));
                s_known.Clear();
            }

            return true;
        }

        private static int CountInChests(CommanderTable table, string item)
        {
            if (table != s_knownTable || Time.time >= s_knownUntil)
            {
                s_known.Clear();
                s_knownTable = table;
                s_knownUntil = Time.time + SecondsToRemember;
            }

            if (!s_known.TryGetValue(item, out int count))
            {
                count = ChestsOf(table).Sum(chest => ChestAccess.CountPrefab(chest, item));
                s_known[item] = count;
            }

            return count;
        }

        /// <summary>Without private chests, and those that somebody is looking into.</summary>
        private static IEnumerable<Container> ChestsOf(CommanderTable table) => table.Objects.Chests.Where(chest => chest.m_privacy == Container.PrivacySetting.Public && !ChestAccess.IsOpen(chest));

        private static void Take(Player player, List<Container> chests, string item, int amount)
        {
            int fromPlayer = System.Math.Min(amount, CityActions.CountItem(player, item));
            CityActions.TakeItem(player, item, fromPlayer);
            int missing = amount - fromPlayer;
            foreach (Container chest in chests)
            {
                int taken = System.Math.Min(missing, ChestAccess.CountPrefab(chest, item));
                if (taken > 0 && ChestAccess.TryTake(chest, item, taken))
                {
                    missing -= taken;
                }
            }
        }
    }
}
