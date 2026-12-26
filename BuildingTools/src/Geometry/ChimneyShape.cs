using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// The holes in the four sides of a chimney: one for the fire at the bottom of one side, and holes for the smoke
    /// below the small roof on top. Seen from the front, with x along the side and y up from the bottom.
    /// </summary>
    public sealed class ChimneyShape
    {
        public const float WidestFireOpening = 2f;
        private const float ThinnestPost = 0.3f;
        private const float WidestSmokeHole = 2.5f;
        private const float LowestWallAboveFire = 0.5f;

        // Holes end at the edge of a wall piece, or above it. A hole that ends a bit too low would leave a thin strip.
        private const float FarAbove = 10f;

        private readonly float _post;
        private readonly float _height;
        private readonly float _smokeHoleHeight;

        /// <param name="smokeHoleHeight">Zero for no holes.</param>
        public ChimneyShape(float height, float cornerThickness, float fireOpeningHeight, float smokeHoleHeight)
        {
            _height = height;
            _post = Mathf.Max(ThinnestPost, cornerThickness * 0.5f);
            _smokeHoleHeight = smokeHoleHeight;
            float highestOpening = height - LowestWallAboveFire - smokeHoleHeight;
            FireOpeningHeight = Mathf.Clamp(fireOpeningHeight, 0f, Mathf.Max(0f, highestOpening));
        }

        /// <summary>Lower than asked for when the chimney is low.</summary>
        public float FireOpeningHeight { get; }

        /// <summary>The height that reaches over the roof with whole rows of stones, or whole metres of larger walls.</summary>
        public static float HeightFor(float roofAboveBottom, float clearance, float rowHeight, float smokeHoleHeight)
        {
            const float RoundingTolerance = 0.01f;
            float step = Mathf.Min(1f, rowHeight);
            float needed = roofAboveBottom + clearance + smokeHoleHeight;
            return Mathf.Ceil((needed / step) - RoundingTolerance) * step;
        }

        public List<Rect> HolesIn(float sideLength, bool hasFireOpening)
        {
            List<Rect> holes = new List<Rect> { Rect.MinMaxRect(-FarAbove, _height, sideLength + FarAbove, _height + FarAbove) };
            float openLength = sideLength - (2f * _post);
            if (hasFireOpening && FireOpeningHeight > 0f)
            {
                float half = Mathf.Min(WidestFireOpening, openLength) * 0.5f;
                float middle = sideLength * 0.5f;
                holes.Add(Rect.MinMaxRect(middle - half, 0f, middle + half, FireOpeningHeight));
            }

            if (_smokeHoleHeight > 0f)
            {
                holes.AddRange(SmokeHoles(openLength));
            }

            return holes;
        }

        /// <summary>Wide sides get posts in between, so the roof on top does not hang free.</summary>
        private IEnumerable<Rect> SmokeHoles(float openLength)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt((openLength + _post) / (WidestSmokeHole + _post)));
            float width = (openLength - ((count - 1) * _post)) / count;
            return Enumerable.Range(0, count)
                .Select(i => _post + (i * (width + _post)))
                .Select(start => Rect.MinMaxRect(start, _height - _smokeHoleHeight, start + width, _height + FarAbove));
        }
    }
}
