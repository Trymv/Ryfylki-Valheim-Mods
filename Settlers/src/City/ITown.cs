using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.City
{
    /// <summary>What is saved about a town. It can be read and changed even when the town itself is too far away to be loaded.</summary>
    internal interface ITown
    {
        bool IsReady { get; }

        /// <summary>Do not keep parts of this. Call <see cref="Save"/> after each change.</summary>
        CityRecord Record { get; }

        void Save();
    }
}
