using System.Linq;
using RyfylkiUI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Display
{
    /// <summary>One buff or debuff with the time that is left below it.</summary>
    internal sealed class EffectCell
    {
        public const float Step = 64f;
        private const float Size = 58f;
        private const float TextWidth = 62f;
        private const float TextHeight = 20f;
        /// <summary>So that only a text that is too wide gets smaller letters, and never one that is a little too high.</summary>
        private const float SpareHeight = 12f;
        private const float GapBelow = 2f;
        private const float NormalTextSize = 18f;
        private const float SmallestTextSize = 9f;
        private const float IconMargin = 10f;

        /// <summary>Below 1 makes the edge thicker than on the bars.</summary>
        private const float EdgeScale = 0.6f;
        private const float FlashSpeed = 10f;
        private static readonly Color s_flashColor = new Color(1f, 0.5f, 0.4f);

        private readonly RectTransform _area;
        private readonly Image _icon;
        private readonly TMP_Text _time;

        public EffectCell(RectTransform parent)
        {
            _area = GamePanels.MakeArea(parent, "RyfylkiEffect", new Rect(0f, 0f, Size, Size));
            _icon = UiParts.MakeImage(_area, "Icon", null, Color.white);
            _icon.preserveAspect = true;
            UiParts.Fill(_icon.rectTransform, IconMargin);
            Image edge = UiParts.MakeImage(_area, "Frame", Drawings.Frame, Color.white);
            edge.pixelsPerUnitMultiplier = EdgeScale;
            UiParts.Fill(edge.rectTransform);
            _time = UiParts.MakeText(_area, "Time", NormalTextSize, UiParts.Parchment, TextAlignmentOptions.Top);
            _time.enableAutoSizing = true;
            _time.fontSizeMin = SmallestTextSize;
            _time.fontSizeMax = NormalTextSize;
        }

        /// <summary>Gives the height back that the icon and its text need.</summary>
        public float Show(StatusEffect effect, Vector2 topLeft)
        {
            _area.gameObject.SetActive(effect != null);
            if (effect == null)
            {
                return 0f;
            }

            _area.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            _icon.sprite = effect.m_icon;
            _icon.color = effect.m_flashIcon && Mathf.Sin(Time.time * FlashSpeed) > 0f ? s_flashColor : Color.white;
            string text = SplitLongText(effect.GetIconText() ?? string.Empty);
            float textHeight = TextHeight * (text.Count(letter => letter == '\n') + 1);
            _time.text = text;
            GamePanels.Place(_time.rectTransform, new Rect((Size - TextWidth) * 0.5f, Size, TextWidth, textHeight + SpareHeight));
            return Size + textHeight + GapBelow;
        }

        /// <summary>A word and a number, such as "Comfort:10", is wider than the icon and gets two lines. A time such as 9:48 does not.</summary>
        private static string SplitLongText(string text)
        {
            int colon = text.IndexOf(':');
            return colon > 0 && char.IsLetter(text[colon - 1]) ? $"{text.Substring(0, colon)}\n{text.Substring(colon + 1).Trim()}" : text;
        }
    }
}
