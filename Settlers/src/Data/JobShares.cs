using System.Collections.Generic;

namespace RyfylkiSettlers.Data
{
    /// <summary>How much of each kind the player wants, in percent. Each job of a settler has its own.</summary>
    internal sealed class JobShares
    {
        public JobShares(Dictionary<string, int> amounts, HashSet<string> locked)
        {
            Amounts = amounts;
            Locked = locked;
        }

        public JobShares()
            : this(new Dictionary<string, int>(), new HashSet<string>())
        {
        }

        /// <summary>By prefab name.</summary>
        public Dictionary<string, int> Amounts { get; set; }

        /// <summary>Kinds whose share does not change when the player changes another one.</summary>
        public HashSet<string> Locked { get; set; }
    }
}
