using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiSettlers.Mining
{
    /// <summary>A picture among the icons to the right on the large map. A click on it turns a setting on and off.</summary>
    internal sealed class MapSwitch
    {
        /// <summary>The switches of the other Ryfylki mods start with this too.</summary>
        private const string NamePrefix = "Ryfylki";

        private readonly string _name;
        private readonly ConfigEntry<bool> _setting;
        private Image _image;
        private Vector2 _firstPlace;
        private Vector2 _step;

        public MapSwitch(string name, ConfigEntry<bool> setting)
        {
            _name = NamePrefix + name;
            _setting = setting;
        }

        /// <summary>White when the setting is on and grey when not, like the game's own icons.</summary>
        public void Update(Minimap map, Sprite picture)
        {
            if (_image == null)
            {
                _image = Make(map, picture);
            }

            _image.color = _setting.Value ? Color.white : Color.gray;
            MoveBelowOthers();
        }

        /// <summary>Quality of Life+ always takes the first places, and can add its switches before or after this one.</summary>
        private void MoveBelowOthers()
        {
            RectTransform area = _image.rectTransform;
            int others = area.parent.Cast<Transform>().Count(child => child != area && child.name.StartsWith(NamePrefix));
            area.anchoredPosition = _firstPlace + _step * others;
        }

        /// <summary>The panel with the skull and the boss gets one more place at the bottom, and grows upwards.</summary>
        private Image Make(Minimap map, Sprite sprite)
        {
            RectTransform boss = (RectTransform)map.m_selectedIconBoss.transform.parent;
            RectTransform death = (RectTransform)map.m_selectedIconDeath.transform.parent;
            RectTransform panel = (RectTransform)boss.parent;
            _step = boss.anchoredPosition - death.anchoredPosition;
            _firstPlace = boss.anchoredPosition + _step;
            float extra = Mathf.Abs(_step.y);
            panel.sizeDelta += new Vector2(0f, extra);
            panel.anchoredPosition += new Vector2(0f, extra * panel.pivot.y);

            RectTransform area = (RectTransform)new GameObject(_name, typeof(RectTransform)).transform;
            area.SetParent(panel, false);
            area.anchorMin = boss.anchorMin;
            area.anchorMax = boss.anchorMax;
            area.pivot = boss.pivot;
            area.sizeDelta = boss.sizeDelta;

            Image picture = area.gameObject.AddComponent<Image>();
            picture.sprite = sprite;
            picture.preserveAspect = true;
            Button button = area.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => _setting.Value = !_setting.Value);
            return picture;
        }
    }
}
