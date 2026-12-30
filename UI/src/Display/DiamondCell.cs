using RyfylkiUI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Display
{
    /// <summary>A diamond with a picture, a key at the top and an amount or time at the bottom.</summary>
    internal sealed class DiamondCell
    {
        private const float IconPart = 1.08f;
        private const float EmptyLook = 0.55f;
        private static readonly Color s_markedColor = new Color(0.62f, 0.36f, 0.08f, 0.9f);

        private readonly Image _back;
        private readonly Image _icon;
        private readonly Image _shade;
        private readonly Image _edge;
        private readonly TMP_Text _key;
        private readonly TMP_Text _amount;

        public DiamondCell(RectTransform parent, string name, Vector2 middle, float half, float textSize)
        {
            Area = UiParts.MakeArea(parent, name);
            UiParts.PlaceMiddle(Area, middle, Vector2.one * (half * 2f));
            _back = MakeLayer("Back", Drawings.Diamond, UiParts.Dark);
            _icon = MakeLayer("Icon", null, Color.white);
            _icon.preserveAspect = true;
            UiParts.PlaceMiddle(_icon.rectTransform, Vector2.one * half, Vector2.one * (half * IconPart));
            _shade = MakeLayer("Shade", Drawings.Diamond, new Color(0f, 0f, 0f, 0.6f));
            _shade.type = Image.Type.Filled;
            _shade.fillMethod = Image.FillMethod.Vertical;
            _shade.fillOrigin = (int)Image.OriginVertical.Top;
            _shade.fillAmount = 0f;
            _edge = MakeLayer("Edge", Drawings.DiamondEdge, Color.white);
            _key = UiParts.MakeText(Area, "Key", textSize, UiParts.Gold, TextAlignmentOptions.Center);
            _amount = UiParts.MakeText(Area, "Amount", textSize, UiParts.Parchment, TextAlignmentOptions.Center);
            UiParts.PlaceMiddle(_key.rectTransform, new Vector2(half, half * 1.68f), new Vector2(half * 2f, textSize + 4f));
            UiParts.PlaceMiddle(_amount.rectTransform, new Vector2(half, half * 0.4f), new Vector2(half * 2f, textSize + 4f));
        }

        public RectTransform Area { get; }

        public void ShowEmpty(string key)
        {
            Show(null, key, string.Empty);
            SetMarked(false);
        }

        public void Show(Sprite icon, string key, string amount)
        {
            bool isFilled = icon != null;
            _icon.enabled = isFilled;
            _icon.sprite = icon;
            _icon.color = Color.white;
            _key.text = key;
            _key.alpha = isFilled ? 1f : EmptyLook;
            _amount.text = amount;
            _edge.color = new Color(1f, 1f, 1f, isFilled ? 1f : EmptyLook);
        }

        public void SetMarked(bool isMarked) => _back.color = isMarked ? s_markedColor : UiParts.Dark;

        public void SetIconColor(Color color) => _icon.color = color;

        /// <summary>1 covers the whole diamond, 0 nothing.</summary>
        public void SetShade(float part) => _shade.fillAmount = part;

        private Image MakeLayer(string name, Sprite sprite, Color color)
        {
            Image layer = UiParts.MakeImage(Area, name, sprite, color);
            UiParts.Fill(layer.rectTransform);
            return layer;
        }
    }
}
