using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Chooses what to make next, so that the result gets the shares the player asked for, such as 20% birch and 80% beech.</summary>
    public static class SharedChoice
    {
        /// <param name="wantedShares">Any numbers. Only their sizes compared with each other count.</param>
        /// <param name="existing">How many there are of each now.</param>
        /// <param name="available">What can be made now. Others are skipped.</param>
        /// <returns>The kind that is furthest behind its share, or null when nothing wanted is available.</returns>
        public static string Next(IReadOnlyDictionary<string, int> wantedShares, IReadOnlyDictionary<string, int> existing, ICollection<string> available)
        {
            // The one with the smallest amount for each part of its share, counted as if it had one more.
            return wantedShares
                .Where(wanted => wanted.Value > 0 && available.Contains(wanted.Key))
                .OrderBy(wanted => (AmountOf(existing, wanted.Key) + 1f) / wanted.Value)
                .ThenByDescending(wanted => wanted.Value)
                .Select(wanted => wanted.Key)
                .FirstOrDefault();
        }

        private static int AmountOf(IReadOnlyDictionary<string, int> amounts, string kind) => amounts.TryGetValue(kind, out int amount) ? amount : 0;
    }
}
