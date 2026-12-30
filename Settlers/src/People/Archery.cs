using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Stands still, draws the bow, and shoots.</summary>
    internal sealed class Archery
    {
        private const float Range = 28f;
        private const float AimAngle = 12f;
        private const float ArrowRadius = 0.12f;
        private const float SecondsToDraw = 1.4f;
        private const float SecondsToReload = 3.5f;
        private const float SecondsAfterShot = 0.8f;

        private static readonly int s_blockingLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        private bool _isDrawing;
        private float _readyAt;
        private float _nextDraw;

        /// <summary>Guards and thralls only shoot when they were told to. Hunters always have their bow.</summary>
        public static bool IsArcher(SettlerRecord settler)
        {
            bool shoots = settler.Job == SettlerJob.Hunter || (Research.IsFighter(settler.Job) && settler.IsArcher);
            return shoots && ToolBox.FindBow(settler) != null;
        }

        /// <summary>Near enough, with nothing in the way. The settler must have a bow.</summary>
        public static bool CanHit(SettlerMind mind, Character enemy) => CanHitFrom(mind.transform.position, enemy, ToolBox.FindBow(mind.Settler));

        /// <summary>
        /// The game lets arrows start 1 m in front of the chest, and not at the eyes. Somebody who looks over a wall can
        /// therefore still shoot into it.
        /// </summary>
        /// <param name="place">Where the settler would stand.</param>
        public static bool CanHitFrom(Vector3 place, Character enemy, ItemDrop.ItemData bow)
        {
            Vector3 target = enemy.GetCenterPoint();
            Attack attack = bow.m_shared.m_attack;
            Vector3 chest = place + Vector3.up * attack.m_attackHeight;
            Vector3 direction = target - chest;
            direction.y = 0f;
            Quaternion turn = direction.sqrMagnitude < 0.01f ? Quaternion.identity : Quaternion.LookRotation(direction);
            Vector3 start = chest + turn * new Vector3(attack.m_attackOffset, 0f, attack.m_attackRange);
            Vector3 lowerSide = Vector3.down * ArrowRadius;
            return Vector3.Distance(chest, target) <= Range
                && !Physics.Linecast(chest, start, s_blockingLayers)
                && !Physics.Linecast(start, target, s_blockingLayers)
                && !Physics.Linecast(start + lowerSide, target + lowerSide, s_blockingLayers);
        }

        /// <returns>True in the moment of the shot.</returns>
        public bool TryShoot(SettlerMind mind, Character enemy)
        {
            ItemDrop.ItemData bow = ToolBox.FindBow(mind.Settler);
            mind.Stop();
            mind.Body.HoldTool(bow);
            mind.Body.Status = $"Shooting at {Localization.instance.Localize(enemy.m_name)}";
            bool isFacing = mind.Face(enemy.GetCenterPoint(), AimAngle);
            if (mind.Body.InAttack() || Time.time < _nextDraw)
            {
                return false;
            }

            if (!_isDrawing)
            {
                _isDrawing = true;
                _readyAt = Time.time + (bow.m_shared.m_attack.m_requiresReload ? SecondsToReload : SecondsToDraw) / mind.Efficiency;
                mind.Body.ShowDrawing(true);
            }

            if (isFacing && Time.time >= _readyAt && mind.Body.TryShootAt(enemy))
            {
                StopDrawing(mind);
                _nextDraw = Time.time + SecondsAfterShot;
                return true;
            }

            return false;
        }

        public void StopDrawing(SettlerMind mind)
        {
            if (_isDrawing)
            {
                _isDrawing = false;
                mind.Body.ShowDrawing(false);
            }
        }
    }
}
