using System.Collections.Generic;
using System.Linq;
using RyfylkiUI.Common;
using RyfylkiUI.Slots;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Sheet
{
    /// <summary>The list of attributes beside the equipment, with a scroll bar when it is longer than the window.</summary>
    internal static class AttributePanel
    {
        private const float Width = 236f;
        private const float TitleTop = 12f;
        private const float ListTop = 58f;
        private const float Margin = 18f;
        private const float LineHeight = 26f;
        private const float GroupGap = 12f;
        private const float BarWidth = 10f;
        private const float TextSize = 17f;
        private const float SecondsBetweenUpdates = 0.2f;

        private static readonly List<Line> s_lines = new List<Line>();
        private static RectTransform s_panel;
        private static ScrollRect s_scroll;
        private static float s_nextUpdate;

        public static RectTransform Panel => s_panel;

        public static bool IsShown => s_panel != null && s_panel.gameObject.activeSelf;

        /// <summary>The wheel belongs to the list then, and must not zoom the game.</summary>
        public static bool IsMouseOver
        {
            get
            {
                if (!InventoryGui.IsVisible() || !IsShown || !s_panel.gameObject.activeInHierarchy)
                {
                    return false;
                }

                Canvas canvas = s_panel.GetComponentInParent<Canvas>().rootCanvas;
                return RectTransformUtility.RectangleContainsScreenPoint(s_panel, ZInput.pointerPosition, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera);
            }
        }

        public static void Show(InventoryGui window, Player player)
        {
            bool isWanted = UiPlugin.Options.Attributes.Value && !OldQualityOfLife.IsInstalled;
            if (s_panel == null && isWanted)
            {
                Make(window);
            }

            if (s_panel != null)
            {
                s_panel.gameObject.SetActive(isWanted);
            }

            if (isWanted && Time.unscaledTime >= s_nextUpdate)
            {
                s_nextUpdate = Time.unscaledTime + SecondsBetweenUpdates;
                ShowValues(player);
            }
        }

        private static void Make(InventoryGui window)
        {
            s_lines.Clear();
            s_panel = GamePanels.MakeArea(window.m_player, "RyfylkiAttributes", new Rect(0f, 0f, Width, EquipmentPanel.Height));
            PanelLook.AddBoard(s_panel, window, "Attributes", TitleTop);
            RectTransform view = GamePanels.MakeArea(s_panel, "RyfylkiView", new Rect(Margin, ListTop, Width - (2f * Margin), EquipmentPanel.Height - ListTop - Margin));
            view.gameObject.AddComponent<RectMask2D>();
            Image catcher = view.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;
            RectTransform list = GamePanels.MakeArea(view, "RyfylkiList", new Rect(0f, 0f, view.sizeDelta.x, 0f));
            foreach (AttributeRow row in AttributeList.Groups.SelectMany(group => group))
            {
                s_lines.Add(new Line(row, list, window));
            }

            s_scroll = view.gameObject.AddComponent<ScrollRect>();
            s_scroll.viewport = view;
            s_scroll.content = list;
            s_scroll.horizontal = false;
            s_scroll.movementType = ScrollRect.MovementType.Clamped;
            s_scroll.scrollSensitivity = 0f;
            s_scroll.verticalScrollbar = CopyBar(window);
            s_scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            view.gameObject.AddComponent<WheelScroll>().List = s_scroll;
            s_nextUpdate = 0f;
        }

        private static Scrollbar CopyBar(InventoryGui window)
        {
            Scrollbar bar = Object.Instantiate(window.m_recipeListScroll, s_panel);
            bar.name = "RyfylkiScrollbar";
            bar.onValueChanged = new Scrollbar.ScrollEvent();
            GamePanels.Place((RectTransform)bar.transform, new Rect(Width - Margin + 2f, ListTop, BarWidth, EquipmentPanel.Height - ListTop - Margin));
            return bar;
        }

        private static void ShowValues(Player player)
        {
            float top = 0f;
            int first = 0;
            foreach (IReadOnlyList<AttributeRow> group in AttributeList.Groups)
            {
                List<Line> lines = s_lines.GetRange(first, group.Count);
                first += group.Count;
                lines.ForEach(line => line.ReadValue(player));
                bool isAnyKnown = lines.Exists(line => line.IsKnown && !line.Row.IsHeading);
                float groupTop = top;
                foreach (Line line in lines)
                {
                    top = line.PlaceAt(top, line.Row.IsHeading ? isAnyKnown : line.IsKnown);
                }

                top += top > groupTop ? GroupGap : 0f;
            }

            s_scroll.content.sizeDelta = new Vector2(s_scroll.content.sizeDelta.x, Mathf.Max(0f, top - GroupGap));
        }

        private sealed class Line
        {
            private readonly RectTransform _area;
            private readonly TMP_Text _value;

            public Line(AttributeRow row, RectTransform list, InventoryGui window)
            {
                Row = row;
                _area = GamePanels.MakeArea(list, row.Name, new Rect(0f, 0f, list.sizeDelta.x, LineHeight));
                AddText(window, row.IsHeading ? UiParts.Gold : UiParts.Parchment, TextAlignmentOptions.MidlineLeft).text = row.Name;
                _value = AddText(window, Color.white, TextAlignmentOptions.MidlineRight);
            }

            public AttributeRow Row { get; }

            public bool IsKnown { get; private set; }

            public void ReadValue(Player player)
            {
                string value = Row.FindValue(player);
                IsKnown = value != null;
                _value.text = value ?? string.Empty;
            }

            /// <summary>Gives the top of the next line back.</summary>
            public float PlaceAt(float top, bool isShown)
            {
                _area.gameObject.SetActive(isShown);
                _area.anchoredPosition = new Vector2(0f, -top);
                return isShown ? top + LineHeight : top;
            }

            private TextMeshProUGUI AddText(InventoryGui window, Color color, TextAlignmentOptions alignment)
            {
                TextMeshProUGUI text = UiParts.MakeText(_area, "Text", TextSize, color, alignment);
                text.font = window.m_recipeName.font;
                UiParts.Fill(text.rectTransform);
                return text;
            }
        }
    }
}
