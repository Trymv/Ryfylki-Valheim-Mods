namespace RyfylkiSettlers.Logic
{
    /// <summary>How much more the doors and gates of a town can take. The saved health stays as it is, and each hit takes less of it.</summary>
    public static class DoorStrength
    {
        private const float WoodForLevel = 2f;
        private const float MetalForLevel = 0.5f;

        /// <param name="level">How often it was upgraded.</param>
        /// <returns>1 without any upgrade.</returns>
        public static float HealthFactor(int level, bool isWooden) => 1f + level * (isWooden ? WoodForLevel : MetalForLevel);
    }
}
