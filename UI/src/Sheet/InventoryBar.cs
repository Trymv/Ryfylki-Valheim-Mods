using System;
using System.Collections.Generic;
using Ryfylki.Shared;
using RyfylkiUI.Common;
using RyfylkiUI.Slots;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Sheet
{
    /// <summary>
    /// A row on the board of the inventory, above the items: the search field, and buttons that let Quality of Life+ sort,
    /// restock, put away and destroy. The board grows by the height of the row.
    /// </summary>
    internal static class InventoryBar
    {
        private const float Left = 7f;
        private const float Top = 6f;
        private const float Width = 554f;
        private const float Height = 34f;
        private const float SpaceForRow = 42f;
        private const float Gap = 6f;

        private static readonly List<BarButton> s_buttons = new List<BarButton>();
        private static InventoryGui s_window;
        private static Vector2 s_normalGridTop;
        private static float s_addedHeight;

        private static bool IsWanted => UiPlugin.Options.ButtonBar.Value && !OldQualityOfLife.IsInstalled;

        /// <summary>The game has just written the size without this row.</summary>
        public static void AfterResize(InventoryGui window)
        {
            s_addedHeight = 0f;
            MakeRoom(window);
        }

        public static void Show(InventoryGui window)
        {
            MakeRoom(window);
            if (s_buttons.Count == 0 || s_buttons.Exists(button => !button.Exists))
            {
                MakeButtons(window);
            }

            float right = Left + Width;
            foreach (BarButton button in s_buttons)
            {
                right = button.PlaceLeftOf(right);
            }

            SearchField.Show(window, new Rect(Left, Top, right - Left, Height), IsWanted);
        }

        private static void MakeRoom(InventoryGui window)
        {
            RectTransform grid = (RectTransform)window.m_playerGrid.transform;
            if (s_window != window)
            {
                s_window = window;
                s_normalGridTop = grid.offsetMax;
                s_addedHeight = 0f;
            }

            float wantedHeight = IsWanted ? SpaceForRow : 0f;
            window.m_player.sizeDelta += new Vector2(0f, wantedHeight - s_addedHeight);
            s_addedHeight = wantedHeight;
            grid.offsetMax = s_normalGridTop - new Vector2(0f, wantedHeight);
        }

        /// <summary>From right to left.</summary>
        private static void MakeButtons(InventoryGui window)
        {
            s_buttons.ForEach(button => button.Destroy());
            s_buttons.Clear();
            s_buttons.Add(new BarButton(window, string.Empty, ModLinks.Trash, Height));
            s_buttons.Add(new BarButton(window, "Store", ModLinks.Store, 88f));
            s_buttons.Add(new BarButton(window, "Restock", ModLinks.Restock, 100f));
            s_buttons.Add(new BarButton(window, "Sort", ModLinks.Sort, 88f));
            s_buttons[0].AddPicture(Drawings.Bin);
        }

        private sealed class BarButton
        {
            private readonly Button _button;
            private readonly string _feature;
            private readonly float _width;

            public BarButton(InventoryGui window, string text, string feature, float width)
            {
                _feature = feature;
                _width = width;
                _button = GamePanels.CopyButton(window.m_takeAllButton, window.m_player, text, Click);
                _button.name = "RyfylkiButton " + feature;
            }

            public bool Exists => _button != null;

            private bool IsOn => IsWanted && (ModLinks.Find<Func<string, bool>>(ModLinks.IsFeatureOn)?.Invoke(_feature) ?? false);

            public void AddPicture(Sprite sprite)
            {
                Image picture = UiParts.MakeImage(_button.transform, "RyfylkiPicture", sprite, UiParts.Parchment);
                UiParts.Fill(picture.rectTransform, 6f);
                picture.preserveAspect = true;
            }

            /// <summary>Gives the right edge for the next one back.</summary>
            public float PlaceLeftOf(float right)
            {
                bool isOn = IsOn;
                _button.gameObject.SetActive(isOn);
                if (!isOn)
                {
                    return right;
                }

                GamePanels.Place((RectTransform)_button.transform, new Rect(right - _width, Top, _width, Height));
                return right - _width - Gap;
            }

            public void Destroy()
            {
                if (Exists)
                {
                    UnityEngine.Object.Destroy(_button.gameObject);
                }
            }

            private void Click() => ModLinks.Find<Action>(_feature)?.Invoke();
        }
    }
}
