using BepInEx.Configuration;
using RyfylkiQualityOfLife.Combat;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Farming
{
    /// <summary>
    /// The menu for the cultivator: one plant or an area, and the size of the area. It only uses the wheel together with
    /// the menu key, so turning in small steps with Building Tools (H) keeps Shift and Ctrl.
    /// </summary>
    internal static class PlantMenu
    {
        private const float BoxWidth = 190f;
        private const float BoxHeight = 54f;
        private const float Gap = 8f;

        public static bool IsOpen { get; private set; }

        public static void Update(Player player)
        {
            IsOpen = PlantGrid.IsHoldingPlant && !ToolWheel.IsOpen && MenuKey.IsHeld && Keys.CanPlay(player);
            int step = IsOpen ? ScrollWheel.ReadStep() : 0;
            if (step == 0)
            {
                return;
            }

            if (Keys.IsShiftHeld)
            {
                ChangeSize(QualityOfLifePlugin.Options.PlantColumns, step);
            }
            else if (Keys.IsCtrlHeld)
            {
                ChangeSize(QualityOfLifePlugin.Options.PlantRows, step);
            }
            else
            {
                PlantGrid.IsAreaChosen = !PlantGrid.IsAreaChosen;
            }
        }

        public static void Draw()
        {
            if (!IsOpen)
            {
                return;
            }

            QualityOptions options = QualityOfLifePlugin.Options;
            float left = (GuiTools.Width - (2f * BoxWidth) - Gap) * 0.5f;
            const float top = GuiTools.DesignHeight * 0.66f;
            DrawChoice(new Rect(left, top, BoxWidth, BoxHeight), "One plant", !PlantGrid.IsAreaChosen);
            DrawChoice(new Rect(left + BoxWidth + Gap, top, BoxWidth, BoxHeight), $"Area {options.PlantColumns.Value} x {options.PlantRows.Value}", PlantGrid.IsAreaChosen);
            string key = options.ToolWheelKey.Value.ToString();
            string help = $"{key} + scroll: choose     {key} + Shift + scroll: width     {key} + Ctrl + scroll: depth";
            GuiTools.DrawText(new Rect(0f, top + BoxHeight + 6f, GuiTools.Width, 26f), help, 17, GuiTools.Orange);
        }

        /// <summary>The setting itself keeps the number inside its limits.</summary>
        private static void ChangeSize(ConfigEntry<int> size, int step)
        {
            PlantGrid.IsAreaChosen = true;
            size.Value += step;
        }

        private static void DrawChoice(Rect area, string text, bool isChosen)
        {
            GuiTools.Fill(area, isChosen ? new Color(0.75f, 0.45f, 0.1f, 0.85f) : new Color(0f, 0f, 0f, 0.6f));
            GuiTools.DrawText(area, text, 20, Color.white);
        }
    }
}
