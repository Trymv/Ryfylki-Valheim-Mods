namespace RyfylkiSettlers.Data
{
    /// <summary>How a guard fights. In the order of the list in the window.</summary>
    internal enum GuardStyle
    {
        /// <summary>Stays close to the enemy.</summary>
        Aggressive,

        /// <summary>Keeps back more in a fight, above all with little health.</summary>
        Defensive,

        /// <summary>Revives the fallen when no enemy is near, and otherwise fights as a defensive guard.</summary>
        Healer,
    }
}
