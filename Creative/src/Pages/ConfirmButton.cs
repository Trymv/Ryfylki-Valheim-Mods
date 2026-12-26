using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>A button for something that cannot be undone. It must be clicked twice.</summary>
    internal sealed class ConfirmButton
    {
        private const float SecondsToConfirm = 5f;

        private readonly string _text;
        private readonly string _question;
        private float _firstClickTime = float.NegativeInfinity;

        public ConfirmButton(string text, string question)
        {
            _text = text;
            _question = question;
        }

        private bool IsWaiting => Time.unscaledTime - _firstClickTime < SecondsToConfirm;

        public bool Draw()
        {
            bool isWaiting = IsWaiting;
            bool isClicked = GUILayout.Button(isWaiting ? _question : _text, isWaiting ? MenuStyle.ChosenButton : MenuStyle.Button, GUILayout.Height(MenuStyle.RowHeight));
            if (isClicked)
            {
                _firstClickTime = isWaiting ? float.NegativeInfinity : Time.unscaledTime;
            }

            return isClicked && isWaiting;
        }
    }
}
