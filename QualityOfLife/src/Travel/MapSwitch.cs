using System;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>A picture among the icons to the right on the large map. A click on it turns a setting on and off.</summary>
    internal sealed class MapSwitch
    {
        private static Minimap s_map;
        private static int s_switchesOnMap;

        private readonly string _name;
        private readonly ConfigEntry<bool> _setting;
        private readonly Func<Sprite> _findPicture;
        private Image _image;

        public MapSwitch(string name, ConfigEntry<bool> setting, Func<Sprite> findPicture)
        {
            _name = name;
            _setting = setting;
            _findPicture = findPicture;
        }

        /// <summary>White when the setting is on and grey when not, like the game's own icons.</summary>
        public void Update(Minimap map)
        {
            if (_image == null)
            {
                _image = Make(map);
            }

            _image.color = _setting.Value ? Color.white : Color.gray;
        }

        /// <summary>The panel with the skull and the boss gets one more place at the bottom, and grows upwards.</summary>
        private Image Make(Minimap map)
        {
            if (map != s_map)
            {
                s_map = map;
                s_switchesOnMap = 0;
            }

            s_switchesOnMap++;
            RectTransform boss = (RectTransform)map.m_selectedIconBoss.transform.parent;
            RectTransform death = (RectTransform)map.m_selectedIconDeath.transform.parent;
            RectTransform panel = (RectTransform)boss.parent;
            Vector2 step = boss.anchoredPosition - death.anchoredPosition;
            float extra = Mathf.Abs(step.y);
            panel.sizeDelta += new Vector2(0f, extra);
            panel.anchoredPosition += new Vector2(0f, extra * panel.pivot.y);

            GameObject icon = new GameObject(_name, typeof(RectTransform));
            RectTransform area = (RectTransform)icon.transform;
            area.SetParent(panel, false);
            area.anchorMin = boss.anchorMin;
            area.anchorMax = boss.anchorMax;
            area.pivot = boss.pivot;
            area.sizeDelta = boss.sizeDelta;
            area.anchoredPosition = boss.anchoredPosition + (step * s_switchesOnMap);

            Image picture = icon.AddComponent<Image>();
            picture.sprite = _findPicture();
            picture.preserveAspect = true;
            Button button = icon.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(Toggle);
            return picture;
        }

        private void Toggle() => _setting.Value = !_setting.Value;
    }
}
