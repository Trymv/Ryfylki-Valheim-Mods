using System.Collections.Generic;
using RyfylkiUI.Common;
using UnityEngine;

namespace RyfylkiUI.Display
{
    /// <summary>What helps you in one row below the bars, and what harms you in the next.</summary>
    internal static class EffectRows
    {
        private const float GapToBars = 8f;
        private const float GapBetweenRows = 6f;
        private const int CellsPerLine = 8;

        private static readonly List<StatusEffect> s_effects = new List<StatusEffect>();
        private static readonly List<StatusEffect> s_good = new List<StatusEffect>();
        private static readonly List<StatusEffect> s_bad = new List<StatusEffect>();
        private static readonly List<EffectCell> s_goodCells = new List<EffectCell>();
        private static readonly List<EffectCell> s_badCells = new List<EffectCell>();
        private static RectTransform s_area;

        /// <summary>How far below the top of the screen the rows end.</summary>
        public static float Bottom { get; private set; }

        public static void Make(RectTransform screen)
        {
            s_goodCells.Clear();
            s_badCells.Clear();
            s_area = GamePanels.MakeArea(screen, "RyfylkiEffects", new Rect(StatusBars.LeftEdge, 0f, 0f, 0f));
        }

        public static void Update(Player player, float top)
        {
            float size = UiPlugin.Options.BuffIconSize.Value;
            s_area.localScale = new Vector3(size, size, 1f);
            s_area.anchoredPosition = new Vector2(StatusBars.LeftEdge, -top - GapToBars);
            Sort(player);
            float nextTop = ShowRow(s_good, s_goodCells, 0f);
            nextTop = ShowRow(s_bad, s_badCells, nextTop);
            Bottom = top + GapToBars + (nextTop * size);
        }

        private static void Sort(Player player)
        {
            s_effects.Clear();
            s_good.Clear();
            s_bad.Clear();
            player.GetSEMan().GetHUDStatusEffects(s_effects);
            foreach (StatusEffect effect in s_effects)
            {
                (EffectKinds.IsBad(effect) ? s_bad : s_good).Add(effect);
            }
        }

        /// <summary>Gives the top of the next row back.</summary>
        private static float ShowRow(List<StatusEffect> effects, List<EffectCell> cells, float top)
        {
            while (cells.Count < effects.Count)
            {
                cells.Add(new EffectCell(s_area));
            }

            float lineTop = top;
            float lineHeight = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                if (i % CellsPerLine == 0)
                {
                    lineTop += lineHeight;
                    lineHeight = 0f;
                }

                lineHeight = Mathf.Max(lineHeight, cells[i].Show(i < effects.Count ? effects[i] : null, new Vector2(i % CellsPerLine * EffectCell.Step, lineTop)));
            }

            return effects.Count == 0 ? top : lineTop + lineHeight + GapBetweenRows;
        }
    }
}
