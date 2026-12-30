using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Recipes
{
    /// <summary>A text field above the recipes at a crafting station.</summary>
    internal static class RecipeSearch
    {
        private const float FieldHeight = 28f;
        private const float SpaceBelow = 4f;
        private const float TextMargin = 8f;
        private const float TextSize = 16f;
        private const int LongestText = 40;

        private static TMP_InputField s_field;
        private static RectTransform s_list;
        private static int s_lastTypingFrame = -10;

        public static bool IsSearching => IsOn && SearchedText.Length > 0;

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

        private static bool IsOn => QualityOfLifePlugin.Options.RecipeSearch.Value;

        private static string SearchedText => s_field == null ? string.Empty : s_field.text.Trim();

        public static bool Matches(Recipe recipe)
        {
            return !IsSearching || Localization.instance.Localize(recipe.m_item.m_itemData.m_shared.m_name).IndexOf(SearchedText, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        /// <summary>Makes the field the first time, and shows or hides it when the setting was changed.</summary>
        public static void Prepare(InventoryGui window)
        {
            if (s_field == null)
            {
                if (IsOn)
                {
                    Make(window);
                }

                return;
            }

            if (s_field.gameObject.activeSelf != IsOn)
            {
                s_field.gameObject.SetActive(IsOn);
                MakeRoom(IsOn);
            }
        }

        private static void Make(InventoryGui window)
        {
            ScrollRect scroll = window.m_recipeListRoot.GetComponentInParent<ScrollRect>(true);
            if (scroll == null)
            {
                return;
            }

            s_list = (RectTransform)scroll.transform;
            RectTransform area = MakeChild(s_list.parent, "RyfylkiRecipeSearch");
            area.gameObject.SetActive(false);
            area.anchorMin = new Vector2(s_list.anchorMin.x, s_list.anchorMax.y);
            area.anchorMax = s_list.anchorMax;
            area.offsetMin = new Vector2(s_list.offsetMin.x, s_list.offsetMax.y - FieldHeight);
            area.offsetMax = s_list.offsetMax;
            Image background = area.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.6f);

            RectTransform textArea = MakeChild(area, "Text Area");
            Fill(textArea, TextMargin);
            textArea.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI hint = AddText(textArea, window, "Search...", new Color(1f, 1f, 1f, 0.45f));
            TextMeshProUGUI text = AddText(textArea, window, string.Empty, Color.white);

            // The field looks for its parts when it wakes up, so it sleeps until they are all in place.
            s_field = area.gameObject.AddComponent<TMP_InputField>();
            s_field.targetGraphic = background;
            s_field.textViewport = textArea;
            s_field.textComponent = text;
            s_field.placeholder = hint;
            s_field.characterLimit = LongestText;
            s_field.lineType = TMP_InputField.LineType.SingleLine;
            s_field.restoreOriginalTextOnEscape = false;
            s_field.customCaretColor = true;
            s_field.caretColor = Color.white;
            s_field.navigation = new Navigation { mode = Navigation.Mode.None };
            s_field.onValueChanged.AddListener(_ => ShowFound(window));
            area.gameObject.SetActive(true);
            MakeRoom(true);
        }

        private static void ShowFound(InventoryGui window)
        {
            RecipeList.Refresh();
            RecipeScroll.Of(window).JumpTo(0f);
        }

        private static void MakeRoom(bool isFieldShown)
        {
            float change = isFieldShown ? -(FieldHeight + SpaceBelow) : FieldHeight + SpaceBelow;
            s_list.offsetMax += new Vector2(0f, change);
        }

        private static RectTransform MakeChild(Transform parent, string name)
        {
            RectTransform child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false);
            return child;
        }

        private static void Fill(RectTransform area, float sideMargin)
        {
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(sideMargin, 0f);
            area.offsetMax = new Vector2(-sideMargin, 0f);
        }

        private static TextMeshProUGUI AddText(RectTransform parent, InventoryGui window, string content, Color color)
        {
            RectTransform area = MakeChild(parent, "Text");
            Fill(area, 0f);
            TextMeshProUGUI text = area.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = window.m_recipeName.font;
            text.fontSize = TextSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        /// <summary>A forgotten search must not hide recipes the next time.</summary>
        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
        internal static class ForgetPatch
        {
            private static void Prefix()
            {
                if (s_field != null)
                {
                    s_field.SetTextWithoutNotify(string.Empty);
                }
            }
        }
    }
}
