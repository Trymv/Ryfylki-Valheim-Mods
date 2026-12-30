using RyfylkiUI.Common;
using UnityEngine;

namespace RyfylkiUI.Display
{
    /// <summary>What this mod shows while you play. It stands on the same sheet as the parts of the game, so it hides together with them.</summary>
    internal static class OwnScreen
    {
        private static Hud s_hud;
        private static RectTransform s_area;

        public static void Update(Hud hud, Player player)
        {
            if (s_hud != hud)
            {
                s_hud = hud;
                Make(hud);
            }

            bool isOwnLook = UiPlugin.Options.OwnDisplay.Value;
            s_area.gameObject.SetActive(isOwnLook);
            HideGameParts(hud, isOwnLook);
            MessagePlace.Update(isOwnLook);
            if (isOwnLook)
            {
                StatusBars.Update(player);
                EffectRows.Update(player, StatusBars.Bottom);
                CornerDisplay.Update(hud, player);
            }

            QuickBar.Update(hud);
            MapPlace.Update();
        }

        private static void Make(Hud hud)
        {
            s_area = UiParts.MakeArea(hud.m_rootObject.transform, "RyfylkiScreen");
            UiParts.Fill(s_area);
            s_area.SetAsFirstSibling();
            StatusBars.Make(s_area);
            EffectRows.Make(s_area);
            CornerDisplay.Make(s_area, hud);
            QuickBar.Make(hud);
        }

        private static void HideGameParts(Hud hud, bool isHidden)
        {
            UiParts.SetSeen(hud.m_healthPanel, !isHidden);
            UiParts.SetSeen(hud.m_staminaBar2Root, !isHidden);
            UiParts.SetSeen(hud.m_eitrBarRoot, !isHidden);
            UiParts.SetSeen(hud.m_gpRoot, !isHidden);
            UiParts.SetSeen(hud.m_statusEffectListRoot, !isHidden);
        }
    }
}
