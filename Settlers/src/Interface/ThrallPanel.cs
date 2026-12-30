using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Thralls;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The orders for a thrall.</summary>
    internal static class ThrallPanel
    {
        private const float ButtonWidth = 118f;

        private static readonly ThrallOrder[] s_orders = { ThrallOrder.Aggressive, ThrallOrder.Defensive, ThrallOrder.Passive, ThrallOrder.Stay };

        public static void Draw(ITown town, long tableId, SettlerRecord settler)
        {
            long settlerId = settler.Id;
            string problem = Companions.OrderProblem(settler);
            Companion companion = Companions.Find(settlerId);
            string order = companion == null ? "In the town" : Describe(companion.Order);
            Controls.DrawLine("Orders", () => Controls.DrawWideText(problem ?? order, problem == null ? Color.white : WindowStyles.Orange), () =>
            {
                GUI.enabled = problem == null;
                foreach (ThrallOrder choice in s_orders)
                {
                    Controls.DrawTab(choice.ToString(), ButtonWidth, companion != null && companion.Order == choice, () => Companions.Order(town, tableId, settlerId, choice));
                }

                Controls.DrawTab("Back to town", ButtonWidth, companion == null, () => SendHome(settlerId));
                GUI.enabled = true;
            });
            DrawWeapon(town, settler);
            if (companion == null)
            {
                Controls.DrawLine("Outside", "Follows you through portals. Goes back to town when you are more than 80 m away");
                return;
            }

            Controls.DrawLine("Thrall Horn", "Gives the same orders to all thralls who are with you (forge, 3 bronze)");
            Controls.DrawLine("Cart", companion.Cart == null ? "Shift + E on a cart to let the thrall pull it" : "Pulls a cart", () =>
            {
                if (companion.Cart != null)
                {
                    Controls.DrawButton("Leave the cart", 160f, () => CartPulling.Forget(companion));
                }
            });
            DrawBoat(companion);
        }

        /// <summary>On a server, what this computer knows about a town far away can be old.</summary>
        private static void DrawWeapon(ITown town, SettlerRecord settler)
        {
            const float listWidth = 260f;
            if (!town.Record.HasGuardBows)
            {
                Controls.DrawLine("Fights with", "Close combat. Bows need an upgrade (Research)");
                return;
            }

            bool canChange = town is CommanderTable || ZNet.instance.IsServer();
            string bowProblem = settler.IsArcher && ToolBox.FindBow(settler) == null ? "Needs a bow or crossbow in a tool slot" : null;
            Controls.DrawLine("Fights with", () =>
            {
                if (canChange)
                {
                    DropDown.Draw("Fights with", WeaponChoice.NameFor(settler), WeaponChoice.Names, listWidth, choice => ChooseWeapon(town, settler.Id, choice));
                    GUILayout.Space(12f);
                }

                string hint = settler.IsArcher ? "Needs no arrows. The main hand is for enemies that come close" : string.Empty;
                Controls.DrawWideText(bowProblem ?? (canChange ? hint : WeaponChoice.NameFor(settler)), bowProblem == null ? WindowStyles.Beige : WindowStyles.Orange);
            });
        }

        private static void ChooseWeapon(ITown town, long settlerId, int choice)
        {
            SettlerRecord settler = town.Record.Find(settlerId);
            if (settler != null)
            {
                WeaponChoice.Choose(settler, choice);
                town.Save();
            }
        }

        private static void DrawBoat(Companion companion)
        {
            const float width = 160f;
            bool isInBoat = companion.Boat != null;
            Controls.DrawLine("Boat", isInBoat ? "Sits in the boat until you call your thralls back" : "All thralls who follow you sit down in the boat you choose", () =>
            {
                if (isInBoat)
                {
                    Controls.DrawButton("Leave boat", width, BoatCrew.LeaveAll);
                }
                else
                {
                    Controls.DrawButton("Choose boat", width, () => BoatCrew.Choose(companion));
                }
            });
        }

        private static string Describe(ThrallOrder order)
        {
            switch (order)
            {
                case ThrallOrder.Aggressive:
                    return "Attacks enemies near you";
                case ThrallOrder.Defensive:
                    return "Follows and defends you";
                case ThrallOrder.Passive:
                    return "Follows without fighting";
                default:
                    return "Waits for you";
            }
        }

        private static void SendHome(long settlerId)
        {
            Companion companion = Companions.Find(settlerId);
            if (companion != null)
            {
                Companions.End(companion, "goes back to town");
            }
        }
    }
}
