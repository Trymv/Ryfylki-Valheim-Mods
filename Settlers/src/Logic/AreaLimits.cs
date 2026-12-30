namespace RyfylkiSettlers.Logic
{
    /// <summary>How large an area may be. The shape is free, as long as it is not too long for the game to keep it loaded.</summary>
    public readonly struct AreaLimits
    {
        public AreaLimits(float largestSize, float shortestSide, float longestSide)
        {
            LargestSize = largestSize;
            ShortestSide = shortestSide;
            LongestSide = longestSide;
        }

        /// <summary>In square metres.</summary>
        public float LargestSize { get; }

        public float ShortestSide { get; }

        public float LongestSide { get; }
    }
}
