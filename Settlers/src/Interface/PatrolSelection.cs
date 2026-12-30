using System;
using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>The places that a guard on patrol walks between, one click for each.</summary>
    internal sealed class PatrolSelection : WorldSelection
    {
        private const int MostPlaces = 12;
        private const float MarkerSize = 0.8f;

        private readonly Func<Vector3, string> _findProblem;
        private readonly Action<List<Vector3>> _onChosen;
        private readonly List<Vector3> _places = new List<Vector3>();
        private readonly List<PlaceMarker> _markers = new List<PlaceMarker>();
        private readonly PlaceMarker _aim = new PlaceMarker(MarkerSize);

        /// <param name="findProblem">Tells why a place cannot be used, or null.</param>
        public PatrolSelection(Func<Vector3, string> findProblem, Action<List<Vector3>> onChosen)
        {
            _findProblem = findProblem;
            _onChosen = onChosen;
        }

        public override string Hint => $"Patrol: {_places.Count} of {MostPlaces} places\nClick: add a place, Right-click: done, Esc: cancel";

        public override void Aim(RaycastHit? hit)
        {
            if (hit != null)
            {
                _aim.Show(hit.Value.point, 0f, ProblemAt(hit.Value) == null ? Color.green : Color.red);
            }
        }

        public override bool Click(RaycastHit? hit)
        {
            string problem = hit == null ? "Too far away" : ProblemAt(hit.Value);
            if (problem != null)
            {
                Say(problem);
                return false;
            }

            _places.Add(hit.Value.point);
            PlaceMarker marker = new PlaceMarker(MarkerSize);
            marker.Show(hit.Value.point, 0f, Color.yellow);
            _markers.Add(marker);
            return _places.Count == MostPlaces && Finish();
        }

        public override bool RightClick() => Finish();

        public override void End()
        {
            _aim.Remove();
            _markers.ForEach(marker => marker.Remove());
        }

        private string ProblemAt(RaycastHit hit) => PlaceSelection.FlatnessProblem(hit) ?? _findProblem(hit.point);

        /// <summary>One place is no way to walk, so it needs two. None at all cancels.</summary>
        private bool Finish()
        {
            if (_places.Count == 1)
            {
                Say("Choose at least two places");
                return false;
            }

            if (_places.Count > 1)
            {
                _onChosen(_places);
            }

            return true;
        }
    }
}
