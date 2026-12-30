using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>
    /// Changes an area in the style of the copy box of Ryfylki - Building Tools: the player goes to a corner and chooses it, looks
    /// along one of the two sides that meet there, and moves that side out or in.
    /// </summary>
    public sealed class AreaEditor
    {
        /// <summary>
        /// The other side is only taken when the look is this much more along it (about 63 degrees), so the side does not change
        /// when the player looks around a little.
        /// </summary>
        private const float ClearlyMore = 2f;

        private readonly AreaLimits _limits;

        public AreaEditor(AreaRectangle area, AreaLimits limits)
        {
            Area = area;
            _limits = limits;
        }

        public AreaRectangle Area { get; private set; }

        /// <summary>The chosen corner: -1 or 1 along the width and the length.</summary>
        public Vector2Int Corner { get; private set; } = new Vector2Int(1, 1);

        /// <summary>The side that moves, as the direction out of the area.</summary>
        public Vector2Int Side { get; private set; } = new Vector2Int(1, 0);

        public Vector3 CornerPosition => PositionOf(Corner);

        /// <summary>Chooses the corner that is closest to where the player stands, whatever the height.</summary>
        public void ChooseCorner(Vector3 player, Vector3 look)
        {
            Vector2Int[] corners = { new Vector2Int(-1, -1), new Vector2Int(1, -1), new Vector2Int(1, 1), new Vector2Int(-1, 1) };
            Corner = corners.OrderBy(corner => FlatDistance(PositionOf(corner), player)).First();
            ChooseSide(look);
        }

        /// <summary>Only the direction of the look counts, so the player does not have to look at the side.</summary>
        public void ChooseSide(Vector3 look)
        {
            Vector3 own = Area.ToOwnDirection(look);
            Side = Mathf.Abs(own.x) > Mathf.Abs(own.z) ? new Vector2Int(Corner.x, 0) : new Vector2Int(0, Corner.y);
        }

        /// <summary>Keeps the side until the player clearly looks along the other one.</summary>
        public void FollowLook(Vector3 look)
        {
            Vector3 own = Area.ToOwnDirection(look);
            float along = Mathf.Abs(Side.x != 0 ? own.x : own.z);
            float across = Mathf.Abs(Side.x != 0 ? own.z : own.x);
            if (across > along * ClearlyMore)
            {
                ChooseSide(look);
            }
        }

        /// <summary>Out with positive numbers, and back with negative ones. The opposite side stays where it is.</summary>
        /// <returns>False when the area cannot become any larger or smaller there.</returns>
        public bool MoveSide(int metres)
        {
            bool isWidth = Side.x != 0;
            float before = isWidth ? Area.Width : Area.Length;
            float other = isWidth ? Area.Length : Area.Width;
            float longest = Mathf.Max(_limits.ShortestSide, Mathf.Min(_limits.LongestSide, Mathf.Floor(_limits.LargestSize / other)));
            float after = Mathf.Clamp(before + metres, _limits.ShortestSide, longest);
            Vector3 center = Area.Center + Area.ToWorldDirection(new Vector3(Side.x, 0f, Side.y)) * ((after - before) * 0.5f);
            Area = isWidth ? new AreaRectangle(center, after, Area.Length, Area.Yaw) : new AreaRectangle(center, Area.Width, after, Area.Yaw);
            return !Mathf.Approximately(before, after);
        }

        public void MoveTo(Vector3 center) => Area = Area.MovedTo(center);

        public void TurnBy(float degrees) => Area = Area.TurnedBy(degrees);

        private static float FlatDistance(Vector3 first, Vector3 second) => new Vector2(first.x - second.x, first.z - second.z).magnitude;

        private Vector3 PositionOf(Vector2Int corner) => Area.PointAt((corner.x + 1) * 0.5f, (corner.y + 1) * 0.5f);
    }
}
