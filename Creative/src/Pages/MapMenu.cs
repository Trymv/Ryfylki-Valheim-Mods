using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>The menu for a right-click on the large map.</summary>
    internal sealed class MapMenu
    {
        private const float DesignHeight = 1080f;
        private const float Width = 190f;

        // Long enough for the game to finish with the click that chose something.
        private const float SecondsToIgnoreClicks = 0.4f;

        private readonly PlayerCheats _cheats;
        private readonly Teleporter _teleporter;
        private bool _isOpen;
        private float _closedTime = float.NegativeInfinity;
        private Vector2 _mousePosition;
        private Vector3 _mapPoint;
        private Minimap.PinData _pin;

        public MapMenu(PlayerCheats cheats, Teleporter teleporter)
        {
            _cheats = cheats;
            _teleporter = teleporter;
        }

        public bool IsBlockingClicks => _isOpen || Time.unscaledTime - _closedTime < SecondsToIgnoreClicks;

        /// <returns>False without cheats. A right-click then removes a marker, as in the normal game.</returns>
        public bool TryOpen()
        {
            if (!_cheats.IsOn)
            {
                return false;
            }

            Vector3 pointer = ZInput.pointerPosition;
            _mousePosition = new Vector2(pointer.x, Screen.height - pointer.y);
            _mapPoint = GameAccess.MapPoint(pointer);
            _pin = GameAccess.PinAt(_mapPoint);
            _isOpen = true;
            return true;
        }

        public void Draw()
        {
            _isOpen = _isOpen && Player.m_localPlayer != null && Minimap.IsOpen() && _cheats.IsOn;
            if (!_isOpen)
            {
                return;
            }

            MenuStyle.Prepare();
            Matrix4x4 normalMatrix = GUI.matrix;
            float scale = Screen.height / DesignHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            int rowCount = 1 + (_teleporter.CanGoBack ? 1 : 0) + (_pin != null ? 1 : 0);
            Rect area = new Rect(_mousePosition / scale, new Vector2(Width, (rowCount * MenuStyle.RowHeight) + 8f));
            area.x = Mathf.Min(area.x, (Screen.width / scale) - area.width);
            area.y = Mathf.Min(area.y, DesignHeight - area.height);
            MenuStyle.Fill(area, new Color(0.07f, 0.055f, 0.045f, 0.97f));
            DrawChoices(new Rect(area.x + 4f, area.y + 4f, area.width - 8f, MenuStyle.RowHeight - 2f));
            CloseAfterClickOutside(area);
            GUI.matrix = normalMatrix;
        }

        private void DrawChoices(Rect row)
        {
            if (GUI.Button(row, "Teleport", MenuStyle.Button))
            {
                Close();
                _teleporter.GoTo(_mapPoint);
            }

            row.y += MenuStyle.RowHeight;
            if (_teleporter.CanGoBack)
            {
                if (GUI.Button(row, "Teleport back", MenuStyle.Button))
                {
                    Close();
                    _teleporter.GoBack();
                }

                row.y += MenuStyle.RowHeight;
            }

            if (_pin != null && GUI.Button(row, "Remove marker", MenuStyle.Button))
            {
                Close();
                Minimap.instance.RemovePin(_pin);
            }
        }

        private void CloseAfterClickOutside(Rect area)
        {
            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && !area.Contains(current.mousePosition))
            {
                Close();
            }
        }

        private void Close()
        {
            _isOpen = false;
            _closedTime = Time.unscaledTime;
        }
    }
}
