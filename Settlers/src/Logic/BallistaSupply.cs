using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Logic
{
    /// <summary>When a ballista is filled, and with what.</summary>
    public static class BallistaSupply
    {
        /// <summary>Nobody walks to a ballista for each single missile.</summary>
        private const float FullEnough = 0.75f;

        /// <param name="most">0 for those that never run out.</param>
        public static bool NeedsMissiles(int loaded, int most) => most > 0 && loaded <= most * FullEnough;

        public static int AmountToBring(int loaded, int most, int available) => Mathf.Clamp(most - loaded, 0, Mathf.Max(0, available));

        /// <summary>A ballista only takes one kind at a time. An empty one gets the best there is.</summary>
        /// <param name="loadedKind">What is in it. Not used when it is empty.</param>
        /// <param name="kinds">Everything the ballista can shoot, the best first.</param>
        /// <param name="countOf">How many of a kind the guard has.</param>
        /// <returns>Null when the guard has nothing that fits.</returns>
        public static string ChooseKind(string loadedKind, int loaded, IEnumerable<string> kinds, Func<string, int> countOf)
        {
            return kinds.Where(kind => loaded <= 0 || kind == loadedKind).FirstOrDefault(kind => countOf(kind) > 0);
        }
    }
}
