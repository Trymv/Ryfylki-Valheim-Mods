using UnityEngine;

namespace RyfylkiUI.Display
{
    /// <summary>The messages about picked up items stand where the bars and buffs are now, so they move below them.</summary>
    internal static class MessagePlace
    {
        private const float NormalTop = 84f;
        private static RectTransform s_messages;
        private static Vector2 s_normalPlace;

        public static void Update(bool isOwnLook)
        {
            if (MessageHud.instance == null)
            {
                return;
            }

            if (s_messages == null)
            {
                s_messages = (RectTransform)MessageHud.instance.m_messageText.transform.parent;
                s_normalPlace = s_messages.anchoredPosition;
            }

            float distance = isOwnLook ? Mathf.Max(0f, EffectRows.Bottom - NormalTop) : 0f;
            s_messages.anchoredPosition = s_normalPlace - new Vector2(0f, distance);
        }
    }
}
