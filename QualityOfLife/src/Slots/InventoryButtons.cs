using System;
using System.Collections.Generic;
using RyfylkiQualityOfLife.Chests;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>
    /// Copies of the game's own buttons. They stand in the free corner of the gear window, or above the inventory when
    /// that window is off.
    /// </summary>
    internal static class InventoryButtons
    {
        private const int LineCount = 4;
        private const float Gap = 4f;
        private const float WidthAbove = 110f;
        private const float HeightAbove = 30f;

        private static readonly List<InventoryButton> s_buttons = new List<InventoryButton>();
        private static Button s_sortChest;

        public static void Show(InventoryGrid grid)
        {
            InventoryGui window = InventoryGui.instance;
            if (s_buttons.Count == 0 || s_buttons.Exists(button => !button.Exists))
            {
                MakeAll(window);
            }

            bool isExtended = ExtraSlots.IsExtended(grid.GetInventory());
            foreach (InventoryButton button in s_buttons)
            {
                button.Update();
            }

            if (isExtended)
            {
                PlaceInGearPanel();
            }
            else
            {
                PlaceAbove(window.m_player);
            }

            s_sortChest.gameObject.SetActive(QualityOfLifePlugin.Options.SortButtons.Value);
        }

        private static void MakeAll(InventoryGui window)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            s_buttons.ForEach(button => button.Destroy());
            s_buttons.Clear();
            if (s_sortChest != null)
            {
                UnityEngine.Object.Destroy(s_sortChest.gameObject);
            }

            s_buttons.Add(new InventoryButton(Copy(window.m_takeAllButton, window.m_player, "Sort", () => ItemSorter.SortPlayer(Player.m_localPlayer)), () => options.SortButtons.Value, 0, 0f, 1f));
            s_buttons.Add(new InventoryButton(Copy(window.m_takeAllButton, window.m_player, "Put away", () => ChestMover.PutAway(Player.m_localPlayer)), () => options.QuickStack.Value, 1, 0f, 1f));
            s_buttons.Add(new InventoryButton(Copy(window.m_takeAllButton, window.m_player, "Restock", () => ChestMover.Restock(Player.m_localPlayer)), () => options.Restock.Value, 2, 0f, 1f));
            s_buttons.Add(new InventoryButton(Copy(window.m_takeAllButton, window.m_player, "Search", ChestSearch.Toggle), () => options.ChestSearch.Value, 3, 0f, 0.5f));
            s_buttons.Add(new InventoryButton(Copy(window.m_takeAllButton, window.m_player, "Trash", TrashCan.Use), () => options.TrashCan.Value, 3, 0.5f, 0.5f));
            MakeChestButton(window);
        }

        /// <summary>One step further in the row that the game's own two buttons make.</summary>
        private static void MakeChestButton(InventoryGui window)
        {
            RectTransform takeAll = (RectTransform)window.m_takeAllButton.transform;
            RectTransform stackAll = (RectTransform)window.m_stackAllButton.transform;
            s_sortChest = Copy(window.m_stackAllButton, stackAll.parent, "Sort", SortOpenChest);
            RectTransform area = (RectTransform)s_sortChest.transform;
            Vector2 step = stackAll.anchoredPosition - takeAll.anchoredPosition;
            bool isInRow = step.magnitude > 1f && takeAll.parent == stackAll.parent;
            area.anchoredPosition = stackAll.anchoredPosition + (isInRow ? step : new Vector2(0f, -stackAll.rect.height - Gap));
        }

        private static void SortOpenChest()
        {
            Container chest = GameAccess.OpenChest(InventoryGui.instance);
            if (chest != null && GameAccess.DraggedItem(InventoryGui.instance) == null)
            {
                ItemSorter.SortChest(chest);
            }
        }

        private static Button Copy(Button original, Transform parent, string text, UnityAction onClick)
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

        private static void PlaceInGearPanel()
        {
            Rect space = GearPanel.ButtonArea;
            Vector2 lineSize = new Vector2(space.width, (space.height / LineCount) - Gap);
            foreach (InventoryButton button in s_buttons)
            {
                Vector2 place = new Vector2(space.x + (button.Start * (lineSize.x + Gap)), -space.y - (button.Line * (lineSize.y + Gap)));
                button.Place(GearPanel.Panel, new Vector2(0f, 1f), new Vector2(0f, 1f), place, new Vector2((lineSize.x * button.Part) - (button.Part < 1f ? Gap * 0.5f : 0f), lineSize.y));
            }
        }

        private static void PlaceAbove(RectTransform panel)
        {
            for (int i = 0; i < s_buttons.Count; i++)
            {
                Vector2 place = new Vector2(i * (WidthAbove + Gap), HeightAbove + Gap);
                s_buttons[i].Place(panel, new Vector2(0f, 1f), new Vector2(0f, 1f), place, new Vector2(WidthAbove, HeightAbove));
            }
        }

        private sealed class InventoryButton
        {
            private readonly Button _button;
            private readonly Func<bool> _isOn;

            public InventoryButton(Button button, Func<bool> isOn, int line, float start, float part)
            {
                _button = button;
                _isOn = isOn;
                Line = line;
                Start = start;
                Part = part;
            }

            public int Line { get; }

            public float Start { get; }

            public float Part { get; }

            public bool Exists => _button != null;

            public void Update() => _button.gameObject.SetActive(_isOn());

            public void Destroy()
            {
                if (Exists)
                {
                    UnityEngine.Object.Destroy(_button.gameObject);
                }
            }

            public void Place(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 topLeft, Vector2 size)
            {
                RectTransform area = (RectTransform)_button.transform;
                if (area.parent != parent)
                {
                    area.SetParent(parent, false);
                }

                area.anchorMin = anchorMin;
                area.anchorMax = anchorMax;
                area.pivot = new Vector2(0f, 1f);
                area.anchoredPosition = topLeft;
                area.sizeDelta = size;
            }
        }
    }
}
