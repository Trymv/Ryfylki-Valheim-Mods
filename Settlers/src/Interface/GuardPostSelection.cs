using System;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Where a guard stands, and which way they look. The wheel turns the arrow.</summary>
    internal sealed class GuardPostSelection : WorldSelection
    {
        private const float MarkerSize = 1f;
        private const float DegreesEachStep = 15f;
        private const float FastDegreesEachStep = 45f;

        private readonly Func<Vector3, string> _findProblem;
        private readonly Action<Vector3, float> _onChosen;
        private readonly PlaceMarker _marker = new PlaceMarker(MarkerSize);
        private readonly DirectionArrow _arrow = new DirectionArrow();

        /// <summary>From the look of the player when the selection starts. After that only the wheel changes it.</summary>
        private float _yaw = GameCamera.instance.transform.eulerAngles.y;
        private string _problem;

        /// <param name="findProblem">Tells why a place cannot be used, or null.</param>
        /// <param name="onChosen">Gets the place and the direction in degrees.</param>
        public GuardPostSelection(Func<Vector3, string> findProblem, Action<Vector3, float> onChosen)
        {
            _findProblem = findProblem;
            _onChosen = onChosen;
        }

        public override string Hint
        {
            get
            {
                string problem = _problem == null ? string.Empty : $" - {_problem}";
                return $"Choose a guard post{problem}\nThe guard looks where the arrow points\nScroll: turn, Shift + scroll: turn faster, Click: choose, Right-click or Esc: cancel";
            }
        }

        public override bool UsesWheelAndMapKey => true;

        public override void Scroll(int steps, bool isFast) => _yaw = Mathf.Repeat(_yaw + steps * (isFast ? FastDegreesEachStep : DegreesEachStep), 360f);

        public override void Aim(RaycastHit? hit)
        {
            _problem = ProblemAt(hit);
            if (hit != null)
            {
                Color color = _problem == null ? Color.green : Color.red;
                _marker.Show(hit.Value.point, _yaw, color);
                _arrow.Show(hit.Value.point, _yaw, color);
            }
        }

        public override bool Click(RaycastHit? hit)
        {
            string problem = ProblemAt(hit);
            if (problem != null)
            {
                Say(problem);
                return false;
            }

            _onChosen(hit.Value.point, _yaw);
            return true;
        }

        public override void End()
        {
            _marker.Remove();
            _arrow.Remove();
        }

        private string ProblemAt(RaycastHit? hit) => hit == null ? "Too far away" : PlaceSelection.FlatnessProblem(hit.Value) ?? _findProblem(hit.Value.point);
    }
}
