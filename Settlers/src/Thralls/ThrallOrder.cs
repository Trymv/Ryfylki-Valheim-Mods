namespace RyfylkiSettlers.Thralls
{
    /// <summary>In the order of the menu of the horn.</summary>
    internal enum ThrallOrder
    {
        /// <summary>Attacks every enemy near the player.</summary>
        Aggressive,

        /// <summary>Fights what the player hits, and what hits the player or the thrall.</summary>
        Defensive,

        /// <summary>Follows and never fights.</summary>
        Passive,

        /// <summary>Waits at a place, and only fights there when attacked.</summary>
        Stay,
    }

    /// <summary>What the horn offers besides the orders while a boat is near.</summary>
    internal enum BoatOrder
    {
        Choose,
        Leave,
    }
}
