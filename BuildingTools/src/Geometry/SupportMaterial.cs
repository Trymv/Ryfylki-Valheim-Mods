namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>How much a building material can carry. The numbers come from the game.</summary>
    public readonly struct SupportMaterial
    {
        public SupportMaterial(float max, float min, float horizontalLoss, float verticalLoss)
        {
            Max = max;
            Min = min;
            HorizontalLoss = horizontalLoss;
            VerticalLoss = verticalLoss;
        }

        public float Max { get; }

        /// <summary>A piece with less support than this falls down.</summary>
        public float Min { get; }

        public float HorizontalLoss { get; }

        public float VerticalLoss { get; }
    }
}
