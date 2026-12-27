using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>The line a wall piece follows, relative to the piece.</summary>
    internal sealed class WallShape
    {
        public Vector3 Start { get; set; }

        public Vector3 End { get; set; }

        public float Bottom { get; set; }

        public float Top { get; set; }

        public float Thickness { get; set; }

        /// <summary>False for walls with a sloping or pointed top.</summary>
        public bool IsRectangular { get; set; }

        /// <summary>True for doors and gates, which count as walls but cannot be stacked.</summary>
        public bool IsDoor { get; set; }

        /// <summary>True for windows, which are doors that do not need to reach the floor.</summary>
        public bool IsWindow { get; set; }

        public float Length => Vector3.Distance(Start, End);

        public float Height => Top - Bottom;

        public Vector3 Centre => (Start + End) * 0.5f;
    }

    /// <summary>The rectangle a floor piece covers, relative to the piece.</summary>
    internal sealed class FloorShape
    {
        public Rect Area { get; set; }

        /// <summary>Where the floor snaps to walls and other floors. Thick stone floors have two heights.</summary>
        public float[] SnapHeights { get; set; }

        public float Bottom { get; set; }

        public float Top { get; set; }
    }

    /// <summary>The rectangle a sloping roof piece covers seen from above, relative to the piece.</summary>
    internal sealed class RoofShape
    {
        public Rect Area { get; set; }

        /// <summary>The middle of the lower edge.</summary>
        public Vector3 LowerEdge { get; set; }

        /// <summary>The level direction in which the roof rises.</summary>
        public Vector2 Uphill { get; set; }

        /// <summary>How many metres the roof rises per level metre.</summary>
        public float Steepness { get; set; }

        /// <summary>Length of the lower edge.</summary>
        public float Width { get; set; }
    }

    /// <summary>An upright pole or pillar, relative to the piece.</summary>
    internal sealed class PoleShape
    {
        public float Bottom { get; set; }

        public float Top { get; set; }

        /// <summary>The middle of the pole seen from above.</summary>
        public Vector2 Axis { get; set; }

        public float Width { get; set; }

        public float Length => Top - Bottom;

        public float Middle => (Top + Bottom) * 0.5f;
    }

    internal sealed class PieceShape
    {
        public static readonly PieceShape Other = new PieceShape();

        public WallShape Wall { get; set; }

        public FloorShape Floor { get; set; }

        /// <summary>A door that lies in a floor. It takes the place of a floor, but is never filled with or swapped.</summary>
        public FloorShape Trapdoor { get; set; }

        public RoofShape Roof { get; set; }

        public PoleShape Pole { get; set; }

        public bool CanFill => Floor != null || Roof != null || Pole != null || (Wall != null && (Wall.IsRectangular || Wall.IsDoor));
    }
}
