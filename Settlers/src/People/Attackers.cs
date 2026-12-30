using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Remembers for a while who attacked which settler. Only known on the computer that moves the settlers.</summary>
    internal static class Attackers
    {
        private const float SecondsToRemember = 60f;
        private const float SecondsToRememberOwn = 10f;

        private static readonly List<Attacked> s_attacks = new List<Attacked>();

        public static void Remember(SettlerBody victim, Character attacker)
        {
            s_attacks.RemoveAll(attack => attack.IsOver || (attack.Attacker == attacker && attack.Victim == victim));
            s_attacks.Add(new Attacked(victim, attacker));
        }

        /// <returns>Who attacked this settler a moment ago, or null.</returns>
        public static Character OfSettler(SettlerBody victim)
        {
            return s_attacks.LastOrDefault(attack => attack.Victim == victim && !attack.IsOver && attack.Age < SecondsToRememberOwn)?.Attacker;
        }

        /// <returns>The nearest of those that attacked any settler of a town, or null.</returns>
        public static Character NearestOfCity(long tableId, Vector3 place, float distance)
        {
            return s_attacks
                .Where(attack => attack.TableId == tableId && !attack.IsOver && Vector3.Distance(attack.Attacker.transform.position, place) < distance)
                .OrderBy(attack => Vector3.Distance(attack.Attacker.transform.position, place))
                .FirstOrDefault()?.Attacker;
        }

        private sealed class Attacked
        {
            private readonly float _time = Time.time;

            public Attacked(SettlerBody victim, Character attacker)
            {
                Victim = victim;
                TableId = victim.TableId;
                Attacker = attacker;
            }

            /// <summary>Can be gone.</summary>
            public SettlerBody Victim { get; }

            public long TableId { get; }

            public Character Attacker { get; }

            public float Age => Time.time - _time;

            public bool IsOver => Attacker == null || Attacker.IsDead() || Age > SecondsToRemember;
        }
    }
}
