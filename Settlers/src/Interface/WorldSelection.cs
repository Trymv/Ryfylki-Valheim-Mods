using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Something the player points out in the world after pressing a button at the table.</summary>
    internal abstract class WorldSelection
    {
        /// <summary>Shown in the middle of the screen. Can have several lines.</summary>
        public abstract string Hint { get; }

        /// <summary>The wheel and M then belong to the selection, and not to the camera and the map.</summary>
        public virtual bool UsesWheelAndMapKey => false;

        /// <summary>Otherwise boats and carts are looked through.</summary>
        public virtual bool SeesVehicles => false;

        /// <summary>Called in every frame.</summary>
        /// <param name="hit">What the player looks at, or null.</param>
        public abstract void Aim(RaycastHit? hit);

        /// <returns>True when the selection is finished.</returns>
        public abstract bool Click(RaycastHit? hit);

        /// <returns>True when the selection is finished.</returns>
        public virtual bool RightClick() => true;

        public virtual void Scroll(int steps, bool isFast)
        {
        }

        public virtual void PressMove()
        {
        }

        public virtual void End()
        {
        }

        protected static void Say(string text) => Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
    }
}
