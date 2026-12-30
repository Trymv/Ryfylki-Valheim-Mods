using System;
using Ryfylki.Shared;
using RyfylkiUI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Sheet
{
    /// <summary>Dims the items that do not have the written text in their name, and lets Quality of Life+ look in nearby chests.</summary>
    internal static class SearchField
    {
        private const float TextMargin = 10f;
        private const float TextSize = 17f;
        private const float DimmedLook = 0.22f;
        private const int LongestText = 40;

        private static TMP_InputField s_field;
        private static int s_lastTypingFrame = -10;

        /// <summary>Also true in the frame after typing, or the Escape that leaves the field would close the inventory too.</summary>
        public static bool IsTyping
        {
            get
            {
                if (s_field != null && s_field.isActiveAndEnabled && s_field.isFocused)
                {
                    s_lastTypingFrame = Time.frameCount;
                }

                return Time.frameCount - s_lastTypingFrame <= 1;
            }
        }

        private static string SearchedText => s_field == null || !s_field.gameObject.activeSelf ? string.Empty : s_field.text.Trim();

        public static void Show(InventoryGui window, Rect place, bool isWanted)
        {
            if (s_field == null)
            {
                Make(window);
            }

            s_field.gameObject.SetActive(isWanted);
            GamePanels.Place((RectTransform)s_field.transform, place);
        }

        public static void ShowMatches(InventoryGrid grid)
        {
            string text = SearchedText;
            foreach (InventoryElement element in GameAccess.ElementsOf(grid))
            {
                ItemDrop.ItemData item = element.m_used && text.Length > 0 ? grid.GetInventory().GetItemAt(element.Position.x, element.Position.y) : null;
                SetDimmed(element, item != null && !IsMatch(item, text));
            }
        }

        public static void Forget()
        {
            if (s_field != null && s_field.text.Length > 0)
            {
                s_field.SetTextWithoutNotify(string.Empty);
                SearchChests(string.Empty);
            }
        }

        private static bool IsMatch(ItemDrop.ItemData item, string text)
        {
            return Localization.instance.Localize(item.m_shared.m_name).IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static void SetDimmed(InventoryElement element, bool isDimmed)
        {
            CanvasGroup group = element.GetComponent<CanvasGroup>();
            if (group == null && isDimmed)
            {
                group = element.gameObject.AddComponent<CanvasGroup>();
            }

            if (group != null)
            {
                group.alpha = isDimmed ? DimmedLook : 1f;
            }
        }

        private static void SearchChests(string text)
        {
            if (ModLinks.Find<Func<string, bool>>(ModLinks.IsFeatureOn)?.Invoke(ModLinks.SearchChests) ?? false)
            {
                ModLinks.Find<Action<string>>(ModLinks.SearchChests)?.Invoke(text.Trim());
            }
        }

        private static void Make(InventoryGui window)
        {
            Image background = UiParts.MakeImage(window.m_player, "RyfylkiSearch", GameSprites.Find("text_field"), Color.white);
            background.raycastTarget = true;
            background.gameObject.SetActive(false);
            if (background.sprite == null)
            {
                background.color = UiParts.Dark;
            }

            RectTransform textArea = UiParts.MakeArea(background.transform, "Text Area");
            UiParts.Fill(textArea);
            textArea.offsetMin = new Vector2(TextMargin, 0f);
            textArea.offsetMax = new Vector2(-TextMargin, 0f);
            textArea.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI hint = AddText(textArea, window, "Search...", new Color(1f, 1f, 1f, 0.45f));
            TextMeshProUGUI text = AddText(textArea, window, string.Empty, UiParts.Parchment);

            // The field looks for its parts when it wakes up, so it sleeps until they are all in place.
            s_field = background.gameObject.AddComponent<TMP_InputField>();
            s_field.targetGraphic = background;
            s_field.textViewport = textArea;
            s_field.textComponent = text;
            s_field.placeholder = hint;
            s_field.characterLimit = LongestText;
            s_field.lineType = TMP_InputField.LineType.SingleLine;
            s_field.restoreOriginalTextOnEscape = false;
            s_field.customCaretColor = true;
            s_field.caretColor = UiParts.Parchment;
            s_field.navigation = new Navigation { mode = Navigation.Mode.None };
            s_field.onValueChanged.AddListener(SearchChests);
        }

        private static TextMeshProUGUI AddText(RectTransform parent, InventoryGui window, string content, Color color)
        {
            TextMeshProUGUI text = UiParts.MakeText(parent, "Text", TextSize, color, TextAlignmentOptions.MidlineLeft);
            text.font = window.m_recipeName.font;
            UiParts.Fill(text.rectTransform);
            text.text = content;
            return text;
        }
    }
}
