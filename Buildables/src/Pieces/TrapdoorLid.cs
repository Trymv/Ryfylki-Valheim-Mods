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

        /// <summary>Set on the prefab.</summary>
        public Transform Lid;

        private ZNetView _view;
        private float _angle;

        /// <summary>Open enough for a player. The lid is out of the way before it is all the way up.</summary>
        public bool IsRoomToPass => IsOpen && _angle > OpenAngle * 0.7f;

        public bool IsOpen => _view != null && _view.IsValid() && _view.GetZDO().GetInt(ZDOVars.s_state) != 0;

        private void Awake()
        {
            _view = GetComponent<ZNetView>();
            _angle = IsOpen ? OpenAngle : 0f;
            Turn();
        }

        private void Update()
        {
            float wanted = IsOpen ? OpenAngle : 0f;
            if (!Mathf.Approximately(_angle, wanted))
            {
                _angle = Mathf.MoveTowards(_angle, wanted, DegreesPerSecond * Time.deltaTime);
                Turn();
            }
        }

        /// <summary>Always upwards, because somebody on the ladder is below it.</summary>
        private void Turn() => Lid.localRotation = Quaternion.Euler(-_angle, 0f, 0f);
    }
}
