using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>
    /// Turns the lid when the door is open. The game's own door part, animation and sounds do the rest, so everything that
    /// works with doors also works here, such as Quality of Life+ that closes them.
    /// </summary>
    internal sealed class TrapdoorLid : MonoBehaviour
    {
        private const float OpenAngle = 95f;
        private const float DegreesPerSecond = 260f;

        private static readonly List<TrapdoorLid> s_built = new List<TrapdoorLid>();

        /// <summary>Set on the prefab.</summary>
        public Transform Lid;

        private ZNetView _view;
        private float _angle;
        private List<TrapdoorSide> _sides;

        /// <summary>Every loaded trapdoor in the world, without the one in the player's hand.</summary>
        public static IReadOnlyList<TrapdoorLid> Built => s_built;

        public IReadOnlyList<TrapdoorSide> Sides => _sides ?? (_sides = FindSides());

        /// <summary>Open enough for a player. The lid is out of the way before it is all the way up.</summary>
        public bool IsRoomToPass => IsOpen && _angle > OpenAngle * 0.7f;

        public bool IsOpen => _view != null && _view.IsValid() && _view.GetZDO().GetInt(ZDOVars.s_state) != 0;

        private void Awake()
        {
            _view = GetComponent<ZNetView>();
            _angle = IsOpen ? OpenAngle : 0f;
            Turn();
            if (_view != null && _view.IsValid())
            {
                s_built.Add(this);
            }
        }

        private void OnDestroy() => s_built.Remove(this);

        private void Update()
        {
            float wanted = IsOpen ? OpenAngle : 0f;
            if (!Mathf.Approximately(_angle, wanted))
            {
                _angle = Mathf.MoveTowards(_angle, wanted, DegreesPerSecond * Time.deltaTime);
                Turn();
            }
        }

        /// <summary>The points of one side come after each other, see TrapdoorModel.</summary>
        private List<TrapdoorSide> FindSides()
        {
            List<Transform> points = transform.Cast<Transform>().Where(child => child.name == TrapdoorModel.LadderSnapPoint).ToList();
            return Enumerable.Range(0, points.Count / 2).Select(i => new TrapdoorSide(points[i * 2], points[(i * 2) + 1])).ToList();
        }

        /// <summary>Always upwards, because somebody on the ladder is below it.</summary>
        private void Turn() => Lid.localRotation = Quaternion.Euler(-_angle, 0f, 0f);
    }
}
