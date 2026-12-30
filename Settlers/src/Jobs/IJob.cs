using RyfylkiSettlers.People;

namespace RyfylkiSettlers.Jobs
{
    internal interface IJob
    {
        bool WorksAtNight { get; }

        /// <summary>Whether the settler goes to meet monsters. Others hide when monsters come.</summary>
        bool CanFight(SettlerMind mind);

        /// <returns>Why the settler cannot work now, in words for the player, or null.</returns>
        string Problem(SettlerMind mind);

        /// <summary>Whether the settler waits in the house until the problem is solved, or else around the table.</summary>
        bool WaitsAtHome(SettlerMind mind);

        /// <summary>Called many times each second while there is no problem.</summary>
        void Update(SettlerMind mind, float dt);

        /// <summary>Called in the evening until it returns true, so nothing is left lying around during the night.</summary>
        bool FinishDay(SettlerMind mind, float dt);
    }
}
