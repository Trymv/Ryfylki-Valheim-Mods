using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Whom a settler who defends the town goes for.</summary>
    internal static class Enemies
    {
        private const float FarthestAttacker = 120f;

        /// <param name="helpsOthers">Whether the settler also goes to those who attack somebody else, wherever they are.</param>
        /// <returns>The own attacker first, then the nearest monster in the town. Null without any.</returns>
        public static Character Find(SettlerMind mind, bool helpsOthers)
        {
            Character own = Attackers.OfSettler(mind.Body);
            if (own != null && mind.Combat.CanReach(own))
            {
                return own;
            }

            Character threat = mind.Threats.Find(mind.Combat.CanReach);
            if (threat != null)
            {
                return threat;
            }

            Character attacker = helpsOthers ? Attackers.NearestOfCity(mind.Body.TableId, mind.transform.position, FarthestAttacker) : null;
            return attacker != null && mind.Combat.CanReach(attacker) ? attacker : null;
        }
    }
}
