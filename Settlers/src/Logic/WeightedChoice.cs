using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Chooses at random, so that kinds with a larger share come more often.</summary>
    public static class WeightedChoice
    {
        /// <param name="available">What can be found now. The others are skipped, and their share goes to the rest.</param>
        /// <param name="chance">A random number from 0 to 1.</param>
        /// <returns>Null when nothing wanted is available.</returns>
        public static string Pick(IReadOnlyDictionary<string, int> shares, ICollection<string> available, float chance)
        {
            List<KeyValuePair<string, int>> possible = shares.Where(share => share.Value > 0 && available.Contains(share.Key)).ToList();
            float left = chance * possible.Sum(share => share.Value);
            foreach (KeyValuePair<string, int> share in possible)
            {
                left -= share.Value;
                if (left < 0f)
                {
                    return share.Key;
                }
            }

            return possible.Count == 0 ? null : possible[possible.Count - 1].Key;
        }
    }
}
