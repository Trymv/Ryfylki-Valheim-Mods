using System;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>A place to stand on, for a guard or for the table.</summary>
    internal sealed class PlaceSelection : WorldSelection
    {
        private const float FlattestUp = 0.8f;

        private readonly string _what;
        private readonly Func<Vector3, string> _findProblem;
        private readonly Action<Vector3> _onChosen;
        private readonly PlaceMarker _marker;
        private string _problem;

        /// <param name="size">The side of the marker on the ground, in metres.</param>
        /// <param name="findProblem">Tells why a place cannot be used, or null.</param>
        public PlaceSelection(string what, float size, Func<Vector3, string> findProblem, Action<Vector3> onChosen)
        {
            _what = what;
            _findProblem = findProblem;
            _onChosen = onChosen;
            _marker = new PlaceMarker(size);
        }

        public override string Hint
        {
            get
            {
                string problem = _problem == null ? string.Empty : $" - {_problem}";
                return $"Choose {_what}{problem}\nClick: choose, Right-click or Esc: cancel";
            }
        }

        /// <summary>Also used for the places of a patrol.</summary>
        public static string FlatnessProblem(RaycastHit hit) => hit.normal.y < FlattestUp ? "The place must be flat" : null;

        public override void Aim(RaycastHit? hit)
        {
            _problem = ProblemAt(hit);
            if (hit != null)
            {
                _marker.Show(hit.Value.point, GameCamera.instance.transform.eulerAngles.y, _problem == null ? Color.green : Color.red);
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

            _onChosen(hit.Value.point);
            return true;
        }

        public override void End() => _marker.Remove();

        private string ProblemAt(RaycastHit? hit) => hit == null ? "Too far away" : FlatnessProblem(hit.Value) ?? _findProblem(hit.Value.point);
    }
}
