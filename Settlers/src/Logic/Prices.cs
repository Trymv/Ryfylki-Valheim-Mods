namespace RyfylkiSettlers.Logic
{
    public static class Prices
    {
        private const int SettlersForEachStep = 5;

        /// <summary>The first five settlers cost the normal price, the next five twice as much, and so on.</summary>
        public static int NextSettler(int normalPrice, int settlers) => normalPrice * (settlers / SettlersForEachStep + 1);
    }
}
