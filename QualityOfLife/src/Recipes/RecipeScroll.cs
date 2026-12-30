using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RyfylkiQualityOfLife.Recipes
{
    /// <summary>The mouse wheel lets the list of recipes glide, where the game jumps several recipes at once.</summary>
    internal sealed class RecipeScroll : MonoBehaviour, IScrollHandler
    {
        private const float GlideSpeed = 14f;
        private const float CloseEnough = 0.5f;

        private ScrollRect _scroll;
        private float _rowHeight;
        private float _normalSensitivity;
        private float _wantedTop;
        private float _heightAtStart;
        private bool _isGliding;

        private static bool IsOn => QualityOfLifePlugin.Options.SmoothRecipeScroll.Value;

        private static int RowsPerNotch => QualityOfLifePlugin.Options.RecipesPerScroll.Value;

        /// <summary>How much of the list is outside the visible part.</summary>
        private float HiddenHeight => Mathf.Max(0f, _scroll.content.rect.height - ViewHeight);

        private float ViewHeight => (_scroll.viewport == null ? (RectTransform)_scroll.transform : _scroll.viewport).rect.height;

        /// <summary>How far down the list the visible part begins.</summary>
        public float Top => (1f - _scroll.verticalNormalizedPosition) * HiddenHeight;

        public static RecipeScroll Of(InventoryGui window) => window.m_recipeListRoot.GetComponentInParent<RecipeScroll>(true);

        public static void Prepare(InventoryGui window)
        {
            ScrollRect scroll = window.m_recipeListRoot.GetComponentInParent<ScrollRect>(true);
            if (scroll == null || scroll.GetComponent<RecipeScroll>() != null)
            {
                return;
            }

            RecipeScroll glider = scroll.gameObject.AddComponent<RecipeScroll>();
            glider._scroll = scroll;
            glider._rowHeight = window.m_recipeListSpace;
            glider._normalSensitivity = scroll.scrollSensitivity;
        }

        /// <summary>For after the list was changed: it grows and shrinks around its middle, so the visible part moves by itself.</summary>
        public void JumpTo(float top)
        {
            _isGliding = false;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = HiddenHeight <= 0f ? 1f : 1f - Mathf.Clamp01(top / HiddenHeight);
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (!IsOn || HiddenHeight <= 0f)
            {
                return;
            }

            // Computers report between 1 and 120 for one notch of the wheel, and less than 1 for a touchpad.
            float notches = Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f);
            float start = _isGliding ? _wantedTop : Top;
            _wantedTop = Mathf.Clamp(start - (notches * RowsPerNotch * _rowHeight), 0f, HiddenHeight);
            _heightAtStart = HiddenHeight;
            _isGliding = true;
        }

        private void Update()
        {
            _scroll.scrollSensitivity = IsOn ? 0f : _normalSensitivity;
            if (!_isGliding)
            {
                return;
            }

            bool isListChanged = !Mathf.Approximately(_heightAtStart, HiddenHeight);
            if (!IsOn || isListChanged || ZInput.GetMouseButton(0))
            {
                _isGliding = false;
                return;
            }

            Glide();
        }

        private void Glide()
        {
            float top = Mathf.Lerp(Top, _wantedTop, 1f - Mathf.Exp(-GlideSpeed * Time.unscaledDeltaTime));
            _isGliding = Mathf.Abs(top - _wantedTop) > CloseEnough;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f - ((_isGliding ? top : _wantedTop) / HiddenHeight);
        }

        private void OnDisable() => _isGliding = false;
    }
}
