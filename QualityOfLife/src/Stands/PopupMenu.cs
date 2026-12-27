using System;
using System.Collections.Generic;
using RyfylkiQualityOfLife.Common;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>A small list of buttons on top of a window. A click beside it closes it.</summary>
    internal sealed class PopupMenu
    {
        private const float LineHeight = 32f;
        private const float Gap = 3f;
        private const float Edge = 12f;

        private RectTransform _screen;

        public bool IsOpen => _screen != null;

        /// <param name="window">Everything is placed from the top left corner of this.</param>
        /// <param name="corner">The top left corner of the list. It is moved up when there is no room below.</param>
        /// <param name="lines">The text of each button and what it does.</param>
        /// <param name="columns">How many buttons stand beside each other.</param>
        /// <param name="columnWidth">The width of one button.</param>
        public void Open(RectTransform window, Vector2 corner, IReadOnlyList<KeyValuePair<string, Action>> lines, int columns, float columnWidth)
        {
            Close();
            _screen = MakeClickArea(window);
            int rows = Mathf.CeilToInt(lines.Count / (float)columns);
            Vector2 size = new Vector2((Edge * 2f) + (columns * (columnWidth + Gap)) - Gap, (Edge * 2f) + (rows * (LineHeight + Gap)) - Gap);
            float left = Mathf.Clamp(corner.x, 0f, Mathf.Max(0f, window.rect.width - size.x));
            float top = Mathf.Clamp(corner.y, 0f, Mathf.Max(0f, window.rect.height - size.y));
            RectTransform board = GamePanels.MakeArea(window, "RyfylkiPopup", new Rect(left, top, size.x, size.y));
            board.SetParent(_screen, true);
            GamePanels.AddBoard(board, InventoryGui.instance.m_player);
            for (int i = 0; i < lines.Count; i++)
            {
                AddLine(board, lines[i], new Rect(Edge + (i % columns * (columnWidth + Gap)), Edge + (i / columns * (LineHeight + Gap)), columnWidth, LineHeight));
            }
        }

        public void Close()
        {
            if (_screen != null)
            {
                UnityEngine.Object.Destroy(_screen.gameObject);
                _screen = null;
            }
        }

        private void AddLine(RectTransform board, KeyValuePair<string, Action> line, Rect place)
        {
            Button button = GamePanels.CopyButton(InventoryGui.instance.m_takeAllButton, board, line.Key, () =>
            {
                Close();
                line.Value();
            });
            button.gameObject.SetActive(true);
            GamePanels.Place((RectTransform)button.transform, place);
        }

        /// <summary>Invisible and larger than the screen.</summary>
        private RectTransform MakeClickArea(RectTransform window)
        {
            RectTransform area = new GameObject("RyfylkiClickArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(window, false);
            area.sizeDelta = new Vector2(10000f, 10000f);
            area.gameObject.AddComponent<Image>().color = Color.clear;
            UIInputHandler clicks = area.gameObject.AddComponent<UIInputHandler>();
            clicks.m_onLeftDown = _ => Close();
            clicks.m_onRightDown = _ => Close();
            return area;
        }
    }
}
