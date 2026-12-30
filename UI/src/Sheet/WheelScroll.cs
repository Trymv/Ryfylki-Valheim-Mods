using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RyfylkiUI.Sheet
{
    /// <summary>Moves a list the same distance for each step of the wheel. Computers report between 1 and 120 for one step.</summary>
    internal sealed class WheelScroll : MonoBehaviour, IScrollHandler
    {
        private const float DistancePerStep = 78f;

        public ScrollRect List { get; set; }

        public void OnScroll(PointerEventData eventData)
        {
            float hiddenHeight = List.content.rect.height - List.viewport.rect.height;
            if (hiddenHeight > 0f)
            {
                List.verticalNormalizedPosition = Mathf.Clamp01(List.verticalNormalizedPosition + (Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f) * DistancePerStep / hiddenHeight));
            }
        }
    }
}
