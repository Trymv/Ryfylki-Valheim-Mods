using Jotunn.Managers;
using RyfylkiSettlers.Common;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The look of the window. Sizes are for a screen that is 1080 high, because the window scales itself.</summary>
    internal static class WindowStyles
    {
        private const int ControlMargin = 2;

        public static Color Orange { get; } = new Color(1f, 0.631f, 0.235f);

        public static Color Beige { get; } = new Color(0.85f, 0.725f, 0.533f);

        public static Color Grey { get; } = new Color(0.78f, 0.75f, 0.7f);

        public static Color Red { get; } = new Color(1f, 0.33f, 0.27f);

        public static Color Green { get; } = new Color(0.5f, 0.87f, 0.4f);

        public static GUIStyle Board { get; private set; }

        public static GUIStyle Panel { get; private set; }

        public static GUIStyle Row { get; private set; }

        /// <summary>The name of the page.</summary>
        public static GUIStyle Title { get; private set; }

        public static GUIStyle Heading { get; private set; }

        public static GUIStyle Text { get; private set; }

        public static GUIStyle ButtonText { get; private set; }

        public static GUIStyle DangerText { get; private set; }

        public static GUIStyle BarText { get; private set; }

        public static GUIStyle Button { get; private set; }

        public static GUIStyle DangerButton { get; private set; }

        public static GUIStyle Tab { get; private set; }

        public static GUIStyle ChosenTab { get; private set; }

        public static GUIStyle Field { get; private set; }

        /// <summary>The button of a list to choose from.</summary>
        public static GUIStyle Choice { get; private set; }

        public static GUIStyle ListLine { get; private set; }

        public static GUIStyle List { get; private set; }

        public static GUIStyle Frame { get; private set; }

        public static GUIStyle Knob { get; private set; }

        public static GUIStyle CellName { get; private set; }

        public static GUIStyle CellQuality { get; private set; }

        public static GUIStyle CellAmount { get; private set; }

        public static GUIStyle Tooltip { get; private set; }

        /// <summary>Has the scroll bar of the window.</summary>
        public static GUISkin Skin { get; private set; }

        /// <summary>Call this before drawing. The pictures can be lost when the game loads another world.</summary>
        public static void Prepare()
        {
            if (Board != null && Board.normal.background != null)
            {
                return;
            }

            MakeTexts();
            MakeAreas();
            MakeButtons();
            MakeFields();
            MakeSkin();
        }

        private static void MakeTexts()
        {
            Text = MakeText(17, Color.white, TextAnchor.MiddleLeft);
            ButtonText = MakeText(17, Orange, TextAnchor.MiddleCenter);
            DangerText = MakeText(17, new Color(1f, 0.88f, 0.78f), TextAnchor.MiddleCenter);
            BarText = MakeText(14, Color.white, TextAnchor.MiddleCenter);
            Title = MakeRunes(44, TextAnchor.MiddleCenter);
            Heading = MakeRunes(27, TextAnchor.MiddleLeft);
            CellName = MakeCellText(TextAnchor.MiddleCenter, 14, new Color(0.55f, 0.78f, 1f));
            CellQuality = MakeCellText(TextAnchor.UpperRight, 16, new Color(1f, 0.68f, 0.12f));
            CellAmount = MakeCellText(TextAnchor.LowerCenter, 14, Color.white);
        }

        private static void MakeAreas()
        {
            Board = MakeBox(WindowArt.Board);
            Panel = MakeBox(WindowArt.Panel);
            Panel.padding = new RectOffset(18, 18, 8, 12);
            Panel.margin = new RectOffset(0, 0, 0, 12);
            Row = new GUIStyle { padding = new RectOffset(10, 6, 3, 3), margin = new RectOffset(0, 0, 3, 0) };
            Row.normal.background = WindowArt.Plain(new Color(1f, 1f, 1f, 0.05f));
            Frame = MakeBox(WindowArt.Frame);
            List = MakeBox(WindowArt.SolidPanel);
            Tooltip = new GUIStyle(MakeText(16, Color.white, TextAnchor.UpperLeft)) { border = WindowArt.SolidPanel.Border, richText = true, wordWrap = true, padding = new RectOffset(14, 14, 10, 10) };
            Tooltip.normal.background = WindowArt.SolidPanel.Picture;
        }

        private static void MakeButtons()
        {
            Button = MakeButton(WindowArt.Button, WindowArt.HoveredButton, WindowArt.PressedButton);
            DangerButton = MakeButton(WindowArt.DangerButton, WindowArt.HoveredDangerButton, WindowArt.PressedButton);
            Tab = MakeButton(WindowArt.Tab, WindowArt.HoveredTab, WindowArt.ChosenTab);
            ChosenTab = MakeButton(WindowArt.ChosenTab, WindowArt.ChosenTab, WindowArt.ChosenTab);
            Choice = MakeButton(WindowArt.Field, WindowArt.HoveredField, WindowArt.Field);
        }

        private static void MakeFields()
        {
            Field = new GUIStyle(GUI.skin.textField) { font = Text.font, fontSize = 17, alignment = TextAnchor.MiddleLeft, border = WindowArt.Field.Border, padding = new RectOffset(12, 8, 2, 2), margin = MakeMargin() };
            SetPictures(Field, WindowArt.Field.Picture, WindowArt.HoveredField.Picture, WindowArt.HoveredField.Picture);
            Field.focused.background = WindowArt.HoveredField.Picture;
            Field.focused.textColor = Color.white;
            Field.normal.textColor = Color.white;
            Field.hover.textColor = Color.white;
            Field.active.textColor = Color.white;
            ListLine = new GUIStyle(Text) { padding = new RectOffset(14, 8, 0, 0) };
            Knob = new GUIStyle { fixedWidth = 24f, fixedHeight = 24f };
            Knob.normal.background = WindowArt.Knob.Picture;
        }

        private static void MakeSkin()
        {
            Skin = Object.Instantiate(GUI.skin);
            Skin.hideFlags = HideFlags.HideAndDontSave;
            GUIStyle bar = new GUIStyle(GUI.skin.verticalScrollbar) { fixedWidth = 12f, border = new RectOffset(), margin = new RectOffset(8, 0, 0, 0), padding = new RectOffset(2, 2, 2, 2) };
            bar.normal.background = WindowArt.Plain(new Color(0f, 0f, 0f, 0.55f));
            GUIStyle thumb = new GUIStyle(GUI.skin.verticalScrollbarThumb) { fixedWidth = 8f, border = new RectOffset() };
            Texture2D bronze = WindowArt.Plain(new Color(0.62f, 0.4f, 0.16f));
            Texture2D gold = WindowArt.Plain(new Color(0.86f, 0.58f, 0.24f));
            SetPictures(thumb, bronze, gold, gold);
            Skin.verticalScrollbar = bar;
            Skin.verticalScrollbarThumb = thumb;
        }

        /// <summary>The same for all controls, so everything in a line has the same height.</summary>
        private static RectOffset MakeMargin() => new RectOffset(ControlMargin, ControlMargin, ControlMargin, ControlMargin);

        private static GUIStyle MakeText(int size, Color color, TextAnchor anchor)
        {
            GUIStyle style = new GUIStyle(GuiTools.Label(size, anchor)) { fontSize = size, clipping = TextClipping.Clip, margin = MakeMargin(), padding = new RectOffset() };
            style.normal.textColor = color.gamma;
            style.hover.textColor = color.gamma;
            return style;
        }

        /// <summary>The letters that the game uses for the names of its windows.</summary>
        private static GUIStyle MakeRunes(int size, TextAnchor anchor)
        {
            GUIStyle style = MakeText(size, Orange, anchor);
            Font runes = GUIManager.Instance.NorseBold;
            style.font = runes == null ? style.font : runes;
            return style;
        }

        private static GUIStyle MakeCellText(TextAnchor anchor, int size, Color color)
        {
            return new GUIStyle(MakeText(size, color, anchor)) { wordWrap = true, padding = new RectOffset(2, 2, 1, 1) };
        }

        private static GUIStyle MakeBox(WindowArt.Art art)
        {
            GUIStyle style = new GUIStyle { border = art.Border };
            style.normal.background = art.Picture;
            return style;
        }

        private static GUIStyle MakeButton(WindowArt.Art normal, WindowArt.Art hovered, WindowArt.Art pressed)
        {
            GUIStyle style = new GUIStyle { border = normal.Border, margin = MakeMargin() };
            SetPictures(style, normal.Picture, hovered.Picture, pressed.Picture);
            return style;
        }

        private static void SetPictures(GUIStyle style, Texture2D normal, Texture2D hovered, Texture2D pressed)
        {
            style.normal.background = normal;
            style.hover.background = hovered;
            style.active.background = pressed;
        }
    }
}
