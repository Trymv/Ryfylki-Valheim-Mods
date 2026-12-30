using RyfylkiUI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Sheet
{
    /// <summary>What the windows beside the inventory have in common: the wooden board, a title and a braid below it.</summary>
    internal static class PanelLook
    {
        private const float TitleHeight = 28f;
        private const float BraidHeight = 9f;
        private const float BraidMargin = 26f;

        public static void AddBoard(RectTransform panel, InventoryGui window, string title, float titleTop)
        {
            if (GamePanels.AddBoard(panel, window.m_player) == null)
            {
                UiPlugin.Log.LogWarning($"Found no board behind the inventory to copy, so the window {title} is plain.");
            }

            float width = panel.sizeDelta.x;
            TMP_Text text = GamePanels.AddTitle(panel, title, new Rect(0f, titleTop, width, TitleHeight));
            text.color = UiParts.Gold;
            Sprite braidSprite = GameSprites.Find("BraidLineHorisontalMedium");
            if (braidSprite != null)
            {
                Image braid = UiParts.MakeImage(panel, "RyfylkiBraid", braidSprite, UiParts.Bronze);
                GamePanels.Place(braid.rectTransform, new Rect(BraidMargin, titleTop + TitleHeight, width - (2f * BraidMargin), BraidHeight));
            }
        }

        /// <summary>A darker place in the board with a forged edge.</summary>
        public static void AddSunkenPlace(RectTransform area)
        {
            UiParts.Fill(UiParts.MakeImage(area, "RyfylkiPlate", Drawings.Plate, new Color(0f, 0f, 0f, 0.45f)).rectTransform);
            UiParts.Fill(UiParts.MakeImage(area, "RyfylkiEdge", Drawings.Frame, Color.white).rectTransform);
        }
    }
}
