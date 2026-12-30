using System;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>A bed, a chest or a boat.</summary>
    internal sealed class ObjectSelection<T> : WorldSelection
        where T : Component
    {
        private readonly string _what;
        private readonly Func<T, string> _findProblem;
        private readonly Action<T> _onChosen;
        private readonly HighlightBox _box = new HighlightBox();
        private T _aimed;

        /// <param name="findProblem">Tells why an object cannot be used, or null.</param>
        public ObjectSelection(string what, Func<T, string> findProblem, Action<T> onChosen)
        {
            _what = what;
            _findProblem = findProblem;
            _onChosen = onChosen;
        }

        public override string Hint
        {
            get
            {
                string aim = _aimed == null ? $"Look at {_what}" : _findProblem(_aimed) ?? $"Choose this: {_what}";
                return $"{aim}\nClick: choose, Right-click or Esc: cancel";
            }
        }

        public override bool SeesVehicles => typeof(T) == typeof(Ship);

        public override void Aim(RaycastHit? hit)
        {
            _aimed = hit == null ? null : hit.Value.collider.GetComponentInParent<T>();
            _box.Show(_aimed, _aimed != null && _findProblem(_aimed) != null ? Color.red : Color.green);
        }

        public override bool Click(RaycastHit? hit)
        {
            string problem = _aimed == null ? $"That is not {_what}" : _findProblem(_aimed);
            if (problem != null)
            {
                Say(problem);
                return false;
            }

            // First, because what follows can have more to tell.
            Say("Chosen");
            _onChosen(_aimed);
            return true;
        }

        public override void End() => _box.Remove();
    }
}
