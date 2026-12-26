using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>What the shape of a piece is worked out from.</summary>
    internal sealed class PieceShapeSource
    {
        public List<Vector3> SnapPoints { get; set; }

        public Bounds? SolidBounds { get; set; }

        public bool IsTaggedWall { get; set; }

        public bool IsTaggedDoor { get; set; }

        public static Vector2 SeenFromAbove(Vector3 point) => new Vector2(point.x, point.z);
    }
}
