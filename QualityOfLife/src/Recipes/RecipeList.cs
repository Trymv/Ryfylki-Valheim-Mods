using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Recipes
{
    /// <summary>
    /// Sorts the list at a crafting station into zones that can be closed, and shows only what is searched for. Hidden recipes are
    /// taken out of the game's own list, so choosing and crafting work as always.
    /// </summary>
    internal static class RecipeList
    {
        private const string HeaderName = "RyfylkiZone";
        private const char ClosedSeparator = '|';
        private static readonly string[] s_partsOnlyForRecipes = { "icon", "Durability", "QualityLevel", "selected" };

        private static readonly Color s_headerColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Dictionary<Heightmap.Biome, GameObject> s_headers = new Dictionary<Heightmap.Biome, GameObject>();
        private static readonly FieldInfo s_shownRecipes = AccessTools.Field(typeof(InventoryGui), "m_availableRecipes");
        private static readonly Type s_entryType = AccessTools.Inner(typeof(InventoryGui), "RecipeDataPair");
        private static readonly PropertyInfo s_recipeOfEntry = AccessTools.Property(s_entryType, "Recipe");
        private static readonly PropertyInfo s_elementOfEntry = AccessTools.Property(s_entryType, "InterfaceElement");

        private static bool IsGrouped => QualityOfLifePlugin.Options.RecipeZones.Value;

        public static void Refresh()
        {
            if (InventoryGui.IsVisible() && Player.m_localPlayer != null)
            {
                GameAccess.UpdateCraftingPanel(InventoryGui.instance, false);
            }
        }

        private static void Arrange(InventoryGui window)
        {
            RemoveHeaders();
            RecipeSearch.Prepare(window);
            RecipeScroll.Prepare(window);
            if (!IsGrouped && !RecipeSearch.IsSearching)
            {
                return;
            }

            IList shown = (IList)s_shownRecipes.GetValue(window);
            List<Entry> found = TakeFound(shown);
            shown.Clear();
            int rowCount = IsGrouped ? ShowZones(window, shown, found) : ShowRows(window, shown, found, 0);
            FitHeight(window, rowCount);
        }

        private static void RemoveHeaders()
        {
            foreach (GameObject header in s_headers.Values.Where(header => header != null))
            {
                UnityEngine.Object.Destroy(header);
            }

            s_headers.Clear();
        }

        private static List<Entry> TakeFound(IList shown)
        {
            List<Entry> found = new List<Entry>();
            foreach (object pair in shown)
            {
                Entry entry = new Entry(pair, (Recipe)s_recipeOfEntry.GetValue(pair), (GameObject)s_elementOfEntry.GetValue(pair));
                if (RecipeSearch.Matches(entry.Recipe))
                {
                    found.Add(entry);
                }
                else
                {
                    UnityEngine.Object.Destroy(entry.Element);
                }
            }

            return found;
        }

        private static int ShowZones(InventoryGui window, IList shown, List<Entry> found)
        {
            HashSet<string> closed = ClosedZones();
            ILookup<Heightmap.Biome, Entry> byZone = found.ToLookup(entry => RecipeZones.Of(entry.Recipe));
            int row = 0;
            foreach (Heightmap.Biome zone in RecipeZones.Order.Where(byZone.Contains))
            {
                List<Entry> entries = byZone[zone].ToList();

                // A search looks in closed zones too, or it would seem as if nothing was found.
                bool isOpen = RecipeSearch.IsSearching || !closed.Contains(zone.ToString());
                AddHeader(window, zone, entries.Count, isOpen, row);
                row++;
                if (isOpen)
                {
                    row = ShowRows(window, shown, entries, row);
                }
                else
                {
                    entries.ForEach(entry => UnityEngine.Object.Destroy(entry.Element));
                }
            }

            return row;
        }

        private static int ShowRows(InventoryGui window, IList shown, List<Entry> entries, int firstRow)
        {
            int row = firstRow;
            foreach (Entry entry in entries)
            {
                PlaceInRow(window, entry.Element, row);
                shown.Add(entry.Pair);
                row++;
            }

            return row;
        }

        private static void PlaceInRow(InventoryGui window, GameObject element, int row)
        {
            ((RectTransform)element.transform).anchoredPosition = new Vector2(0f, -row * window.m_recipeListSpace);
        }

        private static void FitHeight(InventoryGui window, int rowCount)
        {
            float visibleHeight = ((RectTransform)window.m_recipeListRoot.parent).rect.height;
            window.m_recipeListRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(visibleHeight, rowCount * window.m_recipeListSpace));
        }

        private static void AddHeader(InventoryGui window, Heightmap.Biome zone, int recipeCount, bool isOpen, int row)
        {
            GameObject header = UnityEngine.Object.Instantiate(window.m_recipeElementPrefab, window.m_recipeListRoot);
            header.name = HeaderName;
            header.SetActive(true);
            s_headers[zone] = header;
            PlaceInRow(window, header, row);
            WriteName(header.transform, $"{(isOpen ? "-" : "+")}  {RecipeZones.NameOf(zone)} ({recipeCount})");
            foreach (Transform part in s_partsOnlyForRecipes.Select(name => header.transform.Find(name)).Where(part => part != null))
            {
                part.gameObject.SetActive(false);
            }

            Darken(header);
            Button button = header.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => Toggle(zone));
        }

        /// <summary>The name begins where the picture of a recipe would be, so zones stand out from the recipes below them.</summary>
        private static void WriteName(Transform header, string text)
        {
            TMP_Text label = header.Find("name").GetComponent<TMP_Text>();
            label.text = text;
            label.color = GuiTools.Orange;
            if (header.Find("icon") is RectTransform icon)
            {
                RectTransform area = label.rectTransform;
                float leftOfIcon = icon.localPosition.x + icon.rect.xMin;
                float leftOfName = area.localPosition.x + area.rect.xMin;
                area.offsetMin += new Vector2(Mathf.Min(0f, leftOfIcon - leftOfName), 0f);
            }
        }

        private static void Darken(GameObject header)
        {
            RectTransform area = new GameObject("RyfylkiShade", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(header.transform, false);
            area.SetAsFirstSibling();
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(0f, 1f);
            area.offsetMax = new Vector2(0f, -1f);
            Image shade = area.gameObject.AddComponent<Image>();
            shade.color = s_headerColor;
            shade.raycastTarget = false;
        }

        private static void Toggle(Heightmap.Biome zone)
        {
            if (RecipeSearch.IsSearching)
            {
                return;
            }

            HashSet<string> closed = ClosedZones();
            bool isOpened = closed.Remove(zone.ToString());
            if (!isOpened)
            {
                closed.Add(zone.ToString());
            }

            RecipeScroll scroll = RecipeScroll.Of(InventoryGui.instance);
            float topBefore = scroll.Top;

            QualityOfLifePlugin.Options.ClosedRecipeZones.Value = string.Join(ClosedSeparator.ToString(), closed);
            Refresh();
            scroll.JumpTo(isOpened && s_headers.TryGetValue(zone, out GameObject header) ? -((RectTransform)header.transform).anchoredPosition.y : topBefore);
        }

        private static HashSet<string> ClosedZones()
        {
            return new HashSet<string>(QualityOfLifePlugin.Options.ClosedRecipeZones.Value.Split(new[] { ClosedSeparator }, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>One line of the game's list. The pair is a private type of the game, so it is only kept and given back.</summary>
        private sealed class Entry
        {
            public Entry(object pair, Recipe recipe, GameObject element)
            {
                Pair = pair;
                Recipe = recipe;
                Element = element;
            }

            public object Pair { get; }

            public Recipe Recipe { get; }

            public GameObject Element { get; }
        }

        [HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
        internal static class ArrangePatch
        {
            private static void Postfix(InventoryGui __instance) => Arrange(__instance);
        }
    }
}
