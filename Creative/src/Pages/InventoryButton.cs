using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RyfylkiCreative.Pages
{
    /// <summary>The button next to the Craft tab, and the dark cover that hides the crafting panel behind the menu.</summary>
    internal sealed class InventoryButton
    {
        private const string OpenText = "CREATIVE";
        private const string CloseText = "CRAFTING";

        // How much of the panel its wooden frame takes. The frame is thinner at the bottom.
        private const float SideBorder = 0.014f;
        private const float TopBorder = 0.025f;
        private const float BottomBorder = 0.006f;
        private static readonly Color s_coverColor = new Color(0.07f, 0.055f, 0.045f, 1f);

        private readonly Action _onClick;
        private readonly Vector3[] _corners = new Vector3[4];
        private InventoryGui _inventory;
        private GameObject _cover;
        private Button _button;
        private TMP_Text _text;

        public InventoryButton(Action onClick)
        {
            _onClick = onClick;
        }

        public void Update(bool isMenuOpen)
        {
            if (_inventory != InventoryGui.instance || _button == null)
            {
                _inventory = InventoryGui.instance;
                Create();
            }

            _cover.SetActive(isMenuOpen);
            _text.text = isMenuOpen ? CloseText : OpenText;
            PlaceButton();
        }

        /// <summary>The part of the screen below the tabs, measured in the units of the menu.</summary>
        public Rect FindContentArea(float scale, out float titleTop)
        {
            Rect cover = FindScreenArea((RectTransform)_cover.transform, scale);
            Rect button = FindScreenArea((RectTransform)_button.transform, scale);
            titleTop = cover.y + 8f;
            return Rect.MinMaxRect(cover.x + 14f, button.yMax + 6f, cover.xMax - 14f, cover.yMax - 14f);
        }

        private void Create()
        {
            RectTransform panel = _inventory.m_crafting;
            _cover = new GameObject("RyfylkiCreativeCover", typeof(RectTransform), typeof(Image));
            RectTransform cover = (RectTransform)_cover.transform;
            cover.SetParent(panel, false);
            cover.anchorMin = new Vector2(SideBorder, BottomBorder);
            cover.anchorMax = new Vector2(1f - SideBorder, 1f - TopBorder);
            cover.offsetMin = Vector2.zero;
            cover.offsetMax = Vector2.zero;
            _cover.GetComponent<Image>().color = s_coverColor;
            _cover.SetActive(false);

            GameObject copy = UnityEngine.Object.Instantiate(_inventory.m_tabUpgrade.gameObject, _inventory.m_tabUpgrade.transform.parent);
            copy.name = "RyfylkiCreativeButton";
            foreach (UIGamePad gamePad in copy.GetComponentsInChildren<UIGamePad>(true))
            {
                UnityEngine.Object.Destroy(gamePad);
            }

            // The menu covers everything else in the panel, but not this button.
            copy.transform.SetParent(panel, true);
            cover.SetAsLastSibling();
            copy.transform.SetAsLastSibling();
            _text = copy.GetComponentsInChildren<TMP_Text>(true).First();
            _text.enableAutoSizing = true;
            _text.fontSizeMin = 8f;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
            _button = copy.GetComponent<Button>();
            _button.onClick = new Button.ButtonClickedEvent();
            _button.onClick.AddListener(Click);
            _button.interactable = true;
            copy.SetActive(true);
        }

        private void Click()
        {
            // Space and Enter would press a selected button again.
            EventSystem.current.SetSelectedGameObject(null);
            _onClick();
        }

        /// <summary>Takes the first free place in the row of tabs, as the game hides Upgrade away from a crafting station.</summary>
        private void PlaceButton()
        {
            Transform craft = _inventory.m_tabCraft.transform;
            Transform upgrade = _inventory.m_tabUpgrade.transform;
            Vector3 step = upgrade.position - craft.position;
            _button.transform.position = _inventory.m_tabUpgrade.gameObject.activeSelf ? upgrade.position + step : upgrade.position;
        }

        private Rect FindScreenArea(RectTransform item, float scale)
        {
            Canvas canvas = item.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            item.GetWorldCorners(_corners);
            Vector2 lowest = RectTransformUtility.WorldToScreenPoint(camera, _corners[0]);
            Vector2 highest = RectTransformUtility.WorldToScreenPoint(camera, _corners[2]);
            return Rect.MinMaxRect(lowest.x / scale, (Screen.height - highest.y) / scale, highest.x / scale, (Screen.height - lowest.y) / scale);
        }
    }
}
