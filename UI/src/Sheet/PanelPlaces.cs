using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace RyfylkiUI.Sheet
{
    /// <summary>
    /// Puts the equipment and the attributes between the inventory and the crafting window, and makes them smaller when there is
    /// not enough room. The game's own small boards with armour and weight stand there, so they are hidden while the equipment shows both.
    /// </summary>
    internal static class PanelPlaces
    {
        private const float Gap = 6f;
        private const float SmallestSize = 0.55f;
        private const float NormalEdgeOfBoard = 10f;
        private static readonly Vector3[] s_corners = new Vector3[4];

        public static void Arrange(InventoryGui window)
        {
            bool isEquipmentShown = EquipmentPanel.IsShown;
            List<RectTransform> tabs = new[] { TabOf(window, window.m_armor), TabOf(window, window.m_weight) }.Where(tab => tab != null).Distinct().ToList();
            tabs.ForEach(tab => tab.gameObject.SetActive(!isEquipmentShown));

            float left = NormalEdgeOfBoard + Gap + (isEquipmentShown ? 0f : tabs.Select(tab => tab.rect.width).DefaultIfEmpty(0f).Max());
            List<RectTransform> panels = new[] { isEquipmentShown ? EquipmentPanel.Panel : null, AttributePanel.IsShown ? AttributePanel.Panel : null }.Where(panel => panel != null).ToList();
            float neededWidth = panels.Sum(panel => panel.rect.width + Gap);
            float size = neededWidth <= 0f ? 1f : Mathf.Clamp((FindRoom(window) - left) / neededWidth, SmallestSize, 1f);
            foreach (RectTransform panel in panels)
            {
                panel.anchorMin = Vector2.one;
                panel.anchorMax = Vector2.one;
                panel.pivot = new Vector2(0f, 1f);
                panel.localScale = new Vector3(size, size, 1f);
                panel.anchoredPosition = new Vector2(left, NormalEdgeOfBoard);
                left += (panel.rect.width + Gap) * size;
            }
        }

        /// <summary>From the right edge of the inventory to the left edge of the board for crafting.</summary>
        private static float FindRoom(InventoryGui window)
        {
            window.m_crafting.GetWorldCorners(s_corners);
            return window.m_player.InverseTransformPoint(s_corners[0]).x - window.m_player.rect.xMax - NormalEdgeOfBoard;
        }

        /// <summary>The part right below the inventory window that holds the text.</summary>
        private static RectTransform TabOf(InventoryGui window, TMP_Text text)
        {
            Transform part = text.transform;
            while (part != null && part.parent != window.m_player)
            {
                part = part.parent;
            }

            return part as RectTransform;
        }
    }
}
