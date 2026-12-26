using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// A rectangle of whole wall pieces. It starts as one square that always stays, and every side can be moved out
    /// from there and back again.
    /// </summary>
    public sealed class DrawnRectangle
    {
        private readonly Vector2Int _firstFrom;
        private readonly Vector2Int _firstTo;

        /// <param name="look">The direction from the first corner in which the first square lies.</param>
        /// <param name="firstSize">The length of the sides of the first square.</param>
        public DrawnRectangle(Vector2 look, int firstSize = 1)
        {
            _firstFrom = new Vector2Int(look.x < 0f ? -firstSize : 0, look.y < 0f ? -firstSize : 0);
            _firstTo = _firstFrom + (Vector2Int.one * firstSize);
            From = _firstFrom;
            To = _firstTo;
        }

        private DrawnRectangle(Vector2Int from, Vector2Int to)
        {
            _firstFrom = from;
            _firstTo = to;
            From = from;
            To = to;
        }

        /// <summary>Starts with a larger rectangle, which always stays.</summary>
        public static DrawnRectangle OfSize(Vector2Int size) => new DrawnRectangle(Vector2Int.zero, size);

        /// <summary>A rectangle that lies in this direction from its first corner, where the square that always stays is.</summary>
        public static DrawnRectangle FromCorner(Vector2 direction, Vector2Int size)
        {
            DrawnRectangle rectangle = new DrawnRectangle(direction);
            rectangle.From = Vector2Int.Scale(rectangle._firstFrom, size);
            rectangle.To = Vector2Int.Scale(rectangle._firstTo, size);
            return rectangle;
        }

        /// <summary>The corner with the smallest numbers, counted in wall pieces from the first corner.</summary>
        public Vector2Int From { get; private set; }

        public Vector2Int To { get; private set; }

        public Vector2Int Size => To - From;

        /// <summary>Moves the side that the player looks at: out with positive steps, and back with negative ones.</summary>
        public void MoveSide(Vector2 look, int steps)
        {
            bool isAlongX = Mathf.Abs(look.x) > Mathf.Abs(look.y);
            Vector2Int change = (isAlongX ? Vector2Int.right : Vector2Int.up) * steps;
            if ((isAlongX ? look.x : look.y) >= 0f)
            {
                To = Vector2Int.Max(To + change, _firstTo);
            }
            else
            {
                From = Vector2Int.Min(From - change, _firstFrom);
            }
        }
    }
}
