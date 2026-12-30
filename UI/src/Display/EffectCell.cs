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
        public const float LineHeight = 80f;
        private const float Size = 58f;
        private const float TimeHeight = 20f;
        private const float FlashSpeed = 10f;
        private static readonly Color s_goodColor = new Color(0.2f, 0.36f, 0.17f, 0.85f);
        private static readonly Color s_badColor = new Color(0.5f, 0.13f, 0.12f, 0.85f);
        private static readonly Color s_flashColor = new Color(1f, 0.5f, 0.4f);

        private readonly RectTransform _area;
        private readonly Image _icon;
        private readonly TMP_Text _time;

        public EffectCell(RectTransform parent, bool isBad)
        {
            _area = GamePanels.MakeArea(parent, "RyfylkiEffect", new Rect(0f, 0f, Size, Size));
            UiParts.Fill(UiParts.MakeImage(_area, "Back", Drawings.Plate, isBad ? s_badColor : s_goodColor).rectTransform, 1f);
            _icon = UiParts.MakeImage(_area, "Icon", null, Color.white);
            _icon.preserveAspect = true;
            UiParts.Fill(_icon.rectTransform, 7f);
            UiParts.Fill(UiParts.MakeImage(_area, "Frame", Drawings.Frame, Color.white).rectTransform);
            _time = UiParts.MakeText(_area, "Time", 18f, UiParts.Parchment, TextAlignmentOptions.Center);
            GamePanels.Place(_time.rectTransform, new Rect(-10f, Size, Size + 20f, TimeHeight));
        }

        public void Show(StatusEffect effect, Vector2 topLeft)
        {
            _area.gameObject.SetActive(effect != null);
            if (effect == null)
            {
                return;
            }

            _area.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            _icon.sprite = effect.m_icon;
            _icon.color = effect.m_flashIcon && Mathf.Sin(Time.time * FlashSpeed) > 0f ? s_flashColor : Color.white;
            _time.text = effect.GetIconText();
        }
    }
}
