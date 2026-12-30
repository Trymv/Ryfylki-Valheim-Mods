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

        /// <summary>How far the player has turned the scroll wheel while holding the key.</summary>
        public int ScrollSteps { get; set; }
    }
}
