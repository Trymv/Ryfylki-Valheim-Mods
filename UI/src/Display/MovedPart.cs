using UnityEngine;

namespace RyfylkiUI.Display
{
    /// <summary>A part of the game's screen that is moved, and remembers where it stood.</summary>
    internal sealed class MovedPart
    {
        private readonly Vector2 _anchorMin;
        private readonly Vector2 _anchorMax;
        private readonly Vector2 _pivot;
        private readonly Vector3 _scale;
        private bool _isMoved;

        public MovedPart(RectTransform area)
        {
            Area = area;
            NormalPlace = area.anchoredPosition;
            _anchorMin = area.anchorMin;
            _anchorMax = area.anchorMax;
            _pivot = area.pivot;
            _scale = area.localScale;
        }

        public RectTransform Area { get; }

        public Vector2 NormalPlace { get; }

        public void MoveTo(Vector2 place)
        {
            _isMoved = true;
            Area.anchoredPosition = place;
        }

        public void PutBack()
        {
            if (!_isMoved)
            {
                return;
            }

            _isMoved = false;
            Area.anchorMin = _anchorMin;
            Area.anchorMax = _anchorMax;
            Area.pivot = _pivot;
            Area.localScale = _scale;
            Area.anchoredPosition = NormalPlace;
        }
    }
}
