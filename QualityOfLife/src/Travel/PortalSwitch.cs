using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>The portal picture among the icons to the right on the large map. It turns the portals on the map on and off.</summary>
    internal static class PortalSwitch
    {
        private static Image s_picture;

        /// <summary>White when the portals are shown and grey when not, like the game's own icons.</summary>
        public static void Update(Minimap map)
        {
            if (s_picture == null)
            {
                s_picture = Make(map);
            }

            s_picture.color = QualityOfLifePlugin.Options.PortalPins.Value ? Color.white : Color.gray;
        }

        /// <summary>The panel with the skull and the boss gets one more place at the bottom, and grows upwards.</summary>
        private static Image Make(Minimap map)
        {
            RectTransform boss = (RectTransform)map.m_selectedIconBoss.transform.parent;
            RectTransform death = (RectTransform)map.m_selectedIconDeath.transform.parent;
            RectTransform panel = (RectTransform)boss.parent;
            Vector2 step = boss.anchoredPosition - death.anchoredPosition;
            float extra = Mathf.Abs(step.y);
            panel.sizeDelta += new Vector2(0f, extra);
            panel.anchoredPosition += new Vector2(0f, extra * panel.pivot.y);

            GameObject icon = new GameObject("RyfylkiPortals", typeof(RectTransform));
            RectTransform area = (RectTransform)icon.transform;
            area.SetParent(panel, false);
            area.anchorMin = boss.anchorMin;
            area.anchorMax = boss.anchorMax;
            area.pivot = boss.pivot;
            area.sizeDelta = boss.sizeDelta;
            area.anchoredPosition = boss.anchoredPosition + step;

            Image picture = icon.AddComponent<Image>();
            picture.sprite = PortalIcon.Picture;
            Button button = icon.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(Toggle);
            return picture;
        }

        private static void Toggle() => QualityOfLifePlugin.Options.PortalPins.Value = !QualityOfLifePlugin.Options.PortalPins.Value;
    }
}
