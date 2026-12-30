using HarmonyLib;
using RyfylkiUI.Common;
using UnityEngine;

namespace RyfylkiUI.Display
{
    /// <summary>Health, stamina and Eitr in the upper left corner. All three always have the same size, however much you can have.</summary>
    internal static class StatusBars
    {
        private const float Left = 36f;
        private const float Top = 34f;
        private const float Step = 34f;
        private static readonly Color s_healthColor = new Color(0.86f, 0.24f, 0.2f);
        private static readonly Color s_staminaColor = new Color(0.16f, 0.68f, 0.42f);
        private static readonly Color s_eitrColor = new Color(0.2f, 0.52f, 0.9f);

        private static RectTransform s_area;
        private static StatusBar s_health;
        private static StatusBar s_stamina;
        private static StatusBar s_eitr;

        /// <summary>How far below the top of the screen the next thing can stand.</summary>
        public static float Bottom { get; private set; }

        public static float LeftEdge => Left;

        public static void Make(RectTransform screen)
        {
            s_area = GamePanels.MakeArea(screen, "RyfylkiBars", new Rect(Left, Top, StatusBar.Width, Step * 3f));
            s_health = new StatusBar(s_area, "Health", s_healthColor, 0f);
            s_stamina = new StatusBar(s_area, "Stamina", s_staminaColor, Step);
            s_eitr = new StatusBar(s_area, "Eitr", s_eitrColor, Step * 2f);
        }

        public static void Update(Player player)
        {
            float size = UiPlugin.Options.BarSize.Value;
            s_area.localScale = new Vector3(size, size, 1f);
            s_health.Show(player.GetHealth(), player.GetMaxHealth());
            s_stamina.Show(player.GetStamina(), player.GetMaxStamina());
            bool isEitrShown = player.GetMaxEitr() > 0f || !UiPlugin.Options.HideEmptyEitr.Value;
            s_eitr.SetShown(isEitrShown);
            if (isEitrShown)
            {
                s_eitr.Show(player.GetEitr(), player.GetMaxEitr());
            }

            Bottom = Top + (Step * (isEitrShown ? 3f : 2f) * size);
        }

        [HarmonyPatch(typeof(Hud), nameof(Hud.FlashHealthBar))]
        internal static class HealthFlashPatch
        {
            private static void Postfix() => s_health?.Flash();
        }

        /// <summary>The game calls this when you try something without enough stamina.</summary>
        [HarmonyPatch(typeof(Hud), nameof(Hud.StaminaBarEmptyFlash))]
        internal static class StaminaFlashPatch
        {
            private static void Postfix() => s_stamina?.Flash();
        }

        [HarmonyPatch(typeof(Hud), nameof(Hud.EitrBarEmptyFlash))]
        internal static class EitrFlashPatch
        {
            private static void Postfix() => s_eitr?.Flash();
        }
    }
}
