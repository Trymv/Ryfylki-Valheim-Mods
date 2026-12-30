namespace RyfylkiSettlers.Data
{
    /// <summary>The numbers are saved in the world: never change them, and add new jobs at the end.</summary>
    internal enum SettlerJob
    {
        None = 0,
        Guard = 1,
        Forester = 2,
        Miner = 3,
        Farmer = 4,
        Cook = 5,
        Gatherer = 6,
        Hunter = 7,
        Fisherman = 8,
        Thrall = 9,

        /// <summary>Also takes care of the bees.</summary>
        Brewer = 10,
    }
}
