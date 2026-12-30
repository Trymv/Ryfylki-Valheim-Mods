using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Walks to an enemy and hits it, or shoots at it from where the settler stands.</summary>
    internal sealed class Combat
    {
        private const float RangeShare = 0.8f;
        private const float AttackAngle = 25f;
        private const float SecondsBetweenAttacks = 0.5f;
        private const float SecondsToGiveUp = 8f;

        /// <summary>Archers with another weapon use that one against enemies nearer than this, in metres.</summary>
        private const float CloseDistance = 4f;

        /// <summary>And until the enemy is this far away, so they do not change weapons all the time.</summary>
        private const float FarDistance = 7f;

        /// <summary>Tired settlers stay this far away from the enemy, in metres.</summary>
        private const float RestDistance = 9f;
        private const float SecondsBetweenPlans = 1f;

        /// <summary>Nearer than this, in metres, settlers choose from which side they attack.</summary>
        private const float FlankingDistance = 8f;

        private const float SecondsOfOnePlan = 0.3f;

        /// <summary>In metres.</summary>
        private const float WayPointDistance = 1f;

        private static readonly float[] s_turns = { 0f, 45f, -45f, 90f, -90f };

        private readonly Archery _archery = new Archery();
        private readonly GiantTactics _giantTactics = new GiantTactics();
        private readonly DefensiveStyle _defensiveStyle = new DefensiveStyle();
        private readonly ShoreWait _shoreWait = new ShoreWait();
        private readonly Flanking _flanking = new Flanking();
        private float _lastRetreat;
        private bool _isClose;
        private float _nextAttack;
        private float _nextPlan;
        private Vector3 _refuge;
        private readonly Dictionary<Character, float> _ignoredUntil = new Dictionary<Character, float>();
        private Character _enemy;
        private float _lastFight = float.NegativeInfinity;

        public Stamina Stamina { get; } = new Stamina();

        public TowerWatch Tower { get; } = new TowerWatch();

        /// <summary>When the last attack with a weapon in the hand began.</summary>
        public float LastStrike { get; private set; } = float.NegativeInfinity;

        /// <summary>False for a while when there was no way to the enemy.</summary>
        public bool CanReach(Character enemy) => !_ignoredUntil.TryGetValue(enemy, out float until) || Time.time >= until;

        public void Fight(SettlerMind mind, Character enemy, float dt)
        {
            _enemy = enemy;
            _lastFight = Time.time;
            mind.Body.GetUp();
            float distance = Vector3.Distance(enemy.transform.position, mind.transform.position) - enemy.GetRadius();
            _isClose = distance < (_isClose ? FarDistance : CloseDistance);
            if (Tower.TryHandle(this, mind, enemy, dt) || _giantTactics.TryHandle(this, mind, enemy, distance, dt))
            {
                return;
            }

            if (!Stamina.IsExhausted && (_shoreWait.TryHandle(this, mind, enemy, dt) || _defensiveStyle.TryHandle(this, mind, enemy, distance, dt)))
            {
                return;
            }

            if (Stamina.IsExhausted)
            {
                KeepAway(mind, enemy, distance, dt);
            }
            else if (!Archery.IsArcher(mind.Settler) || (_isClose && mind.Body.HasWeapon))
            {
                _archery.StopDrawing(mind);
                Strike(mind, enemy, distance, dt);
            }
            else
            {
                Shoot(mind, enemy, dt);
            }
        }

        /// <summary>With the bow in a tool slot. Tired settlers only aim.</summary>
        public void Shoot(SettlerMind mind, Character enemy, float dt)
        {
            if (Stamina.IsExhausted)
            {
                _archery.StopDrawing(mind);
                mind.Stop();
                mind.Body.Status = "Catching breath";
                mind.Face(enemy.GetCenterPoint(), AttackAngle);
            }
            else if (!Archery.CanHit(mind, enemy))
            {
                _archery.StopDrawing(mind);
                mind.Body.Status = $"Looking for a clear shot at {Localization.instance.Localize(enemy.m_name)}";
                Approach(mind, enemy, dt);
            }
            else if (_archery.TryShoot(mind, enemy))
            {
                Stamina.SpendOnAttack();
            }
        }

        /// <summary>Runs from the enemy. The place is only chosen now and then, or the settler would never get there.</summary>
        /// <returns>False when there is no way.</returns>
        public bool Retreat(SettlerMind mind, Character enemy, float distance, string status, float dt)
        {
            _archery.StopDrawing(mind);
            mind.Body.Status = status;
            bool isNew = Time.time - _lastRetreat > SecondsOfOnePlan;
            _lastRetreat = Time.time;
            if (isNew || Time.time >= _nextPlan)
            {
                _nextPlan = Time.time + SecondsBetweenPlans;
                _refuge = FindRefuge(mind, enemy, distance);
            }

            return mind.WalkTo(_refuge, 1f, true, dt, true) != WalkResult.Stuck;
        }

        public void Approach(SettlerMind mind, Character enemy, float dt)
        {
            if (!mind.Body.InAttack() && mind.WalkTo(enemy.transform.position, 0.5f, true, dt, true) == WalkResult.Stuck)
            {
                Ignore(enemy);
            }
        }

        /// <summary>For a while, so the settler does something else.</summary>
        public void Ignore(Character enemy)
        {
            _ignoredUntil.Keys.Where(old => old == null || Time.time >= _ignoredUntil[old]).ToList().ForEach(old => _ignoredUntil.Remove(old));
            _ignoredUntil[enemy] = Time.time + SecondsToGiveUp;
        }

        /// <summary>For somebody who gets no further. An enemy who moves around looks like a new way each time, so the walk itself never notices.</summary>
        /// <returns>False when there was no fight.</returns>
        public bool TryGiveUp()
        {
            const float secondsAfterFight = 1f;
            bool isFighting = _enemy != null && Time.time - _lastFight < secondsAfterFight;
            if (isFighting)
            {
                Ignore(_enemy);
            }

            return isFighting;
        }

        /// <summary>False for those who are tired, or hurt and careful.</summary>
        public bool MayGoNear(SettlerMind mind) => !Stamina.IsExhausted && !_defensiveStyle.IsTooHurt(mind);

        /// <summary>Goes behind the enemy and only hits there.</summary>
        /// <returns>False when there is no way.</returns>
        public bool TryStrikeFromBehind(SettlerMind mind, Character enemy, float distance, float dt)
        {
            float reach = PrepareWeapon(mind);
            mind.Body.Status = $"Attacking {Localization.instance.Localize(enemy.m_name)} from behind";
            bool isBehind = BackAttack.IsBehind(Flanking.BearingOf(enemy, mind.transform.position), enemy.transform.eulerAngles.y);
            if (isBehind && distance <= reach)
            {
                Swing(mind, enemy);
                return true;
            }

            return mind.Body.InAttack() || (Flanking.HasRoomBehind(enemy, reach) && mind.WalkTo(Flanking.NextPlaceToBack(mind, enemy, reach), WayPointDistance, true, dt, true) != WalkResult.Stuck);
        }

        public void LowerBow(SettlerMind mind) => _archery.StopDrawing(mind);

        /// <summary>For those who go back to their work after a fight.</summary>
        public void PutWeaponsAway(SettlerMind mind)
        {
            _archery.StopDrawing(mind);
            mind.Body.HoldTool(null);
        }

        /// <summary>Call this when there is no enemy.</summary>
        public void Relax(SettlerMind mind)
        {
            _archery.StopDrawing(mind);
            mind.Body.HoldTool(ToolBox.TorchFor(mind.Settler) ?? (Archery.IsArcher(mind.Settler) ? ToolBox.FindBow(mind.Settler) : null));
        }

        private void Strike(SettlerMind mind, Character enemy, float distance, float dt)
        {
            float reach = PrepareWeapon(mind);
            mind.Body.Status = $"Fighting {Localization.instance.Localize(enemy.m_name)}";
            if (distance > FlankingDistance)
            {
                Approach(mind, enemy, dt);
                return;
            }

            if (distance > reach || !_flanking.IsInPlace(mind, enemy, reach))
            {
                GoAround(mind, enemy, reach, dt);
                return;
            }

            Swing(mind, enemy);
        }

        /// <returns>How near the enemy must be, in metres.</returns>
        private static float PrepareWeapon(SettlerMind mind)
        {
            mind.Body.HoldTool(null);
            ItemDrop.ItemData weapon = mind.Body.GetCurrentWeapon();
            return Mathf.Max(1f, (weapon == null ? 1.5f : weapon.m_shared.m_attack.m_attackRange) * RangeShare);
        }

        private void Swing(SettlerMind mind, Character enemy)
        {
            mind.Stop();
            bool isFacing = mind.Face(enemy.GetCenterPoint(), AttackAngle);
            if (isFacing && Time.time >= _nextAttack && !mind.Body.InAttack() && mind.Body.StartAttack(enemy, false))
            {
                _nextAttack = Time.time + SecondsBetweenAttacks / mind.Efficiency;
                LastStrike = Time.time;
                mind.ForgetStuckTime();
                Stamina.SpendOnAttack();
            }
        }

        private void GoAround(SettlerMind mind, Character enemy, float reach, float dt)
        {
            if (mind.Body.InAttack() || mind.WalkTo(_flanking.NextPlace(mind, enemy, reach), WayPointDistance, true, dt, true) != WalkResult.Stuck)
            {
                return;
            }

            if (_flanking.IsGoingStraight)
            {
                Ignore(enemy);
            }
            else
            {
                _flanking.GoStraight();
            }
        }

        /// <summary>Until the stamina is back.</summary>
        private void KeepAway(SettlerMind mind, Character enemy, float distance, float dt)
        {
            string status = $"Catching breath, away from {Localization.instance.Localize(enemy.m_name)}";
            if (distance <= RestDistance)
            {
                Retreat(mind, enemy, RestDistance, status, dt);
                return;
            }

            _archery.StopDrawing(mind);
            mind.Body.Status = status;
            mind.Stop();
            mind.Face(enemy.GetCenterPoint(), AttackAngle);
        }

        /// <summary>Straight away from the enemy, or to a side when that would lead out of the town or into deep water.</summary>
        private static Vector3 FindRefuge(SettlerMind mind, Character enemy, float distance)
        {
            Vector3 place = mind.transform.position;
            Vector3 away = place - enemy.transform.position;
            away.y = 0f;
            away = Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f) * away.normalized * distance;
            bool isInTown = mind.Table != null && mind.Table.Record.Area.Contains(place);
            Vector3 refuge = s_turns
                .Select(turn => place + Quaternion.Euler(0f, turn, 0f) * away)
                .Where(point => (!isInTown || mind.Table.Record.Area.Contains(point)) && !Footing.IsDeepWater(point))
                .DefaultIfEmpty(place + away)
                .First();

            bool isOnGround = ZoneSystem.instance.GetGroundHeight(refuge, out float height) && !mind.Body.InInterior();
            refuge.y = isOnGround ? height : place.y;
            return refuge;
        }
    }
}
