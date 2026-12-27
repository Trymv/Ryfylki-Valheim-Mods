using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Common
{
    /// <summary>Windows that look like the game's own, made from copies of the parts of its inventory.</summary>
    internal static class GamePanels
    {
        private const float EdgeOfBoard = 8f;
        private const float DarkestBoard = 0.3f;
        private const string BoardName = "panel";
        private const float LabelMargin = 4f;
        private static readonly Color s_plainBoard = new Color(0.2f, 0.14f, 0.1f, 1f);
        private static readonly Vector2 s_topLeft = new Vector2(0f, 1f);

        /// <summary>The place counts from the top left corner of the parent, downwards.</summary>
        public static void Place(RectTransform area, Rect place)
        {
            area.anchorMin = s_topLeft;
            area.anchorMax = s_topLeft;
            area.pivot = s_topLeft;
            area.localScale = Vector3.one;
            area.anchoredPosition = new Vector2(place.x, -place.y);
            area.sizeDelta = place.size;
        }

        public static RectTransform MakeArea(Transform parent, string name, Rect place)
        {
            RectTransform area = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(parent, false);
            Place(area, place);
            return area;
        }

        /// <summary>
        /// A copy of the wooden board behind the inventory, on a plain one that is there in any case. Gives the original back, or
        /// null when it was not found.
        /// </summary>
        public static Image AddBoard(RectTransform panel, RectTransform inventory)
        {
            Image original = FindBoard(panel, inventory);
            Image plain = MakeBoard(panel, "RyfylkiPlainBoard", original == null ? 0f : EdgeOfBoard);
            plain.color = s_plainBoard;
            if (original == null)
            {
                return null;
            }

            Image board = MakeBoard(panel, "RyfylkiBoard", 0f);
            board.color = original.color;
            board.sprite = original.sprite;
            board.type = original.type;
            board.material = original.material;
            board.pixelsPerUnitMultiplier = original.pixelsPerUnitMultiplier;
            return original;
        }

        public static TMP_Text AddTitle(RectTransform panel, string text, Rect place)
        {
            TMP_Text title = UnityEngine.Object.Instantiate(InventoryGui.instance.m_playerName, panel);
            title.name = "RyfylkiTitle";
            title.text = text;
            title.enableAutoSizing = false;
            title.fontSize = 22f;
            title.alignment = TextAlignmentOptions.Center;
            title.raycastTarget = false;
            Place(title.rectTransform, place);
            return title;
        }

        public static Button CopyButton(Button original, Transform parent, string text, UnityAction onClick)
        {
            Button button = UnityEngine.Object.Instantiate(original, parent);
            button.name = "Ryfylki " + text;
            foreach (UIGamePad gamepadHint in button.GetComponentsInChildren<UIGamePad>(true))
            {
                UnityEngine.Object.Destroy(gamepadHint);
            }

            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(onClick);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            label.text = text;
            label.enableAutoSizing = true;
            label.fontSizeMin = 7f;
            label.fontSizeMax = 17f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return button;
        }

        /// <summary>A text over the whole cell, such as the name of what belongs there.</summary>
        public static TMP_Text AddCellLabel(InventoryElement element, string name)
        {
            TMP_Text label = UnityEngine.Object.Instantiate(element.transform.Find("binding").GetComponent<TMP_Text>(), element.transform);
            label.name = name;
            label.enabled = true;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 7f;
            label.fontSizeMax = 14f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Truncate;
            RectTransform area = label.rectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(LabelMargin, LabelMargin);
            area.offsetMax = new Vector2(-LabelMargin, -LabelMargin);
            return label;
        }

        /// <summary>The game also has a large, dark shadow there, which is almost invisible and must not be taken for the board.</summary>
        private static Image FindBoard(RectTransform panel, RectTransform inventory)
        {
            return inventory.GetComponentsInChildren<Image>(true)
                .Where(image => !image.transform.IsChildOf(panel) && image.enabled && image.sprite != null && image.color.a > 0.9f && image.color.maxColorComponent > DarkestBoard)
                .Where(image => IsAsWideAs(image.rectTransform, inventory))
                .OrderByDescending(image => image.sprite.name.IndexOf(BoardName, StringComparison.OrdinalIgnoreCase) >= 0)
                .ThenBy(image => Mathf.Abs(image.rectTransform.rect.height - inventory.rect.height)).FirstOrDefault();
        }

        private static bool IsAsWideAs(RectTransform area, RectTransform inventory)
        {
            float part = area.rect.width / Mathf.Max(1f, inventory.rect.width);
            return part > 0.8f && part < 1.3f;
        }

        private static Image MakeBoard(RectTransform panel, string name, float inset)
        {
            RectTransform area = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(panel, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(inset, inset);
            area.offsetMax = new Vector2(-inset, -inset);
            return area.gameObject.AddComponent<Image>();
        }
    }
}
