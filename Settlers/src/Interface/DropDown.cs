using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Common;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>
    /// A button that opens a list to choose from. The list lies on top of everything else in the window: it is drawn last, and
    /// gets the mouse first. Only one list is open at a time.
    /// </summary>
    internal static class DropDown
    {
        private const float LineHeight = 30f;
        private const float Border = 5f;
        private const float ArrowWidth = 30f;
        private const int MostLines = 16;
        private const int LinesForScroll = 3;

        private static readonly Color s_hovered = new Color(0.78f, 0.48f, 0.15f, 0.35f);

        private static string s_open;
        private static IReadOnlyList<string> s_choices;
        private static string s_current;
        private static Action<int> s_onChosen;

        /// <summary>The first line that is shown of a long list.</summary>
        private static int s_first;

        /// <summary>In the window, not in the part of it that scrolls. Unknown until the button was drawn once with the list open.</summary>
        private static Rect? s_button;

        /// <summary>Where the mouse is in the window. Inside areas that scroll the same mouse has other numbers.</summary>
        private static Vector2 s_mouse;

        public static bool IsOpen => s_open != null;

        /// <summary>Things below the list must not show tooltips.</summary>
        public static bool IsMouseOverList => IsOpen && s_button.HasValue && ListPlace().Contains(s_mouse);

        public static void Close()
        {
            s_open = null;
            s_button = null;
            s_first = 0;
        }

        /// <param name="name">Different for each list in the window.</param>
        /// <param name="current">What the button shows.</param>
        /// <param name="choices">The text of each choice.</param>
        /// <param name="onChosen">Gets the number of the choice.</param>
        public static void Draw(string name, string current, IReadOnlyList<string> choices, float width, Action<int> onChosen)
        {
            bool isPressed = GUILayout.Button(GUIContent.none, WindowStyles.Choice, GUILayout.Width(width), GUILayout.Height(Controls.LineHeight));
            if (Event.current.type == EventType.Repaint)
            {
                DrawChosen(GUILayoutUtility.GetLastRect(), current);
            }

            if (isPressed)
            {
                Close();
                s_open = name;
            }

            if (s_open != name)
            {
                return;
            }

            s_choices = choices;
            s_current = current;
            s_onChosen = onChosen;
            if (Event.current.type == EventType.Repaint)
            {
                Rect button = GUILayoutUtility.GetLastRect();
                button.position += s_mouse - Event.current.mousePosition;
                s_button = button;
            }
        }

        /// <summary>Call this before anything else in the window is drawn, so a click on the list does not reach what is below it.</summary>
        public static void ReadMouse()
        {
            Event now = Event.current;
            s_mouse = now.mousePosition;
            if (!IsOpen || !s_button.HasValue)
            {
                return;
            }

            if (now.type == EventType.MouseDown)
            {
                ChooseAtMouse();
                Close();
                now.Use();
            }
            else if (now.type == EventType.ScrollWheel && IsMouseOverList && s_choices.Count > MostLines)
            {
                Scroll(now.delta.y > 0f ? LinesForScroll : -LinesForScroll);
                now.Use();
            }
            else if (now.type == EventType.ScrollWheel)
            {
                Close();
            }
        }

        /// <summary>Call this after everything else in the window.</summary>
        public static void DrawList()
        {
            if (!IsOpen || !s_button.HasValue || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Rect list = ListPlace();
            GUI.Box(new Rect(list.x, list.y - Border, list.width, list.height + Border * 2f), GUIContent.none, WindowStyles.List);
            Scroll(0);
            for (int i = s_first; i < s_first + ShownLines; i++)
            {
                Rect line = LineAt(list, i);
                if (line.Contains(s_mouse))
                {
                    ItemPainter.Fill(new Rect(line.x + Border, line.y, line.width - Border * 2f, line.height), s_hovered);
                }

                GUI.contentColor = s_choices[i] == s_current ? WindowStyles.Orange.gamma : Color.white;
                GUI.Label(line, s_choices[i], WindowStyles.ListLine);
                GUI.contentColor = Color.white;
            }

            DrawScrollMark(list);
        }

        private static int ShownLines => Mathf.Min(MostLines, s_choices.Count);

        /// <summary>Never beyond the ends of the list.</summary>
        private static void Scroll(int lines) => s_first = Mathf.Clamp(s_first + lines, 0, s_choices.Count - ShownLines);

        /// <summary>Shows which part of a long list is visible.</summary>
        private static void DrawScrollMark(Rect list)
        {
            const float width = 6f;
            if (s_choices.Count > MostLines)
            {
                float height = list.height * MostLines / s_choices.Count;
                ItemPainter.Fill(new Rect(list.xMax - width - Border, list.y + list.height * s_first / s_choices.Count, width, height), s_hovered);
            }
        }

        private static void DrawChosen(Rect button, string current)
        {
            Controls.DrawShadowed(new Rect(button.x, button.y, button.width - ArrowWidth, button.height), current, WindowStyles.ListLine);
            Controls.DrawShadowed(new Rect(button.xMax - ArrowWidth, button.y, ArrowWidth - 6f, button.height), "▼", WindowStyles.ButtonText);
        }

        private static void ChooseAtMouse()
        {
            Rect list = ListPlace();
            Action<int> onChosen = s_onChosen;
            foreach (int index in Enumerable.Range(s_first, ShownLines).Where(index => LineAt(list, index).Contains(s_mouse)))
            {
                CityWindow.AfterDrawing(() => onChosen(index));
            }
        }

        /// <summary>Below the button, or higher up when there is no room for the whole list.</summary>
        private static Rect ListPlace()
        {
            Rect button = s_button ?? Rect.zero;
            float height = ShownLines * LineHeight;
            float top = Mathf.Max(Border, Mathf.Min(button.yMax + Border, GuiTools.DesignHeight - height - Border));
            return new Rect(button.x, top, button.width, height);
        }

        private static Rect LineAt(Rect list, int index) => new Rect(list.x, list.y + (index - s_first) * LineHeight, list.width, LineHeight);
    }
}
