using RyfylkiUI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Display
{
    /// <summary>A bar in a forged frame. A pale part shows for a moment how much was lost.</summary>
    internal sealed class StatusBar
    {
        public const float Width = 300f;
        private const float Height = 28f;
        private const float Edge = 4f;
        private const float TextMargin = 11f;
        private const float SecondsOfFlash = 0.8f;
        private const float FlashSpeed = 16f;
        private const float LossSpeed = 0.35f;
        private const float WaitBeforeLoss = 0.4f;

        private readonly RectTransform _area;
        private readonly Image _fill;
        private readonly Image _loss;
        private readonly Image _frame;
        private readonly TMP_Text _numbers;
        private float _shownLoss;
        private float _lossStart;
        private float _flashEnd;

        public StatusBar(RectTransform parent, string name, Color color, float top)
        {
            _area = GamePanels.MakeArea(parent, "Ryfylki" + name, new Rect(0f, top, Width, Height));
            UiParts.Fill(UiParts.MakeImage(_area, "Back", Drawings.Plate, UiParts.Dark).rectTransform, 1f);
            RectTransform inside = UiParts.MakeArea(_area, "Inside");
            UiParts.Fill(inside, Edge);
            Sprite shine = GameSprites.Find("bar_gradient");
            _loss = MakeFill(inside, "Loss", shine, Color.Lerp(color, Color.white, 0.6f));
            _fill = MakeFill(inside, "Fill", shine, color);
            _frame = UiParts.MakeImage(_area, "Frame", Drawings.Frame, Color.white);
            UiParts.Fill(_frame.rectTransform);
            _numbers = UiParts.MakeText(_area, "Numbers", 17f, UiParts.Parchment, TextAlignmentOptions.MidlineLeft);
            UiParts.Fill(_numbers.rectTransform);
            _numbers.rectTransform.offsetMin = new Vector2(TextMargin, 0f);
            _numbers.rectTransform.offsetMax = new Vector2(-TextMargin, 0f);
        }

        public void SetShown(bool isShown) => _area.gameObject.SetActive(isShown);

        public void Flash() => _flashEnd = Time.time + SecondsOfFlash;

        public void Show(float current, float most)
        {
            float part = most <= 0f ? 0f : Mathf.Clamp01(current / most);
            SetPart(_fill, part);
            ShowLoss(part);
            ShowNumbers(current, most);
            bool isFlashing = Time.time < _flashEnd && Mathf.Sin(Time.time * FlashSpeed) > 0f;
            _frame.color = isFlashing ? new Color(1f, 0.25f, 0.2f) : Color.white;
        }

        private static Image MakeFill(RectTransform parent, string name, Sprite sprite, Color color)
        {
            Image fill = UiParts.MakeImage(parent, name, sprite, color);
            UiParts.Fill(fill.rectTransform);
            return fill;
        }

        private static void SetPart(Image fill, float part) => fill.rectTransform.anchorMax = new Vector2(part, 1f);

        private void ShowLoss(float part)
        {
            if (part >= _shownLoss)
            {
                _shownLoss = part;
                _lossStart = Time.time + WaitBeforeLoss;
            }
            else if (Time.time > _lossStart)
            {
                _shownLoss = Mathf.MoveTowards(_shownLoss, part, LossSpeed * Time.deltaTime);
            }

            SetPart(_loss, _shownLoss);
        }

        private void ShowNumbers(float current, float most)
        {
            BarText side = UiPlugin.Options.BarNumbers.Value;
            _numbers.enabled = side != BarText.Off;
            if (_numbers.enabled)
            {
                _numbers.alignment = side == BarText.Left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
                _numbers.SetText("{0}/{1}", Mathf.Ceil(current), Mathf.Ceil(most));
            }
        }
    }
}
