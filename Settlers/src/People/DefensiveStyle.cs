using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// How a guard fights who was told to be careful: a hit and a few steps back, archers never near the enemy, and nobody with
    /// little health in the front. Whoever cannot get away fights on for a moment.
    /// </summary>
    internal sealed class DefensiveStyle
    {
        /// <summary>Shares of the full health. Those below the first one stay away until they have the second one again.</summary>
        private const float LowHealth = 0.5f;
        private const float EnoughHealth = 0.7f;

        /// <summary>All distances are in metres.</summary>
        private const float NearestShot = 7f;
        private const float ShootAgainDistance = 13f;
        private const float DistanceWhenHurt = 10f;
        private const float StepBackDistance = 4.5f;
        private const float CaughtDistance = 2.5f;

        private const float SecondsCaught = 2.5f;
        private const float SecondsToFightOn = 4f;

        /// <summary>After a hit, when the swing is over.</summary>
        private const float SecondsUntilStepBack = 0.8f;
        private const float SecondsOfStepBack = 1.5f;
        private const float LookAngle = 25f;

        private readonly ShootingDistance _shooting = new ShootingDistance();
        private bool _isHurt;
        private float _caughtSeconds;
        private float _fightOnUntil;

        /// <returns>False when the guard shall fight as usual.</returns>
        public bool TryHandle(Combat combat, SettlerMind mind, Character enemy, float distance, float dt)
        {
            SettlerRecord settler = mind.Settler;
            if (settler.Job != SettlerJob.Guard || settler.Style == GuardStyle.Aggressive)
            {
                return false;
            }

            if (Archery.IsArcher(settler) || (IsTooHurt(mind) && ToolBox.FindBow(settler) != null))
            {
                return _shooting.TryShoot(combat, mind, enemy, distance, (NearestShot, ShootAgainDistance), dt);
            }

            if (Time.time < _fightOnUntil || mind.Body.InAttack())
            {
                return false;
            }

            return IsTooHurt(mind) ? TryStayAway(combat, mind, enemy, distance, dt) : TryStepBack(combat, mind, enemy, distance, dt);
        }

        /// <summary>Whether a careful guard has too little health for the front.</summary>
        public bool IsTooHurt(SettlerMind mind)
        {
            bool isCareful = mind.Settler.Job == SettlerJob.Guard && mind.Settler.Style != GuardStyle.Aggressive;
            _isHurt = isCareful && mind.Body.GetHealthPercentage() < (_isHurt ? EnoughHealth : LowHealth);
            return _isHurt;
        }

        private static string NameOf(Character character) => Localization.instance.Localize(character.m_name);

        private static bool TryStepBack(Combat combat, SettlerMind mind, Character enemy, float distance, float dt)
        {
            float sinceHit = Time.time - combat.LastStrike;
            bool isAfterHit = sinceHit > SecondsUntilStepBack && sinceHit < SecondsUntilStepBack + SecondsOfStepBack;
            if (!isAfterHit)
            {
                return false;
            }

            string status = $"Stepping back from {NameOf(enemy)}";
            if (distance < StepBackDistance)
            {
                return combat.Retreat(mind, enemy, StepBackDistance, status, dt);
            }

            // Going to the enemy again at once would only be a jitter around this distance.
            StandAndLook(combat, mind, enemy, status);
            return true;
        }

        private static void StandAndLook(Combat combat, SettlerMind mind, Character enemy, string status)
        {
            combat.LowerBow(mind);
            mind.Body.Status = status;
            mind.Stop();
            mind.Face(enemy.GetCenterPoint(), LookAngle);
        }

        private bool TryStayAway(Combat combat, SettlerMind mind, Character enemy, float distance, float dt)
        {
            _caughtSeconds = distance < CaughtDistance ? _caughtSeconds + dt : 0f;
            string status = $"Hurt, keeping away from {NameOf(enemy)}";
            if (distance >= DistanceWhenHurt)
            {
                StandAndLook(combat, mind, enemy, status);
                return true;
            }

            bool hasWay = combat.Retreat(mind, enemy, DistanceWhenHurt, status, dt);
            if (!hasWay || _caughtSeconds > SecondsCaught)
            {
                _caughtSeconds = 0f;
                _fightOnUntil = Time.time + SecondsToFightOn;
            }

            return true;
        }
    }
}
