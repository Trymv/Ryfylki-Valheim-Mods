namespace RyfylkiSettlers.Logic
{
    /// <summary>How much more the doors, gates and spiked walls of a town can take. The saved health stays as it is, and each hit takes less of it.</summary>
    public static class DoorStrength
    {
        private const float WoodForLevel = 2f;
        private const float MetalForLevel = 0.5f;
        private const float SpikesForLevel = 1f;

        /// <param name="level">How often it was upgraded.</param>
        /// <returns>1 without any upgrade.</returns>
        public static float HealthFactor(int level, bool isWooden) => 1f + level * (isWooden ? WoodForLevel : MetalForLevel);

        /// <param name="level">How often the spiked walls were upgraded.</param>
        /// <returns>1 without any upgrade.</returns>
        public static float SpikesFactor(int level) => 1f + level * SpikesForLevel;
    }
}
