using System;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Puts down an area and changes its sides, as the copy box of Building Tools but without a height.</summary>
    internal sealed class AreaSelection : WorldSelection
    {
        private const float FirstSide = 10f;
        private const float DegreesPerStep = 15f;
        private const int FastStep = 5;

        /// <summary>So the walls are not made again for every small movement of the mouse.</summary>
        private const float MoveStep = 0.25f;

        /// <summary>The yellow side never changes in the middle of scrolling.</summary>
        private const float SecondsAfterScroll = 1f;

        private readonly string _what;
        private readonly AreaLimits _limits;
        private readonly Func<AreaRectangle, string> _findProblem;
        private readonly Action<AreaRectangle> _onChosen;
        private readonly AreaWalls _walls = new AreaWalls();
        private readonly AreaEditor _editor;
        private bool _isMoving;
        private bool _hasPlace;
        private Vector3? _fromAimToCenter;
        private string _problem;
        private float _keepSideUntil;

        /// <param name="before">The area until now. When it is empty, the player first puts down a new one.</param>
        /// <param name="yaw">The direction of a new area.</param>
        /// <param name="findProblem">Tells why an area cannot be used, or null.</param>
        public AreaSelection(string what, AreaRectangle before, float yaw, AreaLimits limits, Func<AreaRectangle, string> findProblem, Action<AreaRectangle> onChosen)
        {
            _what = what;
            _limits = limits;
            _findProblem = findProblem;
            _onChosen = onChosen;
            _hasPlace = !before.IsEmpty;
            _isMoving = before.IsEmpty;
            _editor = new AreaEditor(_hasPlace ? before : new AreaRectangle(Vector3.zero, FirstSide, FirstSide, yaw), limits);
            ChooseClosestCorner();
        }

        public override bool UsesWheelAndMapKey => true;

        public override string Hint
        {
            get
            {
                AreaRectangle area = _editor.Area;
                string size = $"{_what}: {area.Width:0} x {area.Length:0} m, {area.Size:0} of {_limits.LargestSize:0} m²";
                string problem = _problem == null ? string.Empty : $" - {_problem}";
                string keys = _isMoving
                    ? "Click: put it down here, Scroll: turn, Esc: cancel"
                    : "Scroll: move the yellow side, Shift + scroll: faster\nRight-click: choose the corner closest to you, M: move everything\nClick: use this area, Esc: cancel";
                return $"{size}{problem}\n{keys}";
            }
        }

        public override void Aim(RaycastHit? hit)
        {
            if (_isMoving)
            {
                Follow(hit);
            }
            else if (Time.time > _keepSideUntil)
            {
                _editor.FollowLook(GameCamera.instance.transform.forward);
            }

            if (_hasPlace)
            {
                _problem = _findProblem(_editor.Area);
                _walls.Show(_editor, !_isMoving, _problem == null);
            }
        }

        public override bool Click(RaycastHit? hit)
        {
            if (_isMoving)
            {
                _isMoving = !_hasPlace;
                ChooseClosestCorner();
                return false;
            }

            if (_problem != null)
            {
                Say(_problem);
                return false;
            }

            _onChosen(_editor.Area);
            Say($"{_what} is set");
            return true;
        }

        public override bool RightClick()
        {
            if (!_isMoving)
            {
                ChooseClosestCorner();
            }

            return false;
        }

        public override void Scroll(int steps, bool isFast)
        {
            _keepSideUntil = Time.time + SecondsAfterScroll;
            if (_isMoving)
            {
                _editor.TurnBy(steps * DegreesPerStep);
            }
            else if (!_editor.MoveSide(isFast ? steps * FastStep : steps) && steps > 0)
            {
                Say("It cannot be larger here");
            }
        }

        public override void PressMove()
        {
            _isMoving = !_isMoving;
            _fromAimToCenter = null;
        }

        public override void End() => _walls.Remove();

        private void ChooseClosestCorner() => _editor.ChooseCorner(Player.m_localPlayer.transform.position, GameCamera.instance.transform.forward);

        /// <summary>The aim goes through water to the bottom, which can be far behind the place that the player looks at.</summary>
        private static Vector3 OnSurface(Vector3 aimed)
        {
            Vector3 eye = GameCamera.instance.transform.position;
            bool isThroughWater = aimed.y < FishingZone.WaterLevel && eye.y > FishingZone.WaterLevel;
            return isThroughWater ? Vector3.Lerp(eye, aimed, (eye.y - FishingZone.WaterLevel) / (eye.y - aimed.y)) : aimed;
        }

        /// <summary>An area that is picked up keeps its distance from the aim, so it does not jump. A new one lies at the aim.</summary>
        private void Follow(RaycastHit? hit)
        {
            if (hit == null)
            {
                _fromAimToCenter = _hasPlace ? null : _fromAimToCenter;
                return;
            }

            Vector3 aim = OnSurface(hit.Value.point);
            _fromAimToCenter = _fromAimToCenter ?? (_hasPlace ? _editor.Area.Center - aim : Vector3.zero);
            Vector3 center = aim + _fromAimToCenter.Value;
            center.x = Mathf.Round(center.x / MoveStep) * MoveStep;
            center.z = Mathf.Round(center.z / MoveStep) * MoveStep;
            _editor.MoveTo(center);
            _hasPlace = true;
        }
    }
}
