using System.Collections.Generic;
using BepInEx.Configuration;
using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Common;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>
    /// Copies of the game's own buttons above the inventory, and one beside those of the open chest. Ryfylki - UI has its own
    /// buttons for the inventory.
    /// </summary>
    internal static class InventoryButtons
    {
        private const float Gap = 4f;
        private const float WidthAbove = 110f;
        private const float HeightAbove = 30f;

        private static readonly List<InventoryButton> s_buttons = new List<InventoryButton>();
        private static Button s_sortChest;

        public static void Show()
        {
            InventoryGui window = InventoryGui.instance;
            if (s_buttons.Count == 0 || s_buttons.Exists(button => !button.Exists))
            {
                MakeAll(window);
            }

            s_buttons.ForEach(button => button.Update());

            s_sortChest.gameObject.SetActive(QualityOfLifePlugin.Options.SortButtons.Value);
        }

        private static void MakeAll(InventoryGui window)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            s_buttons.ForEach(button => button.Destroy());
            s_buttons.Clear();
            if (s_sortChest != null)
            {
                Object.Destroy(s_sortChest.gameObject);
            }

            Add(window, "Sort", () => ItemSorter.SortPlayer(Player.m_localPlayer), options.SortButtons);
            Add(window, "Put away", () => ChestMover.PutAway(Player.m_localPlayer), options.QuickStack);
            Add(window, "Restock", () => ChestMover.Restock(Player.m_localPlayer), options.Restock);
            Add(window, "Search", ChestSearch.Toggle, options.ChestSearch);
            Add(window, "Trash", TrashCan.Use, options.TrashCan);
            MakeChestButton(window);
        }

        /// <summary>From left to right above the inventory.</summary>
        private static void Add(InventoryGui window, string text, UnityAction onClick, ConfigEntry<bool> setting)
        {
            Button button = GamePanels.CopyButton(window.m_takeAllButton, window.m_player, text, onClick);
            GamePanels.Place((RectTransform)button.transform, new Rect(s_buttons.Count * (WidthAbove + Gap), -HeightAbove - Gap, WidthAbove, HeightAbove));
            s_buttons.Add(new InventoryButton(button, setting));
        }

        /// <summary>One step further in the row that the game's own two buttons make.</summary>
        private static void MakeChestButton(InventoryGui window)
        {
            RectTransform takeAll = (RectTransform)window.m_takeAllButton.transform;
            RectTransform stackAll = (RectTransform)window.m_stackAllButton.transform;
            s_sortChest = GamePanels.CopyButton(window.m_stackAllButton, stackAll.parent, "Sort", SortOpenChest);
            RectTransform area = (RectTransform)s_sortChest.transform;
            Vector2 step = stackAll.anchoredPosition - takeAll.anchoredPosition;
            bool isInRow = step.magnitude > 1f && takeAll.parent == stackAll.parent;
            area.anchoredPosition = stackAll.anchoredPosition + (isInRow ? step : new Vector2(0f, -stackAll.rect.height - Gap));
        }

        private static void SortOpenChest()
        {
            Container chest = GameAccess.OpenChest(InventoryGui.instance);
            if (chest != null && GameAccess.DraggedItem(InventoryGui.instance) == null && !SharedChest.MustWait(SortOpenChest))
            {
                ItemSorter.SortChest(chest);
            }
        }

        private sealed class InventoryButton
        {
            private readonly Button _button;
            private readonly ConfigEntry<bool> _setting;

            public InventoryButton(Button button, ConfigEntry<bool> setting)
            {
                _button = button;
                _setting = setting;
            }

            public bool Exists => _button != null;

            public void Update() => _button.gameObject.SetActive(_setting.Value && !UiMod.IsInstalled);

            public void Destroy()
            {
                if (Exists)
                {
                    Object.Destroy(_button.gameObject);
                }
            }
        }
    }
}
