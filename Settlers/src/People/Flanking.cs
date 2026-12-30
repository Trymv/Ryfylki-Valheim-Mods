using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Spreads those who attack the same enemy around it. Whoever the enemy does not look at goes behind it. Nobody walks around
    /// for long: after some seconds they hit from where they are.
    /// </summary>
    internal sealed class Flanking
    {
        private const float SecondsBetweenChoices = 6f;
        private const float LongestWalkAround = 2.5f;
        private const float SecondsWithoutAfterStuck = 10f;

        /// <summary>In degrees, seen from the enemy.</summary>
        private const float NearEnough = 35f;
        private const float LargestStep = 45f;

        /// <summary>In metres, more than the reach of the weapon, for the walk around the enemy.</summary>
        private const float RoomWhileWalking = 1.5f;
        private const float RoomInFront = 3f;
        private const float ShareOfReach = 0.7f;
        private const float SecondsToRemember = 2f;
        private const float CrowdDistance = 6f;
        private const float ChestHeight = 1f;

        private static readonly Dictionary<SettlerBody, Claim> s_claims = new Dictionary<SettlerBody, Claim>();

        private Character _enemy;
        private float _goal;
        private float _nextChoice;
        private float _giveUpAt;
        private float _straightUntil;

        public bool IsGoingStraight => Time.time < _straightUntil;

        /// <summary>Whether to hit now, for somebody who is near enough.</summary>
        public bool IsInPlace(SettlerMind mind, Character enemy, float reach)
        {
            Choose(mind, enemy, reach);
            return IsGoingStraight || Time.time > _giveUpAt || Mathf.Abs(Mathf.DeltaAngle(BearingOf(enemy, mind.transform.position), _goal)) < NearEnough;
        }

        /// <returns>The next place on the way to the enemy.</returns>
        public Vector3 NextPlace(SettlerMind mind, Character enemy, float reach)
        {
            Choose(mind, enemy, reach);
            if (IsGoingStraight)
            {
                return enemy.transform.position;
            }

            float own = BearingOf(enemy, mind.transform.position);
            bool isOnRightSide = Mathf.Abs(Mathf.DeltaAngle(own, _goal)) < NearEnough;
            return isOnRightSide ? enemy.transform.position : PlaceAt(enemy, AttackPlace.StepTowards(own, _goal, LargestStep), reach + RoomWhileWalking);
        }

        /// <summary>Something is in the way around the enemy.</summary>
        public void GoStraight() => _straightUntil = Time.time + SecondsWithoutAfterStuck;

        /// <summary>Also true when nobody knows whom the enemy fights.</summary>
        public static bool IsTarget(Character enemy, SettlerMind mind)
        {
            BaseAI ai = enemy.GetBaseAI();
            return ai == null || ai.GetTargetCreature() == null || ai.GetTargetCreature() == mind.Body;
        }

        public static bool HasRoomBehind(Character enemy, float reach) => IsFree(enemy, BackOf(enemy), reach * ShareOfReach);

        /// <returns>The next place on the way to the back of the enemy, further away while it could still be hit from the front.</returns>
        public static Vector3 NextPlaceToBack(SettlerMind mind, Character enemy, float reach)
        {
            float own = BearingOf(enemy, mind.transform.position);
            float facing = enemy.transform.eulerAngles.y;
            if (BackAttack.IsBehind(own, facing))
            {
                return enemy.transform.position;
            }

            float room = BackAttack.IsSafe(own, facing) ? RoomWhileWalking : RoomInFront;
            return PlaceAt(enemy, AttackPlace.StepTowards(own, BackOf(enemy), LargestStep), reach + room);
        }

        private static float BackOf(Character enemy) => enemy.transform.eulerAngles.y + 180f;

        public static float BearingOf(Character enemy, Vector3 place)
        {
            Vector3 way = place - enemy.transform.position;
            return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }

        private static Vector3 PlaceAt(Character enemy, float bearing, float distance) =>
            enemy.transform.position + Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * (enemy.GetRadius() + distance);

        private static bool IsFree(Character enemy, float bearing, float distance)
        {
            Vector3 place = PlaceAt(enemy, bearing, distance);
            return !Footing.IsBlocked(enemy.transform.position + Vector3.up * ChestHeight, place + Vector3.up * ChestHeight) && Footing.HasFloor(place) && !Footing.IsDeepWater(place);
        }

        private void Choose(SettlerMind mind, Character enemy, float reach)
        {
            bool isNew = enemy != _enemy;
            if (isNew || Time.time >= _nextChoice)
            {
                _enemy = enemy;
                _nextChoice = Time.time + SecondsBetweenChoices;
                float own = BearingOf(enemy, mind.transform.position);
                _goal = AttackPlace.Choose(own, enemy.transform.eulerAngles.y, IsTarget(enemy, mind), TakenAround(enemy, mind.Body), bearing => IsFree(enemy, bearing, reach * ShareOfReach));

                // The time only counts from near the enemy, see below.
                _giveUpAt = float.MaxValue;
            }

            if (_giveUpAt == float.MaxValue && Vector3.Distance(mind.transform.position, enemy.transform.position) < enemy.GetRadius() + reach + RoomWhileWalking)
            {
                _giveUpAt = Time.time + LongestWalkAround;
            }

            s_claims[mind.Body] = new Claim(enemy, _goal);
        }

        private static List<float> TakenAround(Character enemy, SettlerBody attacker)
        {
            foreach (SettlerBody old in s_claims.Where(claim => claim.Key == null || claim.Value.IsOver).Select(claim => claim.Key).ToList())
            {
                s_claims.Remove(old);
            }

            IEnumerable<float> players = Player.GetAllPlayers()
                .Where(player => Vector3.Distance(player.transform.position, enemy.transform.position) < CrowdDistance)
                .Select(player => BearingOf(enemy, player.transform.position));
            return s_claims.Where(claim => claim.Key != attacker && claim.Value.Enemy == enemy).Select(claim => claim.Value.Bearing).Concat(players).ToList();
        }

        private readonly struct Claim
        {
            private readonly float _time;

            public Claim(Character enemy, float bearing)
            {
                _time = Time.time;
                Enemy = enemy;
                Bearing = bearing;
            }

            public Character Enemy { get; }

            public float Bearing { get; }

            public bool IsOver => Enemy == null || Time.time - _time > SecondsToRemember;
        }
    }
}
