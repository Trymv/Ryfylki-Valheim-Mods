using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Interface;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>The orders on the screen while the horn is in the hand and its key is held. Letting go of the key gives the chosen one.</summary>
    internal static class HornMenu
    {
        private const float RowHeight = 34f;
        private const float MenuWidth = 480f;

        private static readonly ThrallOrder[] s_orders = (ThrallOrder[])Enum.GetValues(typeof(ThrallOrder));
        private static IReadOnlyList<BoatOrder> s_boatOrders = new BoatOrder[0];

        /// <summary>The row in the menu: first the orders, and then those for a boat.</summary>
        private static int s_row = (int)ThrallOrder.Defensive;
        private static bool s_hasChanged;
        private static bool s_wasHeld;

        /// <summary>What the horn says when it is blown. An order for a boat is only given once, from the menu.</summary>
        public static ThrallOrder Chosen { get; private set; } = ThrallOrder.Defensive;

        private static bool IsBoatRow => s_row >= s_orders.Length;

        /// <summary>The wheel must not zoom then.</summary>
        public static bool IsOpen { get; private set; }

        public static void Update(Player player)
        {
            bool isHeld = ThrallHorn.IsHeldBy(player);
            bool wasOpen = IsOpen;
            IsOpen = isHeld && !Selections.IsActive && GameAccess.CanTakeInput(player) && HornKey.IsHeld;
            if ((isHeld && !s_wasHeld) || (IsOpen && !wasOpen))
            {
                Chosen = OrderOfThralls() ?? Chosen;
                s_row = (int)Chosen;
                s_boatOrders = FindBoatOrders(player);
            }

            s_wasHeld = isHeld;
            if (IsOpen)
            {
                Scroll(-ScrollWheel.ReadStep());
            }
            else if (wasOpen && s_hasChanged)
            {
                s_hasChanged = false;
                GiveChosen(player, isHeld);
            }
        }

        public static void Close()
        {
            IsOpen = false;
            s_hasChanged = false;
        }

        public static void Draw(Player player)
        {
            if (IsOpen)
            {
                DrawOrders();
            }
            else if (ThrallHorn.IsHeldBy(player) && GameAccess.CanTakeInput(player))
            {
                GuiTools.DrawText(new Rect(GuiTools.Width * 0.5f - 500f, GuiTools.DesignHeight - 190f, 1000f, 26f), $"Order: {Chosen}{(IsGiven ? string.Empty : " (not given yet)")}    {HornKey.Name} + scroll: change    Attack: blow the horn", 17, GuiTools.Orange);
            }
        }

        public static string Describe(ThrallOrder order)
        {
            switch (order)
            {
                case ThrallOrder.Aggressive:
                    return "Your thralls attack every enemy near you";
                case ThrallOrder.Defensive:
                    return "Your thralls defend you";
                case ThrallOrder.Passive:
                    return "Your thralls follow you and do not fight";
                default:
                    return "Your thralls wait here";
            }
        }

        private static string Describe(BoatOrder order) => order == BoatOrder.Choose ? "All who follow you sit down in a boat" : "Your thralls leave the boat and follow you";

        private static IReadOnlyList<BoatOrder> FindBoatOrders(Player player)
        {
            List<BoatOrder> orders = new List<BoatOrder>();
            if (BoatCrew.IsBoatNear(player))
            {
                orders.AddRange(BoatCrew.IsAnybodyFollowing ? new[] { BoatOrder.Choose } : new BoatOrder[0]);
                orders.AddRange(BoatCrew.IsAnybodyAboard ? new[] { BoatOrder.Leave } : new BoatOrder[0]);
            }

            return orders;
        }

        private static bool IsGiven => Companions.All.All(companion => companion.Order == Chosen);

        /// <summary>Orders can also be given to one thrall in their window.</summary>
        /// <returns>Null when there are no thralls, or not all have the same order.</returns>
        private static ThrallOrder? OrderOfThralls() => Companions.All.Select(companion => companion.Order).Distinct().Count() == 1 ? Companions.All[0].Order : (ThrallOrder?)null;

        private static void Scroll(int step)
        {
            if (step != 0)
            {
                int rows = s_orders.Length + s_boatOrders.Count;
                s_row = (s_row + step % rows + rows) % rows;
                Chosen = IsBoatRow ? Chosen : s_orders[s_row];
                s_hasChanged = true;
            }
        }

        private static void GiveChosen(Player player, bool isHeld)
        {
            if (!IsBoatRow)
            {
                Give(player, isHeld);
                return;
            }

            BoatOrder order = s_boatOrders[s_row - s_orders.Length];
            Chosen = OrderOfThralls() ?? Chosen;
            s_row = (int)Chosen;
            if (isHeld && order == BoatOrder.Choose)
            {
                BoatCrew.Choose(null);
            }
            else if (isHeld)
            {
                HornSound.Play(player, false);
                BoatCrew.LeaveAll();
            }
        }

        /// <summary>The order also counts when the player cannot blow now, such as in a jump.</summary>
        private static void Give(Player player, bool isHeld)
        {
            if (isHeld && !player.StartAttack(null, false))
            {
                ThrallHorn.GiveOrder(player, Chosen);
            }
        }

        private static void DrawOrders()
        {
            const float margin = 14f;
            float left = (GuiTools.Width - MenuWidth) * 0.5f;
            float top = GuiTools.DesignHeight * 0.62f;
            GuiTools.Fill(new Rect(left - margin, top - margin, MenuWidth + margin * 2f, RowHeight * (s_orders.Length + s_boatOrders.Count) + margin * 2f), new Color(0.06f, 0.05f, 0.04f, 0.8f));
            for (int i = 0; i < s_orders.Length; i++)
            {
                DrawRow(new Rect(left, top + i * RowHeight, MenuWidth, RowHeight), i, s_orders[i].ToString(), Describe(s_orders[i]));
            }

            for (int i = 0; i < s_boatOrders.Count; i++)
            {
                int row = s_orders.Length + i;
                DrawRow(new Rect(left, top + row * RowHeight, MenuWidth, RowHeight), row, $"{s_boatOrders[i]} boat", Describe(s_boatOrders[i]));
            }
        }

        private static void DrawRow(Rect row, int index, string name, string description)
        {
            const float nameWidth = 135f;
            bool isChosen = index == s_row;
            if (isChosen)
            {
                GuiTools.Fill(row, new Color(1f, 0.65f, 0.2f, 0.22f));
            }

            Color color = isChosen ? GuiTools.Orange : new Color(0.8f, 0.77f, 0.7f);
            GuiTools.DrawText(new Rect(row.x + 10f, row.y, nameWidth, row.height), name, 21, color, TextAnchor.MiddleLeft);
            GuiTools.DrawText(new Rect(row.x + nameWidth, row.y, row.width - nameWidth, row.height), description, 16, color, TextAnchor.MiddleLeft);
        }
    }
}
