namespace RyfylkiSettlers.Logic
{
    /// <summary>What settlers call their player.</summary>
    public static class Titles
    {
        private const int LevelOfJarl = 3;
        private const int LevelOfKing = 5;

        /// <param name="townLevel">The stars of the town.</param>
        public static string For(int townLevel) => townLevel >= LevelOfKing ? "Konungr" : townLevel >= LevelOfJarl ? "Jarl" : "Bóndi";
    }
}
