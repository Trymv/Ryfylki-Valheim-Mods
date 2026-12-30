using System;
using System.Collections.Generic;
using System.Linq;
using Ryfylki.Shared;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Chests
{
    /// <summary>Finds items in nearby chests, and shows in the world which chests they are in.</summary>
    internal static class ChestSearch
    {
        private const string FieldName = "RyfylkiChestSearch";
        private const float SecondsBetweenSearches = 0.5f;
        private const float SecondsToShow = 60f;
        private const float Width = 420f;
        private const float RowHeight = 28f;
        private const int MostRows = 12;

        /// <summary>From the top of the window to the first row.</summary>
        private const float TopWithField = 76f;
        private const float TopWithoutField = 38f;

        private static List<FoundItem> s_found = new List<FoundItem>();
        private static string s_text = string.Empty;
        private static bool s_isOpen;
        private static bool s_hasOwnField = true;
        private static bool s_isFocusWanted;
        private static float s_nextSearch;
        private static float s_hideAt;

        public static bool IsTyping { get; private set; }

        private static bool IsShown => s_isOpen && InventoryGui.IsVisible();

        private static bool IsOn => QualityOfLifePlugin.Options.ChestSearch.Value;

        public static void Toggle()
        {
            s_isOpen = !s_isOpen;
            s_hasOwnField = true;
            s_isFocusWanted = s_isOpen;
            StopTyping();
            Clear();
        }

        /// <summary>For a text field of another mod. An empty text ends the search.</summary>
        public static void SearchFor(string text)
        {
            if (IsTyping)
            {
                StopTyping();
            }

            s_hasOwnField = false;
            s_isFocusWanted = false;
            s_text = text ?? string.Empty;
            s_isOpen = s_text.Trim().Length > 0;
            s_nextSearch = 0f;
        }

        public static void Update()
        {
            if (IsTyping && !IsShown)
            {
                StopTyping();
            }

            if (!IsOn || s_text.Trim().Length == 0 || (!IsShown && Time.time > s_hideAt))
            {
                s_found.Clear();
                return;
            }

            s_hideAt = IsShown ? Time.time + SecondsToShow : s_hideAt;
            if (Time.time >= s_nextSearch)
            {
                s_nextSearch = Time.time + SecondsBetweenSearches;
                s_found = Find(s_text.Trim());
            }

            foreach (Container chest in s_found.Select(found => found.Chest).Where(chest => chest != null).Distinct())
            {
                chest.GetComponentInParent<WearNTear>()?.Highlight();
            }
        }

        public static void Draw()
        {
            if (!InventoryGui.IsVisible() && !Hud.IsUserHidden())
            {
                DrawMarkers();
            }

            if (IsShown && IsOn)
            {
                DrawWindow();
            }
        }

        /// <summary>A field that disappears while it is used would keep the keyboard.</summary>
        private static void StopTyping()
        {
            IsTyping = false;
            GUIUtility.keyboardControl = 0;
        }

        private static void Clear()
        {
            s_text = string.Empty;
            s_found.Clear();
        }

        private static List<FoundItem> Find(string text)
        {
            Vector3 position = Player.m_localPlayer.transform.position;
            return NearbyChests.AroundPlayer().SelectMany(chest => chest.GetInventory().GetAllItems()
                .Select(item => (Name: Localization.instance.Localize(item.m_shared.m_name), item.m_stack))
                .Where(item => item.Name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0)
                .GroupBy(item => item.Name)
                .Select(same => new FoundItem(chest, same.Key, same.Sum(item => item.m_stack), NearbyChests.DistanceTo(chest, position)))).ToList();
        }

        private static void DrawWindow()
        {
            int rowCount = Mathf.Min(MostRows, s_found.Count);
            float top = s_hasOwnField ? TopWithField : TopWithoutField;
            Rect area = new Rect((GuiTools.Width - Width) * 0.5f, GuiTools.DesignHeight - top - 34f - (rowCount * RowHeight), Width, top + 14f + (rowCount * RowHeight));
            GuiTools.Fill(area, new Color(0.07f, 0.06f, 0.05f, 0.95f));
            GuiTools.DrawText(new Rect(area.x, area.y + 6f, Width, 26f), s_hasOwnField || s_found.Count > 0 ? "Search in nearby chests" : "Not in nearby chests", 19, GuiTools.Orange);
            if (s_hasOwnField)
            {
                DrawField(new Rect(area.x + 14f, area.y + 38f, Width - 28f, 32f));
            }

            for (int i = 0; i < rowCount; i++)
            {
                FoundItem found = s_found[i];
                GuiTools.DrawText(new Rect(area.x + 16f, area.y + top + (i * RowHeight), Width - 32f, RowHeight), $"{found.Amount} x {found.Name}   ({found.Distance:0} m)", 16, Color.white, TextAnchor.MiddleLeft);
            }
        }

        private static void DrawField(Rect area)
        {
            float scale = GuiTools.Scale;
            GUIStyle style = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(17f * scale), alignment = TextAnchor.MiddleLeft };
            if (IsTyping)
            {
                TextFieldKeys.LeaveFieldOnEnter();
            }

            GUI.SetNextControlName(FieldName);
            s_text = GUI.TextField(new Rect(area.x * scale, area.y * scale, area.width * scale, area.height * scale), s_text, 40, style);
            if (s_isFocusWanted)
            {
                GUI.FocusControl(FieldName);
                s_isFocusWanted = false;
            }

            bool isLeaving = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape;
            if (isLeaving)
            {
                GUI.FocusControl(null);
            }

            IsTyping = GUI.GetNameOfFocusedControl() == FieldName;
        }

        private static void DrawMarkers()
        {
            foreach (IGrouping<Container, FoundItem> inChest in s_found.Where(found => found.Chest != null).GroupBy(found => found.Chest))
            {
                if (GuiTools.TryFindOnScreen(inChest.Key.transform.position + Vector3.up, out Vector2 place))
                {
                    FoundItem first = inChest.First();
                    float distance = NearbyChests.DistanceTo(inChest.Key, Player.m_localPlayer.transform.position);
                    GuiTools.DrawText(new Rect(place.x - 150f, place.y - 14f, 300f, 28f), $"{first.Amount} x {first.Name}  {distance:0} m", 17, GuiTools.Orange);
                }
            }
        }

        private sealed class FoundItem
        {
            public FoundItem(Container chest, string name, int amount, float distance)
            {
                Chest = chest;
                Name = name;
                Amount = amount;
                Distance = distance;
            }

            public Container Chest { get; }

            public string Name { get; }

            public int Amount { get; }

            public float Distance { get; }
        }
    }
}
