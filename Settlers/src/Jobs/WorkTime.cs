namespace RyfylkiSettlers.Jobs
{
    /// <summary>A part of the time without anybody near the town, day and night, in seconds of the world's clock.</summary>
    internal readonly struct WorkTime
    {
        public WorkTime(double start, double end)
        {
            Start = start;
            End = end;
        }

        public double Start { get; }

        public double End { get; }

        /// <summary>How long things could grow.</summary>
        public float Seconds => (float)(End - Start);
    }
}
