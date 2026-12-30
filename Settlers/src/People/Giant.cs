using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.People
{
    /// <summary>An attack that is better dodged than blocked. All distances are in metres.</summary>
    internal sealed class HeavyAttack
    {
        public HeavyAttack(string title, string animation, float safeDistance, float nearestWait, float secondsOpen = 0f, bool doesTurn = true)
        {
            Title = title;
            Animation = animation;
            SafeDistance = safeDistance;
            NearestWait = nearestWait;
            SecondsOpen = secondsOpen;
            DoesTurn = doesTurn;
        }

        public string Title { get; }

        public string Animation { get; }

        public float SafeDistance { get; }

        /// <summary>Near enough that the enemy uses the attack, and far enough to get away.</summary>
        public float NearestWait { get; }

        public float FarthestWait => NearestWait + 1f;

        /// <summary>How long it is safe to hit afterwards, for enemies that have no other attack.</summary>
        public float SecondsOpen { get; }

        /// <summary>Whether the enemy still turns to its target during the attack.</summary>
        public bool DoesTurn { get; }
    }

    /// <summary>A large enemy that settlers can learn to fight.</summary>
    internal sealed class Giant
    {
        /// <summary>The first one whose name fits counts, so longer names come first.</summary>
        private static readonly Giant[] s_all =
        {
            // Also the brothers of Hildir's quest.
            new Giant("GoblinBrute", town => town.HasBruteTactics, 7f, 12f, new HeavyAttack("slam", "rageattack", 9f, 4.5f)),
            new Giant("TrollFrost", town => town.HasTrollTactics, 16f, 20f, new HeavyAttack("stomp", "stomp_l", 17f, 9f, doesTurn: false), new HeavyAttack("stomp", "stomp_r", 17f, 9f, doesTurn: false)),
            new Giant(
                "Troll",
                town => town.HasTrollTactics,
                10f,
                15f,
                new HeavyAttack("slam", "attack", 10f, 4f),
                new HeavyAttack("tree trunk", "swing_logh", 12f, 6.5f, 3.5f),
                new HeavyAttack("tree trunk", "swing_logv", 12f, 6.5f, 3.5f)),
        };

        private readonly string _nameStart;
        private readonly Func<CityRecord, bool> _isKnown;
        private readonly IReadOnlyList<HeavyAttack> _attacks;

        private Giant(string nameStart, Func<CityRecord, bool> isKnown, float nearestShot, float shootAgainDistance, params HeavyAttack[] attacks)
        {
            _nameStart = nameStart;
            _isKnown = isKnown;
            _attacks = attacks;
            NearestShot = nearestShot;
            ShootAgainDistance = shootAgainDistance;
        }

        /// <summary>Archers go further away when it comes nearer than this.</summary>
        public float NearestShot { get; }

        public float ShootAgainDistance { get; }

        /// <returns>Null for other enemies, and for those that the town knows nothing about.</returns>
        public static Giant Of(Character character, CityRecord town)
        {
            string name = Utils.GetPrefabName(character.gameObject);
            Giant giant = s_all.FirstOrDefault(known => name.StartsWith(known._nameStart));
            return giant != null && giant._isKnown(town) ? giant : null;
        }

        /// <summary>The enemy takes a heavy attack in hand some time before, as if it were another weapon.</summary>
        /// <returns>Null when it is about to do something else.</returns>
        public HeavyAttack AttackInHand(Character character)
        {
            string animation = (character as Humanoid)?.GetCurrentWeapon()?.m_shared.m_attack.m_attackAnimation;
            return _attacks.FirstOrDefault(attack => attack.Animation == animation);
        }
    }
}
