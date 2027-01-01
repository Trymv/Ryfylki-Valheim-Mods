using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Raids;
using RyfylkiSettlers.Trade;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The town and the list of its settlers.</summary>
    internal sealed class CityPage
    {
        private const int LongestName = 24;

        private SettlerOrder _order;

        public static string StatusOf(SettlerRecord settler)
        {
            if (!settler.IsAlive)
            {
                return "Dead";
            }

            if (settler.IsAway)
            {
                return Trips.Describe(settler);
            }

            if (settler.IsPacked)
            {
                return "Waits to move in";
            }

            SettlerBody body = SettlerBody.Of(settler.Id);
            string withoutBody = settler.CompanionOf == 0L ? string.Empty : "Out with a player";
            return body == null ? withoutBody : body.Status;
        }

        public static Color ColorOf(SettlerRecord settler)
        {
            if (!settler.IsAlive)
            {
                return WindowStyles.Red;
            }

            if (settler.IsPacked)
            {
                return WindowStyles.Orange;
            }

            if (settler.Job == SettlerJob.None)
            {
                return WindowStyles.Beige;
            }

            return settler.IsOffDuty ? WindowStyles.Orange : WindowStyles.Green;
        }

        public static string DescribeSlots(CommanderTable table, SettlerRecord settler)
        {
            Container chest = table.Objects.FindChest(settler.ChestId);
            if (chest == null)
            {
                return "No chest";
            }

            Inventory inventory = chest.GetInventory();
            return $"{inventory.GetEmptySlots()} of {inventory.GetWidth() * inventory.GetHeight()} free";
        }

        public static string NameOf(SettlerJob job) => job == SettlerJob.Brewer ? "Brewer and Beekeeper" : ShortNameOf(job);

        /// <summary>For the list of all settlers.</summary>
        private static string ShortNameOf(SettlerJob job) => job == SettlerJob.None ? "No job" : job.ToString();

        public void Draw(Player player, CommanderTable table)
        {
            Controls.DrawPanel("Town", () =>
            {
                string warning = RaidNews.Describe(table);
                if (warning != null)
                {
                    Controls.DrawLine("Scout", () => Controls.DrawWideText(warning, WindowStyles.Red));
                }

                if (table.Record.HasCallToArms)
                {
                    DrawCall(player, table);
                }

                MerchantVisit visit = table.Record.Merchant;
                if (visit.IsHere)
                {
                    Controls.DrawLine("Merchant", $"{(MerchantWalk.IsWalking(visit) ? "On the way to you" : table.Record.Area.Contains(visit.Place) ? "In the town with a cart" : "Outside the town, found no way in")}, for {MerchantSchedule.DescribeTimeLeft(visit)} more", () => Controls.DrawButton("Find", 80f, () => Reveals.ShowMerchant(table)));
                }

                Controls.DrawLine("Name", () => DrawName(table), () => GUILayout.FlexibleSpace());
                DrawLevel(player, table);
                DrawArea(table);
                DrawGates(table);
                Controls.DrawLine("Shared chest", DescribeFood(table), () =>
                    Controls.DrawButton("Choose chest", 150f, () => CityActions.ChooseFoodChest(table), "Settlers eat from this chest, and guards take their pay from it"));
            });
            Controls.DrawPanel(
                $"Settlers  {table.Record.Settlers.Count} of {table.Record.Limits.MostSettlers}",
                () =>
                {
                    DrawOrder();
                    SettlerSorting.Sort(table.Record.Settlers, _order, settler => settler.Name, settler => NameOf(settler.Job)).ForEach(settler => DrawRow(player, table, settler));
                },
                () => DrawHire(player, table));
        }

        private static void DrawCall(Player player, CommanderTable table)
        {
            string problem = CallToArms.Problem(table);
            Controls.DrawLine("Defence", problem ?? "Everybody with a weapon can join the fight", () =>
            {
                GUI.enabled = problem == null;
                Controls.DrawButton(CallToArms.Title, 150f, () => CallToArms.Start(player, table));
                GUI.enabled = true;
            });
        }

        /// <summary>Only saved when it changes. An empty name is allowed while writing.</summary>
        private static void DrawName(CommanderTable table)
        {
            string name = Controls.DrawField(table.Record.Name, LongestName, 300f);
            if (name != table.Record.Name)
            {
                table.Record.Name = name;
                table.Save();
            }
        }

        private void DrawOrder()
        {
            const float width = 120f;
            string arrow = _order == SettlerOrder.NameUp ? "Name  A-Z" : _order == SettlerOrder.NameDown ? "Name  Z-A" : "Name";
            GUILayout.BeginHorizontal();
            Controls.DrawText("Sort by", 80f, WindowStyles.Beige);
            Controls.DrawTab(arrow, width, _order == SettlerOrder.NameUp || _order == SettlerOrder.NameDown, () => _order = SettlerSorting.AfterNamePressed(_order));
            Controls.DrawTab("Job", width, _order == SettlerOrder.Job, () => _order = _order == SettlerOrder.Job ? SettlerOrder.Hired : SettlerOrder.Job);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private static void DrawLevel(Player player, CommanderTable table)
        {
            CityRecord city = table.Record;
            Controls.DrawLine("Level", () =>
            {
                Controls.DrawStars(city.Level, CityLevels.Highest);
                Controls.DrawWideText($"Up to {city.Limits.MostSettlers} settlers and {city.Limits.LargestSize:0} m²", Color.white);
            }, () => DrawUpgrade(player, table));
        }

        private static void DrawUpgrade(Player player, CommanderTable table)
        {
            if (table.Record.Level < CityLevels.Highest)
            {
                IReadOnlyList<(string Item, int Amount)> cost = CityLevels.At(table.Record.Level + 1).Cost;
                Controls.DrawCost(player, cost);
                GUI.enabled = CityActions.CanPay(player, cost);
                Controls.DrawButton("Upgrade", 150f, () => CityActions.Upgrade(player, table));
                GUI.enabled = true;
            }
        }

        private static void DrawArea(CommanderTable table)
        {
            AreaRectangle area = table.Record.Area;
            Controls.DrawLine("Area", $"{area.Width:0} x {area.Length:0} m ({area.Size:0} m²)", () =>
            {
                Controls.DrawButton(Reveals.IsBorderShown(table) ? "Hide border" : "Show border", 150f, () => Reveals.SwitchBorder(table));
                Controls.DrawButton("Change area", 150f, () => CityActions.ChooseCityArea(table));
                Controls.DrawButton("Move table", 150f, () => CityActions.MoveTable(table));
            });
        }

        private static void DrawGates(CommanderTable table)
        {
            int count = table.Record.Gates.Count;
            Controls.DrawLine("Gates", count == 0 ? "None marked. Raids come from all sides" : $"{count} marked. Raids come from outside them", () =>
            {
                GUI.enabled = count > 0;
                Controls.DrawButton("Show gates", 150f, () => Reveals.ShowGates(table), "Shows them through walls. Look at one and press Delete to remove only that one");
                Controls.DrawDangerButton("Remove gates", 150f, () => CityActions.RemoveGates(table));
                GUI.enabled = true;
                Controls.DrawButton("Add gate", 150f, () => CityActions.AddGate(table), "Mark where the way out of the town is. They are shown with the border");
            });
        }

        private static string DescribeFood(CommanderTable table)
        {
            Container chest = table.Objects.FindChest(table.Record.FoodChestId);
            if (chest == null)
            {
                return "No shared chest is chosen";
            }

            List<SettlerRecord> eaters = table.Record.Settlers.Where(settler => settler.IsAlive && !settler.IsPacked && !settler.IsOffDuty).ToList();
            float days = FoodStore.CountMeals(chest) * SettlersPlugin.Options.MealDays.Value / Mathf.Max(1, eaters.Count);
            int coins = ChestAccess.CountPrefab(chest, "Coins");
            int dailyPay = eaters.Count(settler => settler.Job == SettlerJob.Guard) * SettlersPlugin.Options.GuardPay.Value;
            string pay = dailyPay == 0 ? string.Empty : $", pay for {coins / dailyPay} days";
            int dailyTax = Tax.DailySum(table);
            string tax = dailyTax == 0 ? string.Empty : $", {dailyTax} coins tax each day";
            return $"{FoodStore.CountMeals(chest)} meals for {days:0.#} days, {coins} coins{pay}{tax}";
        }

        private static void DrawHire(Player player, CommanderTable table)
        {
            IReadOnlyList<(string Item, int Amount)> cost = CityActions.HireCost(table);
            Controls.DrawCost(player, cost);
            GUI.enabled = table.Record.Settlers.Count < table.Record.Limits.MostSettlers && CityActions.CanPay(player, cost);
            Controls.DrawButton("New settler", 150f, () => CityActions.Hire(player, table));
            GUI.enabled = true;
        }

        private static void DrawRow(Player player, CommanderTable table, SettlerRecord settler)
        {
            const float reviveWidth = 90f;
            GUILayout.BeginHorizontal(WindowStyles.Row);
            Controls.DrawText(settler.Name, 170f, Color.white);
            Controls.DrawText(ShortNameOf(settler.Job), 90f, WindowStyles.Beige);
            Controls.DrawWideText(StatusOf(settler), ColorOf(settler));
            Controls.DrawText(DescribeSlots(table, settler), 125f, WindowStyles.Grey);
            if (settler.IsAlive && settler.IsPacked)
            {
                Controls.DrawButton("Spawn", reviveWidth, () => CityActions.Spawn(table, settler.Id), $"{settler.Name} appears beside the table, with the same gear. Free");
            }
            else if (settler.IsAlive)
            {
                Controls.DrawText(string.Empty, reviveWidth, Color.white);
            }
            else
            {
                Controls.DrawButton("Revive", reviveWidth, () => CityActions.Revive(player, table, settler.Id), $"Costs {CityActions.Describe(CityActions.ReviveCost())}");
            }

            Controls.DrawButton("Find", 80f, () => Reveals.ShowSettler(table, settler.Id), $"Shows where {settler.Name} is, through walls");
            Controls.DrawButton("Details", 95f, () => CityWindow.ShowSettler(settler.Id, false));
            GUILayout.EndHorizontal();
        }
    }
}
