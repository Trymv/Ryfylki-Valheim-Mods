using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Raids;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The ways to travel, what the professions may use and how well they work, and the bosses that open all that.</summary>
    internal sealed class ResearchPage
    {
        private const float NameWidth = 160f;
        private const float ButtonWidth = 110f;

        private static readonly Dictionary<SettlerJob, string> s_uses = new Dictionary<SettlerJob, string>
        {
            [SettlerJob.Miner] = "What the miners can dig:\nLevel 1: stone\nLevel 2: copper and tin\nLevel 3: iron\nLevel 4: silver\nLevel 5: nothing new\nLevel 6: giant brains (soft tissue)\nLevel 7: flametal\nLevel 8: gold",
            [SettlerJob.Gatherer] = "Each level opens the plants of one more biome",
            [SettlerJob.Hunter] = "Each level opens the animals of one more biome.\nStronger animals also need a stronger bow",
            [SettlerJob.Fisherman] = "Each level opens the fish of one more biome.\nThe ocean is always open",
        };

        public void Draw(Player player, CommanderTable table)
        {
            Controls.DrawPanel("Travel", () => DrawTravel(player, table), () => Controls.DrawText("For mines far away. Also paid from the chests in the town", WindowStyles.Beige));
            Controls.DrawPanel("Biomes", () => Research.ProfessionsWithLevels.ToList().ForEach(job => DrawLevels(player, table, job)), () => Controls.DrawText("What each profession may bring home. Also paid from the chests in the town", WindowStyles.Beige));
            Controls.DrawPanel("Efficiency", () => Research.Professions.ToList().ForEach(job => DrawEfficiency(player, table, job)), () => Controls.DrawText("More out of each work. Also paid from the chests in the town", WindowStyles.Beige));
            Controls.DrawPanel("Combat and defence", () => DrawCombat(player, table), () => Controls.DrawText("Also paid from the chests in the town", WindowStyles.Beige));
            Controls.DrawPanel("Town", () => DrawTown(player, table), () => Controls.DrawText("Also paid from the chests in the town", WindowStyles.Beige));
            Controls.DrawPanel("Bosses", () => ResearchTiers.All.ToList().ForEach(DrawBoss));
        }

        private static void DrawTravel(Player player, CommanderTable table)
        {
            int level = table.Record.TravelLevel;
            TravelTier current = TravelTiers.At(level);
            Controls.DrawLine("Now", () =>
            {
                Controls.DrawStars(level, TravelTiers.Highest);
                Controls.DrawWideText($"{current.Name}: {Describe(current)}", Color.white);
            });
            if (level == TravelTiers.Highest)
            {
                return;
            }

            TravelTier next = TravelTiers.At(level + 1);
            string problem = Research.RaiseTravelProblem(table);
            Controls.DrawLine("Next", () =>
            {
                Controls.DrawWideText($"{next.Name}: {Describe(next)}", WindowStyles.Beige);
                Controls.ExplainLast(DescribeAll());
            });
            Controls.DrawLine("Cost", () =>
            {
                Controls.DrawCost(next.Cost, part => TownPurse.CanPay(player, table, part));
                Controls.DrawWideText(problem ?? string.Empty, WindowStyles.Orange);
            }, () =>
            {
                GUI.enabled = problem == null && next.Cost.All(part => TownPurse.CanPay(player, table, part));
                Controls.DrawButton("Upgrade", ButtonWidth, () => CityActions.RaiseTravel(player, table), DescribeAll());
                GUI.enabled = true;
            });
        }

        private static string Describe(TravelTier tier)
        {
            string range = tier.IsWholeMap ? "the whole map" : $"up to {tier.Range:0} m";
            return $"{range}, {tier.LossForKilometre * 100f:0.#}% of the day lost for each 1000 m";
        }

        private static string DescribeAll() => string.Join("\n", TravelTiers.All.Skip(1).Select(tier => $"{tier.Name}: {(tier.IsWholeMap ? "whole map" : $"{tier.Range:0} m")}"));

        private static void DrawLevels(Player player, CommanderTable table, SettlerJob job)
        {
            int level = table.Record.LevelOf(job);
            string problem = Research.RaiseProblem(table, job);
            IReadOnlyList<(string Item, int Amount)> cost = level < ResearchTiers.Highest ? ProfessionCosts.ForLevel(job.ToString(), level + 1) : null;
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), job.ToString(), (level, ResearchTiers.Highest), problem, $"Next: {ResearchTiers.At(level + 1).Biome}", s_uses[job], cost, () => CityActions.RaiseProfession(player, table, job));
        }

        private static void DrawEfficiency(Player player, CommanderTable table, SettlerJob job)
        {
            int rank = table.Record.EfficiencyOf(job);
            bool isHighest = rank >= ProfessionCosts.HighestEfficiency;
            IReadOnlyList<(string Item, int Amount)> cost = isHighest ? null : ProfessionCosts.ForEfficiency(job.ToString(), rank + 1);
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), job.ToString(), (rank, ProfessionCosts.HighestEfficiency), null, DescribeRank(table, job, rank), $"Each star: {DescribeRank(table, job, 1)}", cost, () => CityActions.RaiseEfficiency(player, table, job));
        }

        private static void DrawCombat(Player player, CommanderTable table)
        {
            DrawArmour(player, table);
            DrawDamage(player, table);
            DrawStamina(player, table);
            DrawHealer(player, table);
            DrawTactics(player, table);
            DrawTrollTactics(player, table);
            DrawBallistas(player, table);
            DrawDoors(player, table);
            DrawDefensiveMeasures(player, table);
        }

        private static void DrawArmour(Player player, CommanderTable table)
        {
            const float percent = 100f;
            int level = table.Record.ArmourLevel;
            IReadOnlyList<(string Item, int Amount)> cost = level >= UpgradeCosts.HighestSmith ? null : UpgradeCosts.ForArmour(level + 1);
            string tooltip = $"For everybody in the town, guards and thralls too. Without research their armour is worth {WorkMath.ArmourShare(0) * percent:0}% of what it says. Each star adds {(WorkMath.ArmourShare(1) - WorkMath.ArmourShare(0)) * percent:0}%";
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Armour", (level, UpgradeCosts.HighestSmith), null, $"Armour is worth {WorkMath.ArmourShare(level) * percent:0}%", tooltip, cost, () => CityActions.RaiseArmour(player, table));
        }

        private static void DrawDamage(Player player, CommanderTable table)
        {
            const float percent = 100f;
            int level = table.Record.DamageLevel;
            IReadOnlyList<(string Item, int Amount)> cost = level >= UpgradeCosts.HighestSmith ? null : UpgradeCosts.ForDamage(level + 1);
            string tooltip = $"For everybody in the town, guards and thralls too. Each star: +{SettlersPlugin.Options.ResearchBonus.Value * percent:0}% damage";
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Damage", (level, UpgradeCosts.HighestSmith), null, $"+{(Research.DamageOf(table) - 1f) * percent:0}% damage", tooltip, cost, () => CityActions.RaiseDamage(player, table));
        }

        private static string DescribeRank(CommanderTable table, SettlerJob job, int rank)
        {
            float bonus = SettlersPlugin.Options.ResearchBonus.Value;
            if (job == SettlerJob.Cook)
            {
                return $"{(1f - WorkMath.CraftTime(rank, bonus)) * 100f:0}% less craft time";
            }

            return $"+{rank * bonus * 100f:0}% more resources";
        }

        private static void DrawStamina(Player player, CommanderTable table)
        {
            int rank = table.Record.StaminaLevel;
            IReadOnlyList<(string Item, int Amount)> cost = rank >= UpgradeCosts.HighestStamina ? null : UpgradeCosts.ForStamina(rank + 1);
            string now = $"{WorkMath.StaminaOf(rank):0}, {WorkMath.StaminaRegain(rank):0.#} back each second";
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Stamina", (rank, UpgradeCosts.HighestStamina), null, now, "For guards and thralls. Each attack costs 10. Those without any keep away for a while. Each star: 25 more stamina, and it comes back 10% faster", cost, () => CityActions.RaiseStamina(player, table));
        }

        private static void DrawTactics(Player player, CommanderTable table)
        {
            bool isKnown = table.Record.HasBruteTactics;
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Berserker Tactics", (isKnown ? 1 : 0, 1), null, "Dodge the slam, and shoot from far away", "Everybody who fights a Fuling Berserker runs away from the great slam. Those with a bow or crossbow in a tool slot keep away and shoot, the others hit it from behind when they can, or wait for the slam and hit afterwards", isKnown ? null : UpgradeCosts.BruteTactics, () => CityActions.UnlockBruteTactics(player, table));
        }

        private static void DrawTrollTactics(Player player, CommanderTable table)
        {
            bool isKnown = table.Record.HasTrollTactics;
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Troll Tactics", (isKnown ? 1 : 0, 1), null, "Dodge the slam and the tree trunk, and shoot from far away", "Everybody who fights a troll runs away from the slam and the tree trunk. Those with a bow or crossbow in a tool slot keep away and shoot, the others hit it from behind when they can, or after each heavy attack", isKnown ? null : UpgradeCosts.TrollTactics, () => CityActions.UnlockTrollTactics(player, table));
        }

        private static void DrawHealer(Player player, CommanderTable table)
        {
            bool isKnown = table.Record.HasHealer;
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Healer", (isKnown ? 1 : 0, 1), null, "Guards can revive the dead", "Then choose the combat style Healer on the page of a guard. Healers revive dead settlers in 5 seconds when no enemy is near", isKnown ? null : UpgradeCosts.Healer, () => CityActions.UnlockHealer(player, table));
        }

        private static void DrawBallistas(Player player, CommanderTable table)
        {
            bool isKnown = table.Record.HasBallistaDefence;
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), BallistaDefence.Title, (isKnown ? 1 : 0, 1), null, "Never shoot players and settlers", "The ballistas in the town no longer aim at players, settlers and tame animals, and their bolts do not hurt them", isKnown ? null : UpgradeCosts.BallistaDefence, () => CityActions.UnlockBallistaDefence(player, table));
        }

        private static void DrawDoors(Player player, CommanderTable table)
        {
            int level = DefensiveMeasures.Doors.Rank;
            IReadOnlyList<(string Item, int Amount)> cost = level >= UpgradeCosts.HighestDoors ? null : UpgradeCosts.ForDoors(level + 1);
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Reinforced Doors", (level, UpgradeCosts.HighestDoors), null, DescribeDoors(level), $"More health for all doors and gates that players built, everywhere in this world. Counts for all towns. Each star: {DescribeDoors(1)}", cost, () => CityActions.RaiseDoors(player, table, level + 1));
        }

        private static void DrawDefensiveMeasures(Player player, CommanderTable table)
        {
            int level = DefensiveMeasures.Buildings.Rank;
            IReadOnlyList<(string Item, int Amount)> cost = level >= UpgradeCosts.HighestDefensiveMeasures ? null : UpgradeCosts.ForDefensiveMeasures(level + 1);
            string tooltip = $"More health for everything that players built, everywhere in this world, except doors and gates. Counts for all towns. Each star: {DescribeDefensiveMeasures(1)}";
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Defensive Measures", (level, UpgradeCosts.HighestDefensiveMeasures), null, DescribeDefensiveMeasures(level), tooltip, cost, () => CityActions.RaiseDefensiveMeasures(player, table, level + 1));
        }

        private static string DescribeDefensiveMeasures(int level)
        {
            const float percent = 100f;
            return $"Buildings +{(DoorStrength.BuildingFactor(level) - 1f) * percent:0}% health";
        }

        private static string DescribeDoors(int level)
        {
            const float percent = 100f;
            return $"Wood +{(DoorStrength.HealthFactor(level, true) - 1f) * percent:0}%, metal and stone +{(DoorStrength.HealthFactor(level, false) - 1f) * percent:0}%";
        }

        private static void DrawTown(Player player, CommanderTable table)
        {
            CityRecord record = table.Record;
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Landnám", (record.HasLandnam ? 1 : 0, 1), null, "The town can be twice as large", $"Landnám is the Norse word for taking new land. Doubles the largest area at every town level. Now: {record.Limits.LargestSize:0} m². Afterwards choose a larger area on the General page", record.HasLandnam ? null : UpgradeCosts.Landnam, () => CityActions.UnlockLandnam(player, table));
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Veizla", (record.HasVeizla ? 1 : 0, 1), null, $"Room for {CityLevel.MoreSettlers} more settlers", $"Veizla was the great feast that a jarl gave to win people. {CityLevel.MoreSettlers} more settlers can live in the town at every town level. Now: {record.Limits.MostSettlers}. You still hire them as usual", record.HasVeizla ? null : UpgradeCosts.Veizla, () => CityActions.UnlockVeizla(player, table));
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Bows", (record.HasGuardBows ? 1 : 0, 1), null, "Guards and thralls can fight with a bow", "Then choose the bow on the page of a guard or thrall", record.HasGuardBows ? null : UpgradeCosts.GuardBows, () => CityActions.UnlockGuardBows(player, table));
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Scout", (record.HasScout ? 1 : 0, 1), null, "Warns 5 min before a raid", "Shows a warning on the General page, and lets you build a Warning Bell that rings in the whole town", record.HasScout ? null : UpgradeCosts.Scout, () => CityActions.UnlockScout(player, table));
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), CallToArms.Title, (record.HasCallToArms ? 1 : 0, 1), record.HasScout ? null : "Needs Scout first", "Everybody fights in a raid", DescribeCall(), record.HasCallToArms ? null : UpgradeCosts.CallToArms, () => CityActions.UnlockCallToArms(player, table));
            int rank = PortalPermits.Rank;
            bool isHighest = rank >= PortalTiers.Highest;
            string next = isHighest ? "Everything may go through" : $"Next: {PortalTiers.At(rank + 1).Title}";
            DrawUpgrade(part => TownPurse.CanPay(player, table, part), "Portals", (rank, PortalTiers.Highest), Research.RaisePortalProblem(rank + 1), next, DescribePortals(rank), isHighest ? null : PortalTiers.At(rank + 1).Cost, () => CityActions.RaisePortals(player, table, rank + 1));
        }

        private static string DescribeCall()
        {
            return $"During a raid or with enemies in the town, on the General page or with Shift + E at the Warning Bell. The town must have such a bell, which then rings. Settlers and thralls with a weapon join the guards, and all of them get {SettlersPlugin.Options.ArmsHealth.Value:0} more health and {SettlersPlugin.Options.ArmsDamage.Value * 100f:0}% more damage. For {ArmsRules.Describe(ArmsRules.SecondsOfFight)} min, and then not for {ArmsRules.Describe(ArmsRules.SecondsOfRest)} min";
        }

        private static string DescribePortals(int rank)
        {
            IEnumerable<string> lines = Enumerable.Range(1, PortalTiers.Highest).Select(tier => $"{(tier <= rank ? "Open" : "Closed")}: {PortalTiers.At(tier).Title}");
            return "What may go through portals, for all players of this world:\n" + string.Join("\n", lines);
        }

        /// <param name="canPay">For one part of the cost.</param>
        /// <param name="problem">Why it cannot be upgraded now, or null.</param>
        /// <param name="cost">Null when there is nothing more to buy.</param>
        private static void DrawUpgrade(System.Func<(string Item, int Amount), bool> canPay, string name, (int Now, int Most) stars, string problem, string text, string tooltip, IReadOnlyList<(string Item, int Amount)> cost, System.Action onPressed)
        {
            GUILayout.BeginHorizontal(WindowStyles.Row);
            Controls.DrawText(name, NameWidth, Color.white);
            Controls.ExplainLast(tooltip);
            Controls.DrawStars(stars.Now, stars.Most);
            Controls.DrawWideText(problem ?? text, problem == null ? WindowStyles.Beige : WindowStyles.Orange);
            if (cost != null)
            {
                Controls.DrawCost(cost, canPay);
                GUI.enabled = problem == null && cost.All(canPay);
                Controls.DrawButton("Upgrade", ButtonWidth, onPressed, tooltip);
                GUI.enabled = true;
            }

            GUILayout.EndHorizontal();
        }

        private static void DrawBoss(ResearchTier tier)
        {
            bool isDead = Research.IsBossDead(tier);
            GUILayout.BeginHorizontal();
            Controls.DrawText($"Level {tier.Level}", NameWidth, WindowStyles.Beige);
            Controls.DrawText(tier.Biome, 160f, Color.white);
            Controls.DrawText($"Town level {tier.TownLevel}", 160f, WindowStyles.Beige);
            Controls.DrawWideText($"{Research.BossName(tier)}: {(isDead ? "dead" : "still alive")}", isDead ? WindowStyles.Green : WindowStyles.Orange);
            GUILayout.EndHorizontal();
        }
    }
}
