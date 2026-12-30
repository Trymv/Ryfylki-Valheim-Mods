namespace RyfylkiSettlers.People
{
    internal static class Homes
    {
        /// <summary>A bed counts as a house when there is a roof above it.</summary>
        public static bool IsHouse(Bed bed) => Cover.IsUnderRoof(bed.m_spawnPoint.position);

        /// <param name="bed">Can be null.</param>
        public static int ComfortOf(Bed bed) => bed == null ? 1 : SE_Rested.CalculateComfortLevel(IsHouse(bed), bed.transform.position);
    }
}
