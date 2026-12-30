using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiQualityOfLife.Commands
{
    internal static class SuggestionFilter
    {
        private const string EffectMark = "fx";

        /// <summary>The names that start with the word come first, then those that have it inside.</summary>
        public static List<string> Find(IEnumerable<string> names, string word)
        {
            return names.Where(name => !string.IsNullOrEmpty(name) && Contains(name, word) && !IsUnwantedEffect(name, word))
                .Distinct()
                .OrderBy(name => Distance(name, word))
                .ThenBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static int Distance(string name, string word)
        {
            if (name.Equals(word, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            return name.StartsWith(word, StringComparison.OrdinalIgnoreCase) ? 1 : 2;
        }

        /// <summary>Hundreds of objects are only effects. The game hides them too, until "fx" is written.</summary>
        private static bool IsUnwantedEffect(string name, string word) => Contains(name, EffectMark) && !Contains(word, EffectMark);

        private static bool Contains(string text, string part) => text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
