using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>What the professions of a town may do, from the levels that the player bought and the bosses that are dead.</summary>
    internal static class Research
    {
        /// <summary>Those whose work can be made more efficient.</summary>
        public static readonly IReadOnlyList<SettlerJob> Professions = new[]
        {
            SettlerJob.Miner, SettlerJob.Gatherer, SettlerJob.Hunter, SettlerJob.Fisherman, SettlerJob.Forester, SettlerJob.Farmer, SettlerJob.Cook, SettlerJob.Brewer,
        };

        /// <summary>Those that need a level for each biome.</summary>
        public static readonly IReadOnlyList<SettlerJob> ProfessionsWithLevels = Professions.Where(job => ProfessionCosts.HasLevels(job.ToString())).ToList();

        /// <summary>Places without a boss, such as the ocean, have no limits.</summary>
        private static readonly IReadOnlyList<(int Level, Heightmap.Biome Biome)> s_biomes = new[]
        {
            (1, Heightmap.Biome.Meadows),
            (2, Heightmap.Biome.BlackForest),
            (3, Heightmap.Biome.Swamp),
            (4, Heightmap.Biome.Mountain),
            (5, Heightmap.Biome.Plains),
            (6, Heightmap.Biome.Mistlands),
            (7, Heightmap.Biome.AshLands),
            (8, Heightmap.Biome.DeepNorth),
        };

        public static bool IsBossDead(ResearchTier tier)
        {
            Character boss = BossOf(tier);
            return boss == null || string.IsNullOrEmpty(boss.m_defeatSetGlobalKey) || ZoneSystem.instance.GetGlobalKey(boss.m_defeatSetGlobalKey);
        }

        public static string BossName(ResearchTier tier)
        {
            Character boss = BossOf(tier);
            string name = boss == null ? string.Empty : Localization.instance.Localize(boss.m_name);

            // The game shows a name without a translation in brackets.
            return name.Length == 0 || name.StartsWith("[") ? $"The boss of the {tier.Biome}" : name;
        }

        /// <returns>1 without any upgrade, and more for each level.</returns>
        public static float DamageOf(ITown town) => 1f + town.Record.DamageLevel * SettlersPlugin.Options.ResearchBonus.Value;

        /// <returns>1 for a profession that was never made more efficient, and more for each rank.</returns>
        public static float BonusOf(ITown town, SettlerJob job) => 1f + town.Record.EfficiencyOf(job) * SettlersPlugin.Options.ResearchBonus.Value;

        /// <returns>How much more a settler brings home. 1 for those who bring nothing.</returns>
        public static float YieldOf(ITown town, SettlerJob job) => job == SettlerJob.Cook || IsFighter(job) ? 1f : BonusOf(town, job);

        /// <returns>The share of the normal time that a cook needs.</returns>
        public static float CraftTimeOf(ITown town) => WorkMath.CraftTime(town.Record.EfficiencyOf(SettlerJob.Cook), SettlersPlugin.Options.ResearchBonus.Value);

        public static bool IsFighter(SettlerJob job) => job == SettlerJob.Guard || job == SettlerJob.Thrall;

        /// <returns>Whether players of this town can already bring it, or null when nothing stops them.</returns>
        public static bool IsOpen(CommanderTable table, SettlerJob job, Heightmap.Biome biomes) => ProblemOf(table, job, biomes) == null;

        /// <returns>Why the next things cannot be allowed through portals, or null.</returns>
        public static string RaisePortalProblem(int next) => next > PortalTiers.Highest ? "Highest level" : BossProblem(ResearchTiers.At(PortalTiers.At(next).BiomeLevel));

        /// <summary>The level of the first biome where something lives or grows. 1 when that place has no boss.</summary>
        public static int LowestLevelOf(Heightmap.Biome biomes) => LevelsOf(biomes).DefaultIfEmpty(1).Min();

        /// <param name="biomes">Where the settler can find it. One of them is enough.</param>
        /// <returns>Why the settlers may not bring it yet, or null.</returns>
        public static string ProblemOf(CommanderTable table, SettlerJob job, Heightmap.Biome biomes)
        {
            Heightmap.Biome withBoss = s_biomes.Aggregate(Heightmap.Biome.None, (all, known) => all | known.Biome);
            if ((biomes & ~withBoss) != 0)
            {
                return null;
            }

            List<string> problems = LevelsOf(biomes).Select(level => ProblemOf(table, job, level)).ToList();
            return problems.Contains(null) ? null : problems.FirstOrDefault();
        }

        public static string LevelProblem(CommanderTable table, SettlerJob job, int level) => table.Record.LevelOf(job) >= level ? null : $"Needs {job} level {level} (Research)";

        /// <returns>Why the profession cannot get its next level, or null.</returns>
        public static string RaiseProblem(CommanderTable table, SettlerJob job)
        {
            int level = table.Record.LevelOf(job);
            if (level >= ResearchTiers.Highest)
            {
                return "Highest level";
            }

            ResearchTier next = ResearchTiers.At(level + 1);
            return BossProblem(next) ?? (table.Record.Level < next.TownLevel ? $"Needs town level {next.TownLevel}" : null);
        }

        /// <returns>Why nobody can travel so far yet, or null.</returns>
        public static string TravelProblem(CommanderTable table, float distance)
        {
            TravelTier needed = TravelTiers.For(distance);
            return table.Record.TravelLevel >= needed.Level ? null : $"Needs the travel upgrade {needed.Name} (Research)";
        }

        /// <returns>Why the next way to travel cannot be bought, or null.</returns>
        public static string RaiseTravelProblem(CommanderTable table)
        {
            int next = table.Record.TravelLevel + 1;
            return next > TravelTiers.Highest ? "Highest level" : BossProblem(ResearchTiers.At(next));
        }

        private static string ProblemOf(CommanderTable table, SettlerJob job, int level) => BossProblem(ResearchTiers.At(level)) ?? LevelProblem(table, job, level);

        private static string BossProblem(ResearchTier tier) => SettlersPlugin.Options.MustBossesDie.Value && !IsBossDead(tier) ? $"{BossName(tier)} must be dead first" : null;

        private static IEnumerable<int> LevelsOf(Heightmap.Biome biomes) => s_biomes.Where(known => (biomes & known.Biome) != 0).Select(known => known.Level);

        private static Character BossOf(ResearchTier tier)
        {
            GameObject boss = ZNetScene.instance.GetPrefab(tier.Boss);
            return boss == null ? null : boss.GetComponent<Character>();
        }
    }
}
