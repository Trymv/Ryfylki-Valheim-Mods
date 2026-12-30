using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// What settlers know about Fuling Berserkers and trolls after research: get away from the heavy attacks, and shoot from far
    /// away with any bow. The heavy attacks only hit in front, so whoever is not the target goes behind the enemy and hits there.
    /// </summary>
    internal sealed class GiantTactics
    {
        /// <summary>In metres, more than any heavy attack reaches.</summary>
        private const float SearchDistance = 20f;

        /// <summary>An enemy who saves up the attack and never uses it is attacked after this time.</summary>
        private const float SecondsOfPatience = 8f;
        private const float SecondsToFightOn = 5f;
        private const float LookAngle = 25f;

        /// <summary>For a way to the back of an enemy that keeps turning, or stands at a wall.</summary>
        private const float LongestWayToBack = 5f;
        private const float SecondsWithoutBack = 5f;

        private readonly ShootingDistance _shooting = new ShootingDistance();
        private float _waitedSeconds;
        private float _fightOnUntil;
        private float _lastWayToBack;
        private float _secondsToBack;
        private float _noBackUntil;

        /// <returns>False when the settler shall fight as usual.</returns>
        public bool TryHandle(Combat combat, SettlerMind mind, Character enemy, float distance, float dt)
        {
            CityRecord town = Cities.FindTown(mind.Body.TableId)?.Record;
            if (town == null || !(town.HasBruteTactics || town.HasTrollTactics))
            {
                return false;
            }

            bool hasBow = ToolBox.FindBow(mind.Settler) != null;
            Giant giant = Giant.Of(enemy, town);
            HeavyAttack attack = giant?.AttackInHand(enemy);
            bool canStrikeBack = !hasBow && attack != null && Time.time >= _noBackUntil && combat.MayGoNear(mind) && HasChance(mind, enemy, attack);
            if (TryDodge(combat, mind, town, canStrikeBack ? enemy : null, dt))
            {
                return true;
            }

            if (giant == null)
            {
                return false;
            }

            if (canStrikeBack && TryStrikeBack(combat, mind, enemy, distance, dt))
            {
                return true;
            }

            return hasBow
                ? _shooting.TryShoot(combat, mind, enemy, distance, (giant.NearestShot, giant.ShootAgainDistance), dt)
                : TryWait(combat, mind, enemy, attack, distance, dt);
        }

        private static string NameOf(Character character) => Localization.instance.Localize(character.m_name);

        private static float BearingOf(SettlerMind mind, Character enemy) => Flanking.BearingOf(enemy, mind.transform.position);

        private static bool FollowsSettler(SettlerMind mind, Character enemy, HeavyAttack attack) => (attack.DoesTurn || !enemy.InAttack()) && Flanking.IsTarget(enemy, mind);

        private static bool HasChance(SettlerMind mind, Character enemy, HeavyAttack attack) =>
            BackAttack.HasChance(BearingOf(mind, enemy), enemy.transform.eulerAngles.y, FollowsSettler(mind, enemy, attack), enemy.InAttack());

        private static bool IsInDanger(SettlerMind mind, Character enemy, HeavyAttack attack)
        {
            bool isNear = Vector3.Distance(enemy.transform.position, mind.transform.position) < attack.SafeDistance;
            return isNear && (FollowsSettler(mind, enemy, attack) || !BackAttack.IsSafe(BearingOf(mind, enemy), enemy.transform.eulerAngles.y));
        }

        private bool TryStrikeBack(Combat combat, SettlerMind mind, Character enemy, float distance, float dt)
        {
            const float secondsUntilNewTry = 1f;
            bool isNewTry = Time.time - _lastWayToBack > secondsUntilNewTry || combat.LastStrike >= _lastWayToBack;
            _lastWayToBack = Time.time;
            _secondsToBack = isNewTry ? 0f : _secondsToBack + dt;
            if (_secondsToBack < LongestWayToBack && combat.TryStrikeFromBehind(mind, enemy, distance, dt))
            {
                return true;
            }

            _noBackUntil = Time.time + SecondsWithoutBack;
            return false;
        }

        /// <summary>Also from a giant that fights somebody else.</summary>
        /// <param name="struckFromBehind">The enemy whose back the settler goes for. Null for nobody.</param>
        private bool TryDodge(Combat combat, SettlerMind mind, CityRecord town, Character struckFromBehind, float dt)
        {
            Vector3 place = mind.transform.position;
            (Character Enemy, HeavyAttack Attack) danger = Character.GetAllCharacters()
                .Where(character => character != struckFromBehind && !character.IsDead() && Vector3.Distance(character.transform.position, place) < SearchDistance && character.InAttack())
                .Select(character => (Enemy: character, Attack: Giant.Of(character, town)?.AttackInHand(character)))
                .FirstOrDefault(found => found.Attack != null && IsInDanger(mind, found.Enemy, found.Attack));
            if (danger.Enemy == null)
            {
                return false;
            }

            combat.Retreat(mind, danger.Enemy, danger.Attack.SafeDistance, $"Dodging the {danger.Attack.Title} of {NameOf(danger.Enemy)}", dt);
            _fightOnUntil = Mathf.Max(_fightOnUntil, Time.time + danger.Attack.SecondsOpen);
            return true;
        }

        /// <summary>Without a bow: stays just near enough that the attack is used up, and hits afterwards.</summary>
        /// <param name="attack">What the enemy is about to do. Null for a normal attack.</param>
        private bool TryWait(Combat combat, SettlerMind mind, Character enemy, HeavyAttack attack, float distance, float dt)
        {
            if (attack == null || distance > attack.SafeDistance || Time.time < _fightOnUntil)
            {
                _waitedSeconds = 0f;
                return false;
            }

            _waitedSeconds += dt;
            if (_waitedSeconds > SecondsOfPatience)
            {
                _waitedSeconds = 0f;
                _fightOnUntil = Time.time + SecondsToFightOn;
                return false;
            }

            string status = $"Waiting for the {attack.Title} of {NameOf(enemy)}";
            if (distance < attack.NearestWait)
            {
                combat.Retreat(mind, enemy, attack.FarthestWait, status, dt);
            }
            else if (distance > attack.FarthestWait)
            {
                mind.Body.Status = status;
                combat.Approach(mind, enemy, dt);
            }
            else
            {
                mind.Body.Status = status;
                mind.Stop();
                mind.Face(enemy.GetCenterPoint(), LookAngle);
            }

            return true;
        }
    }
}
