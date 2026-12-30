namespace RyfylkiBuildables.Geometry
{
    /// <summary>Decides when a new number of pieces in a row starts to count.</summary>
    internal static class RowLimit
    {
        public static int Next(int current, int chosen, bool canBeLower) => chosen > current || canBeLower ? chosen : current;
    }
}
