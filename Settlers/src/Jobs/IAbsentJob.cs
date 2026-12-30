using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>A job that can also be worked out in one moment, for the time when nobody was near the town.</summary>
    internal interface IAbsentJob
    {
        /// <returns>What else than a bed and food is missing, in words for the player, or null.</returns>
        string JobProblem(CommanderTable table, SettlerRecord settler);

        /// <summary>Adds what the settler made to what they carry. The caller brings it to the chest.</summary>
        /// <param name="workSeconds">Seconds of work, more for efficient settlers.</param>
        /// <param name="time">When that was, day and night.</param>
        void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time);
    }
}
