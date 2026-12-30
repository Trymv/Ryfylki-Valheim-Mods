using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    /// <summary>Shares in percent that are never more than 100 together. When one changes, the others make room, except locked ones.</summary>
    public static class PercentShares
    {
        private const int Whole = 100;

        public static int FreePart(IReadOnlyDictionary<string, int> shares) => Math.Max(0, Whole - shares.Values.Sum());

        /// <summary>The most that a kind can get while others are locked.</summary>
        public static int LargestFor(IReadOnlyDictionary<string, int> shares, ICollection<string> locked, string kind)
        {
            return Math.Max(0, Whole - shares.Where(share => share.Key != kind && locked.Contains(share.Key)).Sum(share => share.Value));
        }

        /// <summary>
        /// Gives one kind a new share. The kinds that are not locked and not 0 share the rest as they did before. When there are none,
        /// the rest stays free.
        /// </summary>
        public static Dictionary<string, int> Change(IReadOnlyDictionary<string, int> shares, ICollection<string> locked, string kind, int wanted)
        {
            int largest = LargestFor(shares, locked, kind);
            int chosen = Math.Max(0, Math.Min(wanted, largest));
            Dictionary<string, int> changed = shares.ToDictionary(share => share.Key, share => share.Value);
            changed[kind] = chosen;
            List<string> others = shares.Where(share => share.Key != kind && share.Value > 0 && !locked.Contains(share.Key)).Select(share => share.Key).ToList();
            foreach (KeyValuePair<string, int> part in Divide(largest - chosen, others.ToDictionary(other => other, other => shares[other])))
            {
                changed[part.Key] = part.Value;
            }

            return changed;
        }

        /// <summary>Makes shares of an older version, which could be more than 100 together, into percent.</summary>
        public static Dictionary<string, int> Normalized(IReadOnlyDictionary<string, int> shares)
        {
            return shares.Values.Sum() <= Whole ? shares.ToDictionary(share => share.Key, share => share.Value) : Divide(Whole, shares);
        }

        /// <summary>Whole numbers that are exactly the total together. What rounding leaves over goes to those that lost the most by it.</summary>
        private static Dictionary<string, int> Divide(int total, IReadOnlyDictionary<string, int> weights)
        {
            int sum = weights.Values.Sum();
            if (sum == 0)
            {
                return weights.Keys.ToDictionary(kind => kind, _ => 0);
            }

            Dictionary<string, int> parts = weights.ToDictionary(weight => weight.Key, weight => total * weight.Value / sum);
            int left = total - parts.Values.Sum();
            foreach (string kind in weights.OrderByDescending(weight => total * weight.Value % sum).Select(weight => weight.Key).Take(left).ToList())
            {
                parts[kind]++;
            }

            return parts;
        }
    }
}
