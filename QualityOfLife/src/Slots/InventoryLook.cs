using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using TMPro;
using UnityEngine;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>Marks on items, and lines about the marks in the text of an item.</summary>
    internal static class InventoryLook
    {
        private const string MarkName = "RyfylkiMark";
        private const float MarkSize = 15f;

        private static void ShowMarks(InventoryGrid grid, List<InventoryElement> elements)
        {
            foreach (InventoryElement element in elements)
            {
                ItemDrop.ItemData item = element.m_used ? grid.GetInventory().GetItemAt(element.Position.x, element.Position.y) : null;
                string marks = item == null ? string.Empty : MarksOf(item);
                Transform shown = element.transform.Find(MarkName);
                if (shown != null || marks.Length > 0)
                {
                    TMP_Text text = shown == null ? MakeMark(element) : shown.GetComponent<TMP_Text>();
                    text.text = marks;
                }
            }
        }

        private static TMP_Text MakeMark(InventoryElement element)
        {
            TMP_Text text = Object.Instantiate(element.m_quality, element.transform);
            text.name = MarkName;
            text.enabled = true;
            text.enableAutoSizing = false;
            text.fontSize = MarkSize;
            text.richText = true;
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform area = text.rectTransform;
            area.anchorMin = new Vector2(0f, 0.5f);
            area.anchorMax = new Vector2(0f, 0.5f);
            area.pivot = new Vector2(0f, 0.5f);
            area.anchoredPosition = new Vector2(4f, 0f);
            area.sizeDelta = new Vector2(40f, 20f);
            return text;
        }

        private static string MarksOf(ItemDrop.ItemData item)
        {
            StringBuilder marks = new StringBuilder();
            marks.Append(ItemMarks.IsFavourite(item) ? "<color=#FFC840>F</color>" : string.Empty);
            marks.Append(ItemMarks.IsKeptType(Player.m_localPlayer, item) ? "<color=#70C8FF>K</color>" : string.Empty);
            marks.Append(ItemMarks.IsAutoShield(item) ? "<color=#80FF80>S</color>" : string.Empty);
            return marks.ToString();
        }

        private static string DescribeMarks(ItemDrop.ItemData item)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            StringBuilder lines = new StringBuilder("\n");
            if (options.Favourites.Value)
            {
                AppendLine(lines, options.FavouriteKey.Value, "Favourite (F)", ItemMarks.IsFavourite(item));
            }

            if (options.QuickStack.Value)
            {
                AppendLine(lines, options.KeepKey.Value, "Never put away (K)", ItemMarks.IsKeptType(Player.m_localPlayer, item));
            }

            if (options.AutoShield.Value && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
            {
                AppendLine(lines, options.AutoShieldKey.Value, "Auto shield (S)", ItemMarks.IsAutoShield(item));
            }

            return lines.ToString();
        }

        private static void AppendLine(StringBuilder lines, KeyCode key, string name, bool isOn)
        {
            lines.Append($"\n[<color=yellow><b>{key}</b></color>] {name}: {(isOn ? "<color=orange>on</color>" : "off")}");
        }

        [HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
        internal static class GridPatch
        {
            private static void Postfix(InventoryGrid __instance)
            {
                if (Player.m_localPlayer == null || __instance.GetInventory() != Player.m_localPlayer.GetInventory())
                {
                    return;
                }

                List<InventoryElement> elements = GameAccess.ElementsOf(__instance);
                GearPanel.Show(__instance, elements);
                ShowMarks(__instance, elements);
                InventoryButtons.Show(__instance);
            }
        }

        [HarmonyPatch(typeof(InventoryGrid), "CreateItemTooltip")]
        internal static class TooltipPatch
        {
            private static void Postfix(InventoryGrid __instance, ItemDrop.ItemData item, UITooltip tooltip)
            {
                if (Player.m_localPlayer != null && __instance.GetInventory() == Player.m_localPlayer.GetInventory())
                {
                    tooltip.Set(item.m_shared.m_name, item.GetTooltip() + DescribeMarks(item), GameAccess.TooltipAnchor(__instance));
                }
            }
        }
    }
}
