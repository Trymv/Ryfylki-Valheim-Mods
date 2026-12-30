using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>
    /// What a tree gives with its trunk and all its logs. Foresters get this at once: rolling logs would damage houses and
    /// other settlers.
    /// </summary>
    internal static class TreeLoot
    {
        /// <summary>Against a broken mod with logs that split into themselves.</summary>
        private const int MostSplits = 4;

        /// <summary>Of the standing tree, and of each log on the ground.</summary>
        public static IEnumerable<float> HealthOfParts(TreeBase tree) => new[] { tree.m_health }.Concat(LogsOf(tree.m_logPrefab, MostSplits).Select(log => log.m_health));

        public static int ToolTierOf(TreeBase tree) => Mathf.Max(tree.m_minToolTier, LogsOf(tree.m_logPrefab, MostSplits).Select(log => log.m_minToolTier).DefaultIfEmpty(0).Max());

        public static void AddTo(Dictionary<string, int> carried, TreeBase tree, SaplingKind kind)
        {
            Goods.AddDrops(carried, tree.m_dropWhenDestroyed, kind?.Seed);
            foreach (TreeLog log in LogsOf(tree.m_logPrefab, MostSplits))
            {
                Goods.AddDrops(carried, log.m_dropWhenDestroyed);
            }

            if (kind != null)
            {
                Goods.Add(carried, kind.Seed.name, TreeKinds.RollSeeds());
            }
        }

        /// <summary>The first log and all the smaller ones it splits into.</summary>
        private static IEnumerable<TreeLog> LogsOf(GameObject logPrefab, int splitsLeft)
        {
            TreeLog log = logPrefab == null ? null : logPrefab.GetComponent<TreeLog>();
            if (log == null || splitsLeft == 0)
            {
                return Enumerable.Empty<TreeLog>();
            }

            IEnumerable<TreeLog> smaller = log.m_subLogPoints.SelectMany(_ => LogsOf(log.m_subLogPrefab, splitsLeft - 1));
            return new[] { log }.Concat(smaller);
        }
    }
}
