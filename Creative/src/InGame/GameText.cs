using System.Text.RegularExpressions;

namespace RyfylkiCreative.InGame
{
    /// <summary>Texts from the game, made ready for the menu.</summary>
    internal static class GameText
    {
        private static readonly Regex s_colorCodes = new Regex("<[^>]+>");
        private static readonly Regex s_wordStarts = new Regex("(?<=[a-z])(?=[A-Z])");

        /// <summary>Some names have codes for colours, which the menu would show as text.</summary>
        public static string Translate(string text) => s_colorCodes.Replace(Localization.instance.Localize(text), string.Empty);

        /// <summary>Things that are not finished in the game have no name, and are shown as [enemy_something] by the game.</summary>
        public static string TranslateName(string text, string prefabName)
        {
            string name = Translate(text).Trim();
            bool isMissing = name.Length == 0 || name.StartsWith("[", System.StringComparison.Ordinal);
            return isMissing ? MakeReadable(prefabName) : name;
        }

        public static string MakeReadable(string prefabName) => s_wordStarts.Replace(prefabName.Replace('_', ' '), " ");
    }
}
