using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>The directions in which whole walls fit inside a room, instead of from the middle of one wall to the next.</summary>
    public enum EvenSides
    {
        None,
        Width,
        Depth,
        Both
    }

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

        /// <summary>The corners in metres. An extra length goes to the side away from the first corner, which stays in its place.</summary>
        public List<Vector2> Corners(float wallLength, Vector2 extra)
        {
            Vector2 from = ((Vector2)From * wallLength) - new Vector2(_firstFrom.x < 0 ? extra.x : 0f, _firstFrom.y < 0 ? extra.y : 0f);
            Vector2 to = from + ((Vector2)Size * wallLength) + extra;
            return new List<Vector2> { from, new Vector2(to.x, from.y), to, new Vector2(from.x, to.y) };
        }

        /// <summary>
        /// With thick walls the inside is the length of whole walls less one thickness, so walls of 2 x 1 m always give an
        /// odd number of metres. One more thickness makes it even.
        /// </summary>
        public static Vector2 ExtraFor(EvenSides sides, float wallThickness)
        {
            return new Vector2(
                sides == EvenSides.Width || sides == EvenSides.Both ? wallThickness : 0f,
                sides == EvenSides.Depth || sides == EvenSides.Both ? wallThickness : 0f);
        }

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
