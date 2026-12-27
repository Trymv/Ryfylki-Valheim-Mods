using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>A piece that can be connected to others and taken down together with them.</summary>
    internal abstract class TowerPart : MonoBehaviour
    {
        /// <summary>From the bottom to the floor. Zero when the piece is only a floor.</summary>
        public float Height { get; protected set; }

        public ZNetView View { get; protected set; }

        public bool IsBuilt => View != null && View.IsValid();

        public Vector3 Top => transform.position + (transform.up * Height);

        /// <summary>Half of the width and half of the length.</summary>
        public abstract Vector2 HalfSize { get; }

        /// <summary>False for ladders, which are not taken down with a tower.</summary>
        public virtual bool IsInTower => true;
    }
}
