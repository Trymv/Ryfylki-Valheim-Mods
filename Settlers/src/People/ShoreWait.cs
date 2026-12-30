using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Nobody swims to an enemy: whoever has a bow shoots, and the others wait on land until it comes out.</summary>
    internal sealed class ShoreWait
    {
        private const float LookAhead = 1.5f;
        private const float LookAngle = 25f;
        private const float LongestSeconds = 20f;
        private const float SecondsToForget = 1f;

        private Character _enemy;
        private float _waitedSeconds;
        private float _lastTime;
        private bool _isWaiting;

        /// <returns>False when the settler shall fight as usual.</returns>
        public bool TryHandle(Combat combat, SettlerMind mind, Character enemy, float dt)
        {
            if (mind.Body.IsSwimming() || !IsInWater(enemy))
            {
                return false;
            }

            if (ToolBox.FindBow(mind.Settler) != null && Archery.CanHit(mind, enemy))
            {
                combat.Shoot(mind, enemy, dt);
                return true;
            }

            if (enemy != _enemy || Time.time - _lastTime > SecondsToForget)
            {
                _enemy = enemy;
                _waitedSeconds = 0f;
                _isWaiting = false;
            }

            _lastTime = Time.time;
            _isWaiting = _isWaiting || IsWaterAhead(mind, enemy);
            if (!_isWaiting)
            {
                return false;
            }

            combat.LowerBow(mind);
            mind.Stop();
            mind.Body.Status = $"Waiting for {Localization.instance.Localize(enemy.m_name)} to come out of the water";
            mind.Face(enemy.GetCenterPoint(), LookAngle);
            _waitedSeconds += dt;
            if (_waitedSeconds > LongestSeconds)
            {
                combat.Ignore(enemy);
            }

            return true;
        }

        private static bool IsInWater(Character enemy) => enemy.IsSwimming() || Footing.IsDeepWater(enemy.transform.position);

        /// <summary>In the direction that the settler walks in, because the way can lead along the shore.</summary>
        private static bool IsWaterAhead(SettlerMind mind, Character enemy)
        {
            Vector3 place = mind.transform.position;
            Vector3 walked = mind.Body.GetMoveDir();
            Vector3 ahead = walked.magnitude > 0.1f ? walked : enemy.transform.position - place;
            ahead.y = 0f;
            return Footing.IsDeepWater(place + ahead.normalized * LookAhead);
        }
    }
}
