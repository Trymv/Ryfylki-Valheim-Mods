using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The home and the work of one settler.</summary>
    internal sealed class SettlerPage
    {
        private const float ButtonWidth = 160f;
        private const float ListWidth = 260f;
        private const int LongestName = 20;
        private const float LargestTreeSpacing = 10f;

        private static readonly SettlerJob[] s_jobs = 
        {
            SettlerJob.None, SettlerJob.Guard, SettlerJob.Forester, SettlerJob.Farmer, SettlerJob.Miner,
            SettlerJob.Gatherer, SettlerJob.Hunter, SettlerJob.Fisherman, SettlerJob.Cook, SettlerJob.Brewer, SettlerJob.Thrall,
        };

        private static readonly GuardDuty[] s_duties = { GuardDuty.Post, GuardDuty.Patrol, GuardDuty.ProtectSettlers };
        private static readonly string[] s_dutyNames = { "Stand at a post", "Patrol", "Protect settlers" };

        private static readonly string[] s_styles = { "Aggressive", "Defensive", "Healer" };
        private static readonly string[] s_treeWork = { "Fell and plant", "Only plant and take care" };
        private static readonly string[] s_paces = { "Walk", "Run" };
        private static readonly Color s_health = new Color(0.72f, 0.16f, 0.12f);
        private static readonly Color s_stamina = new Color(0.8f, 0.62f, 0.15f);

        private readonly SharesPanel _shares = new SharesPanel();
        private long _dismissing;

        public void Draw(CommanderTable table, SettlerRecord settler)
        {
            Controls.DrawPanel(null, () => DrawState(table, settler));
            Controls.DrawPanel("Home", () => DrawHome(table, settler));
            Controls.DrawPanel("Work", () => DrawWork(table, settler));
            IShareSource source = ShareSources.Of(settler.Job);
            if (source != null)
            {
                Controls.DrawPanel(source.Heading, () => _shares.Draw(table, settler, source), () => _shares.DrawSum(settler));
            }
        }

        /// <summary>Must be pressed twice.</summary>
        public void DrawDismiss(CommanderTable table, SettlerRecord settler)
        {
            bool isAsking = _dismissing == settler.Id;
            Controls.DrawDangerButton(isAsking ? "Really dismiss? The equipment is dropped at the table" : "Dismiss settler", isAsking ? 500f : ButtonWidth, () => Dismiss(table, settler.Id, isAsking));
        }

        private static void Change(CommanderTable table, SettlerRecord settler, Action<SettlerRecord> change) => CityActions.Change(table, settler.Id, change);

        private static void DrawName(CommanderTable table, SettlerRecord settler)
        {
            string name = Controls.DrawField(settler.Name, LongestName, ListWidth);
            if (name != settler.Name)
            {
                settler.Name = name;
                table.Save();
            }
        }

        private static void DrawState(CommanderTable table, SettlerRecord settler)
        {
            Controls.DrawLine("Name", () =>
            {
                DrawName(table, settler);
                GUILayout.Space(12f);
                Controls.DrawWideText(CityPage.StatusOf(settler), CityPage.ColorOf(settler));
            });
            SettlerBody body = SettlerBody.Of(settler.Id);
            if (body != null && settler.IsAlive)
            {
                SettlerMind mind = body.GetComponent<SettlerMind>();
                Controls.DrawLine("Health", () => DrawNumbers(settler, body));
                if (Research.IsFighter(settler.Job))
                {
                    Controls.DrawLine("Stamina", () => DrawStamina(mind));
                }

                if (settler.Job != SettlerJob.None)
                {
                    Controls.DrawLine("Work", () =>
                    {
                        Controls.DrawWideText(DescribeWork(table, settler, mind.Efficiency), Color.white);
                        Controls.ExplainLast("From the last meal, the comfort at the bed, and research");
                    });
                }
            }
        }

        private static void DrawNumbers(SettlerRecord settler, SettlerBody body)
        {
            Controls.DrawBar(body.GetHealth() / Mathf.Max(1f, body.GetMaxHealth()), $"{body.GetHealth():0} / {body.GetMaxHealth():0}", ListWidth, s_health);
            string food = settler.IsOffDuty ? "Not needed" : settler.MealValue > 0f ? $"{settler.MealValue:0}" : "Hungry";
            bool isHungry = !settler.IsOffDuty && settler.MealValue <= 0f;
            DrawNumber("Armour", $"{body.GetBodyArmor():0}", Color.white, "What the armour is worth now. The research Armour makes it better for everybody in the town");
            DrawNumber("Food", food, isHungry ? WindowStyles.Red : Color.white, "The worth of the last meal");
        }

        private static void DrawStamina(SettlerMind mind)
        {
            Stamina stamina = mind.Combat.Stamina;
            Controls.DrawBar(stamina.Now / Mathf.Max(1f, stamina.Most), $"{stamina.Now:0} / {stamina.Most:0}", ListWidth, s_stamina);
        }

        /// <param name="speed">1 for a normal settler.</param>
        private static string DescribeWork(CommanderTable table, SettlerRecord settler, float speed)
        {
            const float percent = 100f;
            if (settler.Job == SettlerJob.Cook)
            {
                float time = Research.CraftTimeOf(table) / Mathf.Max(0.1f, speed);
                return $"{Mathf.Abs(1f - time) * percent:0}% {(time <= 1f ? "less" : "more")} craft time";
            }

            // Mead and honey need the same time whatever the brewer eats.
            float factor = (settler.Job == SettlerJob.Brewer ? 1f : speed) * Research.YieldOf(table, settler.Job);
            string what = Research.IsFighter(settler.Job) ? "attack speed" : "resources";
            return $"{(factor - 1f) * percent:+0;-0;+0}% {what}";
        }

        private static void DrawNumber(string label, string number, Color color, string explanation)
        {
            GUILayout.Space(22f);
            Controls.DrawText(label, WindowStyles.Beige);
            Controls.DrawText(number, color);
            if (explanation.Length > 0)
            {
                Controls.ExplainLast(explanation);
            }
        }

        private static void DrawHome(CommanderTable table, SettlerRecord settler)
        {
            Bed bed = table.Objects.FindBed(settler.BedId);
            string bedText = bed == null ? "Not chosen" : Homes.IsHouse(bed) ? "In a house" : "Needs a roof above it";
            Controls.DrawLine("Bed", bedText, () =>
            {
                Controls.DrawButton("Choose bed", ButtonWidth, () => CityActions.ChooseBed(table, settler.Id));
                DrawUnselect("Unselect bed", settler.BedId != 0L, () => Change(table, settler, changed => changed.BedId = 0L));
            });
            Controls.DrawLine("Chest", CityPage.DescribeSlots(table, settler), () =>
            {
                Controls.DrawButton("Choose chest", ButtonWidth, () => CityActions.ChooseChest(table, settler.Id));
                DrawUnselect("Unselect chest", settler.ChestId != 0L, () => Change(table, settler, changed => changed.ChestId = 0L));
            });
            Controls.DrawLine("Show", "Through walls", () =>
            {
                Controls.DrawButton("Bed and chest", ButtonWidth, () => Reveals.ShowHome(table, settler.Id));
                Controls.DrawButton("Find settler", ButtonWidth, () => Reveals.ShowSettler(table, settler.Id));
            });
        }

        /// <summary>Leaves an empty place when there is nothing to unselect, so the other buttons do not move.</summary>
        private static void DrawUnselect(string text, bool isPossible, Action action)
        {
            if (isPossible)
            {
                Controls.DrawDangerButton(text, ButtonWidth, action);
            }
            else
            {
                Controls.DrawText(string.Empty, ButtonWidth, Color.white);
            }
        }

        private static void DrawWork(CommanderTable table, SettlerRecord settler)
        {
            DrawJob(table, settler);
            switch (settler.Job)
            {
                case SettlerJob.None:
                    DrawTax(table, settler);
                    break;
                case SettlerJob.Guard:
                    DrawGuard(table, settler);
                    break;
                case SettlerJob.Forester:
                    DrawWorkArea(table, settler);
                    DrawForester(table, settler);
                    break;
                case SettlerJob.Farmer:
                    DrawWorkArea(table, settler);
                    Controls.DrawLine("Ground", "Only ground that is cultivated. The farmer harvests and plants, but does not cultivate");
                    break;
                case SettlerJob.Fisherman:
                    DrawWorkArea(table, settler);
                    Controls.DrawLine("Can catch", FishermanJob.DescribeFish(table));
                    Controls.DrawLine("Bait", "In the own chest, the right one for each fish. Without a choice below, any fish with bait");
                    break;
                case SettlerJob.Miner:
                    MinePanel.Draw(table, settler);
                    break;
                case SettlerJob.Thrall:
                    ThrallPanel.Draw(table, ObjectId.Of(table), settler);
                    break;
                case SettlerJob.Brewer:
                    DrawBrewer(table, settler);
                    break;
                case SettlerJob.Cook:
                    Controls.DrawLine("Kitchen", "Ingredients and wood from the own chest, and the food goes back there. Makes several portions at a time");
                    break;
            }
        }

        private static void DrawJob(CommanderTable table, SettlerRecord settler)
        {
            string explanation = settler.IsOffDuty ? "Back to the job" : "Walks around in the town and talks to the others, without food and pay";
            Controls.DrawLine("Job", () =>
            {
                DropDown.Draw("Job", CityPage.NameOf(settler.Job), s_jobs.Select(CityPage.NameOf).ToList(), ListWidth, choice => Change(table, settler, changed => changed.ChangeJob(s_jobs[choice], Tax.Today)));
                GUILayout.Space(12f);
                bool hasLastJob = settler.LastJob != SettlerJob.None && settler.LastJob != settler.Job;
                Controls.DrawWideText(hasLastJob ? $"Last job: {CityPage.NameOf(settler.LastJob)}" : string.Empty, WindowStyles.Beige);
            }, () =>
            {
                if (settler.Job != SettlerJob.None)
                {
                    Controls.DrawButton(settler.IsOffDuty ? "Start working" : "Stop working", ButtonWidth, () => Change(table, settler, changed => changed.IsOffDuty = !changed.IsOffDuty), explanation);
                }
            });
        }

        private static void DrawTax(CommanderTable table, SettlerRecord settler)
        {
            SettlerBody body = SettlerBody.Of(settler.Id);
            int comfort = body == null ? 1 : body.GetComponent<SettlerMind>().Comfort;
            bool isPaying = Tax.Problem(table, settler) == null;
            Controls.DrawLine("Tax", () => Controls.DrawWideText(Tax.Describe(table, settler, comfort), isPaying ? Color.white : WindowStyles.Orange));
            Controls.DrawLine(string.Empty, $"1 to 10 coins. Only very good food together with much comfort gives close to 10. Comfort now: {comfort}");
        }

        private static void DrawList(string title, string current, IReadOnlyList<string> choices, Action<int> onChosen, Action drawButtons = null)
        {
            Controls.DrawLine(title, () =>
            {
                DropDown.Draw(title, current, choices, ListWidth, onChosen);
                GUILayout.FlexibleSpace();
            }, drawButtons);
        }

        private static void DrawGuard(CommanderTable table, SettlerRecord settler)
        {
            DrawList("Duty", s_dutyNames[(int)settler.Duty], s_dutyNames, choice => Change(table, settler, changed => changed.Duty = s_duties[choice]));
            if (table.Record.HasGuardBows)
            {
                DrawList("Fights with", WeaponChoice.NameFor(settler), WeaponChoice.Names, choice => Change(table, settler, changed => WeaponChoice.Choose(changed, choice)));
            }
            else
            {
                Controls.DrawLine("Fights with", "Close combat. Bows need an upgrade (Research)");
            }

            if (settler.IsArcher)
            {
                Controls.DrawLine("Bow", "In a tool slot. Needs no arrows. The weapon in the main hand is for enemies that come close");
            }

            List<string> styles = s_styles.Where(style => table.Record.HasHealer || style != s_styles[(int)GuardStyle.Healer]).ToList();
            DrawList("Combat style", s_styles[(int)settler.Style], styles, choice => Change(table, settler, changed => changed.Style = (GuardStyle)choice));
            Controls.DrawLine(string.Empty, DescribeStyle(settler.Style));
            if (settler.Duty == GuardDuty.Patrol)
            {
                DrawPatrol(table, settler);
            }
            else
            {
                DrawPost(table, settler);
            }

            bool isPaid = ZNet.instance.GetTimeSeconds() < settler.PaidUntil || SettlersPlugin.Options.GuardPay.Value == 0;
            Controls.DrawLine("Pay", $"{(isPaid ? "Paid for today" : "Not paid")} ({SettlersPlugin.Options.GuardPay.Value} coins each day from the shared chest)");
        }

        private static string DescribeStyle(GuardStyle style)
        {
            switch (style)
            {
                case GuardStyle.Healer:
                    return "Revives dead settlers in 5 seconds when no enemy is near. Fights like Defensive";
                case GuardStyle.Defensive:
                    return "Steps back after each hit, and stays away below 50% health. Archers keep their distance";
                default:
                    return "Stays close to the enemy until it is dead";
            }
        }

        private static void DrawBrewer(CommanderTable table, SettlerRecord settler)
        {
            Controls.DrawLine("Town has", $"{table.Objects.Fermenters.Count()} fermenters, {table.Objects.Beehives.Count()} beehives and birds' nests, {table.Objects.SapExtractors.Count()} sap extractors");
            bool hasChosen = ShareSources.HasChosen(settler, SettlerJob.Brewer);
            Controls.DrawLine("Brewing", () => Controls.DrawWideText(hasChosen ? "Makes the mead bases at the crafting station, and puts them in the fermenters" : "Nothing chosen yet. Give each mead a share in the list below", hasChosen ? Color.white : WindowStyles.Orange));
            Controls.DrawLine(string.Empty, "Uses ingredients, wood and mead bases from the own chest, and puts the mead there");
        }

        private static void DrawPost(CommanderTable table, SettlerRecord settler)
        {
            string withoutPost = settler.Duty == GuardDuty.ProtectSettlers ? "Walks around the town until a settler is attacked" : "Not chosen, walks around the town";
            Controls.DrawLine("Guard post", settler.HasGuardPost ? "Chosen" : withoutPost, () =>
            {
                Controls.DrawButton("Choose post", ButtonWidth, () => CityActions.ChooseGuardPost(table, settler.Id));
                DrawUnselect("Unselect post", settler.HasGuardPost, () => Change(table, settler, changed => changed.HasGuardPost = false));
            });
        }

        private static void DrawPatrol(CommanderTable table, SettlerRecord settler)
        {
            bool hasPlaces = settler.PatrolPlaces.Count > 0;
            Controls.DrawLine("Route", hasPlaces ? $"Between {settler.PatrolPlaces.Count} places" : "Around the edge of the town", () =>
            {
                Controls.DrawButton("Choose places", ButtonWidth, () => CityActions.ChoosePatrol(table, settler.Id));
                if (hasPlaces)
                {
                    Controls.DrawButton("Edge of the town", ButtonWidth, () => Change(table, settler, changed => changed.PatrolPlaces.Clear()));
                }
            });
            DrawList("Pace", s_paces[settler.DoesRunOnPatrol ? 1 : 0], s_paces, choice => Change(table, settler, changed => changed.DoesRunOnPatrol = choice == 1));
        }

        private static void DrawForester(CommanderTable table, SettlerRecord settler)
        {
            DrawList("Trees", s_treeWork[settler.DoesOnlyPlant ? 1 : 0], s_treeWork, choice => Change(table, settler, changed => changed.DoesOnlyPlant = choice == 1));
            Controls.DrawLine("Distance", () => DrawSpacing(table, settler));
        }

        /// <summary>The slider has 100 steps, and half a metre is exact enough.</summary>
        private static void DrawSpacing(CommanderTable table, SettlerRecord settler)
        {
            const float stepsInMetre = 100f / LargestTreeSpacing;
            int steps = Mathf.RoundToInt(settler.TreeSpacing * stepsInMetre);
            float wanted = Mathf.Round(Controls.DrawSlider(steps, ListWidth) / stepsInMetre * 2f) * 0.5f;
            GUILayout.Space(12f);
            Controls.DrawWideText(settler.TreeSpacing <= 0f ? "Normal distance between trees" : $"{settler.TreeSpacing:0.#} m more between trees than normal", Color.white);
            if (!Mathf.Approximately(wanted, settler.TreeSpacing))
            {
                settler.TreeSpacing = wanted;
                table.Save();
            }
        }

        private static void DrawWorkArea(CommanderTable table, SettlerRecord settler)
        {
            AreaRectangle area = settler.WorkArea;
            Controls.DrawLine("Work area", area.IsEmpty ? "Not chosen" : $"{area.Width:0} x {area.Length:0} m ({area.Size:0} m²)", () =>
            {
                DrawSameArea(table, settler);
                Controls.DrawButton(area.IsEmpty ? "Choose area" : "Change area", ButtonWidth, () => CityActions.ChooseWorkArea(table, settler.Id));
                if (!area.IsEmpty)
                {
                    Controls.DrawButton("Show area", ButtonWidth, () => Reveals.ShowWorkArea(table, settler.Id));
                }
            });
        }

        /// <summary>Settlers with the same job can share an area.</summary>
        private static void DrawSameArea(CommanderTable table, SettlerRecord settler)
        {
            List<SettlerRecord> others = table.Record.Settlers.Where(other => other.Id != settler.Id && other.Job == settler.Job && !other.WorkArea.IsEmpty).ToList();
            if (others.Count > 0)
            {
                DropDown.Draw("Same area", "Copy existing NPC area", others.Select(other => other.Name).ToList(), 250f, choice => Change(table, settler, changed => changed.WorkArea = others[choice].WorkArea));
            }
        }

        private void Dismiss(CommanderTable table, long settlerId, bool isSure)
        {
            _dismissing = isSure ? 0L : settlerId;
            if (isSure)
            {
                table.Dismiss(settlerId);
            }
        }
    }
}
