using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Common
{
    /// <summary>Pictures and texts for own windows and for the screen, in the font of the game.</summary>
    internal static class UiParts
    {
        public static Color Bronze { get; } = new Color(0.83f, 0.66f, 0.4f);

        public static Color Gold { get; } = new Color(1f, 0.79f, 0.36f);

        public static Color Parchment { get; } = new Color(0.93f, 0.88f, 0.78f);

        public static Color Dark { get; } = new Color(0.06f, 0.05f, 0.04f, 0.72f);

        public static RectTransform MakeArea(Transform parent, string name)
        {
            RectTransform area = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(parent, false);
            return area;
        }

        public static void Fill(RectTransform area, float margin = 0f)
        {
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(margin, margin);
            area.offsetMax = new Vector2(-margin, -margin);
        }

        /// <summary>The middle counts from the lower left corner of the parent.</summary>
        public static void PlaceMiddle(RectTransform area, Vector2 middle, Vector2 size)
        {
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.zero;
            area.pivot = new Vector2(0.5f, 0.5f);
            area.anchoredPosition = middle;
            area.sizeDelta = size;
        }

        public static Image MakeImage(Transform parent, string name, Sprite sprite, Color color)
        {
            Image image = MakeArea(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI MakeText(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment)
        {
            // The names below icons on the screen are readable on any background, so their font and material are used.
            TMP_Text original = Hud.instance.m_gpName;
            TextMeshProUGUI text = MakeArea(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = original.font;
            text.fontSharedMaterial = original.fontSharedMaterial;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Hides something of the game without switching it off, so the game can go on writing to it.</summary>
        public static void SetSeen(Component part, bool isSeen)
        {
            if (part == null || (isSeen && part.GetComponent<CanvasGroup>() == null))
            {
                return;
            }

            CanvasGroup group = part.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = part.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = isSeen ? 1f : 0f;
            group.blocksRaycasts = isSeen;
        }
    }
}
