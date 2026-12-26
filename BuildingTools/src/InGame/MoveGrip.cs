using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Moves something that was put down as much as the aim moves over the ground. It stays where it is when it is
    /// picked up, no matter where the player looks.
    /// </summary>
    internal sealed class MoveGrip
    {
        private Vector3 _middle;
        private Vector3? _fromAimToMiddle;

        /// <param name="middle">What it turns around, relative to its origin.</param>
        public void PickUp(Vector3 origin, Quaternion rotation, Vector3 middle)
        {
            _middle = origin + (rotation * middle);
            _fromAimToMiddle = null;
        }

        /// <summary>Follows the aim, and returns where the origin is now.</summary>
        public Vector3 Follow(Quaternion rotation, Vector3 middle)
        {
            Vector3? ground = Aim.FindGround();
            if (ground.HasValue)
            {
                _fromAimToMiddle = _fromAimToMiddle ?? (_middle - ground.Value);
                _middle = ground.Value + _fromAimToMiddle.Value;
            }
            else
            {
                // Takes hold again from where it is, so it does not jump when the player looks down again.
                _fromAimToMiddle = null;
            }

            return _middle - (rotation * middle);
        }
    }
}
