using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>What the player holds and looks at while the key is pressed.</summary>
    internal sealed class FillRequest
    {
        public Player Player { get; set; }

        public Transform HeldPiece { get; set; }

        /// <summary>
        /// Where to build. The game hides the held piece and leaves it behind when the player looks at the moving part of a door.
        /// </summary>
        public Vector3 Position => TargetPiece != null && !HeldPiece.gameObject.activeInHierarchy ? TargetPiece.transform.position : HeldPiece.position;

        public PieceShape HeldShape { get; set; }

        /// <summary>The built piece the player looks at, or null.</summary>
        public Piece TargetPiece { get; set; }

        public RoofStyle RoofStyle { get; set; }

        /// <summary>How the held piece is turned, also when the game hides it because it is too far away.</summary>
        public float TurnDegrees { get; set; }

        /// <summary>A hidden held piece keeps an old rotation, so the turn of the scroll wheel is used then.</summary>
        public Quaternion HeldRotation => HeldPiece.gameObject.activeInHierarchy ? HeldPiece.rotation : Quaternion.Euler(0f, TurnDegrees, 0f);

        /// <summary>How far the player has turned the scroll wheel while holding the key.</summary>
        public int ScrollSteps { get; set; }
    }
}
