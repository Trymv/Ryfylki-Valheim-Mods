using BepInEx.Configuration;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>The height that the player has chosen for the next scaffolding or ladder, and what it costs.</summary>
    internal static class PieceHeights
    {
        public const float Smallest = 1f;
        public const float Step = 0.5f;

        /// <summary>Protects against 2.0000001 metres costing three wood.</summary>
        private const float RoundingError = 0.001f;

        /// <summary>Used while a job of the mod places scaffoldings of other heights than the chosen one.</summary>
        public static float? HeightOfJob { get; set; }

        private static BuildableOptions Options => BuildablesPlugin.Options;

        public static float Chosen(AdjustableKind kind) => HeightOfJob ?? Mathf.Clamp(Setting(kind).Value, Smallest, Highest(kind));

        public static bool Change(AdjustableKind kind, int steps)
        {
            float before = Chosen(kind);
            Setting(kind).Value = Mathf.Clamp(before + (steps * Step), Smallest, Highest(kind));
            return !Mathf.Approximately(before, Chosen(kind));
        }

        public static int CostOf(AdjustableKind kind, float height)
        {
            bool isScaffold = kind == AdjustableKind.Scaffold;
            float metreCost = isScaffold ? Options.ScaffoldMetreCost.Value : Options.LadderCost.Value;
            int fixedCost = isScaffold ? Options.ScaffoldCost.Value : 0;
            return fixedCost + Mathf.CeilToInt((height * metreCost) - RoundingError);
        }

        private static float Highest(AdjustableKind kind) => kind == AdjustableKind.Scaffold ? Options.HighestScaffold.Value : Options.HighestLadder.Value;

        private static ConfigEntry<float> Setting(AdjustableKind kind) => kind == AdjustableKind.Scaffold ? Options.ScaffoldHeight : Options.LadderHeight;
    }
}
