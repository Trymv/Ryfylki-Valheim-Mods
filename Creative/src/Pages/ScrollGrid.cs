using System;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>A list of cells that scrolls. Only the visible cells are drawn, as there can be a thousand items.</summary>
    internal sealed class ScrollGrid
    {
        private const float ScrollbarWidth = 18f;

        private readonly float _smallestCellWidth;
        private readonly float _cellHeight;
        private Vector2 _position;

        public ScrollGrid(float smallestCellWidth, float cellHeight)
        {
            _smallestCellWidth = smallestCellWidth;
            _cellHeight = cellHeight;
        }

        public void ScrollToTop() => _position = Vector2.zero;

        /// <param name="drawCell">Gets the number of the cell, its area, and whether the mouse is over it.</param>
        public void Draw(Rect area, int cellCount, Action<int, Rect, bool> drawCell)
        {
            float width = area.width - ScrollbarWidth;
            int columnCount = Mathf.Max(1, Mathf.FloorToInt(width / _smallestCellWidth));
            float cellWidth = width / columnCount;
            int rowCount = Mathf.CeilToInt(cellCount / (float)columnCount);
            _position = GUI.BeginScrollView(area, _position, new Rect(0f, 0f, width, rowCount * _cellHeight), false, true);
            Rect visible = new Rect(_position.x, _position.y, width, area.height);
            int first = Mathf.Max(0, Mathf.FloorToInt(_position.y / _cellHeight)) * columnCount;
            int last = Mathf.Min(cellCount, Mathf.CeilToInt((_position.y + area.height) / _cellHeight) * columnCount);
            for (int i = first; i < last; i++)
            {
                Rect cell = new Rect((i % columnCount) * cellWidth, (i / columnCount) * _cellHeight, cellWidth - 3f, _cellHeight - 3f);
                Vector2 mouse = Event.current.mousePosition;
                drawCell(i, cell, cell.Contains(mouse) && visible.Contains(mouse));
            }

            GUI.EndScrollView();
        }
    }
}
