using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>For archers who go further away when an enemy comes near, and then shoot again.</summary>
    internal sealed class ShootingDistance
    {
        private const float SecondsToFightOn = 5f;

        /// <summary>A fast enemy, or one that has the archer against a wall, cannot be left behind, so it is better to fight then.</summary>
        private const float SecondsWithoutGain = 4f;

        /// <summary>In metres.</summary>
        private const float SmallestGain = 1f;
        private const float SecondsUntilForgotten = 1f;

        private Character _enemy;
        private float _farthest;
        private float _secondsWithoutGain;
        private float _fightOnUntil;
        private float _lastUse;
        private bool _isMakingRoom;

        /// <param name="room">Goes away when the enemy is nearer than the first distance, and shoots again from the second one, in metres.</param>
        /// <returns>False when the settler shall fight as usual, such as with the back to a wall.</returns>
        public bool TryShoot(Combat combat, SettlerMind mind, Character enemy, float distance, (float Nearest, float Again) room, float dt)
        {
            if (Time.time < _fightOnUntil)
            {
                return false;
            }

            bool wasMakingRoom = _isMakingRoom && Time.time - _lastUse < SecondsUntilForgotten;
            _lastUse = Time.time;
            _isMakingRoom = distance < (wasMakingRoom ? room.Again : room.Nearest);
            if (!_isMakingRoom)
            {
                combat.Shoot(mind, enemy, dt);
                return true;
            }

            MeasureGain(enemy, distance, !wasMakingRoom, dt);
            bool hasWay = combat.Retreat(mind, enemy, room.Again, $"Keeping away from {Localization.instance.Localize(enemy.m_name)}", dt);
            if (!hasWay || _secondsWithoutGain > SecondsWithoutGain)
            {
                _isMakingRoom = false;
                _fightOnUntil = Time.time + SecondsToFightOn;
            }

            return true;
        }

        private void MeasureGain(Character enemy, float distance, bool isStart, float dt)
        {
            _secondsWithoutGain = isStart ? 0f : _secondsWithoutGain + dt;
            if (isStart || enemy != _enemy)
            {
                _enemy = enemy;
                _farthest = distance;
            }
            else if (distance > _farthest + SmallestGain)
            {
                _farthest = distance;
                _secondsWithoutGain = 0f;
            }
        }
    }
}
