using System.Linq;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>What a thrall does while out with a player: stays or follows, fights or keeps away, and pulls a cart.</summary>
    internal sealed class ThrallLife
    {
        private const float NearDistance = 3f;

        /// <summary>The cart needs room to turn.</summary>
        private const float NearDistanceWithCart = 5f;

        /// <summary>Only walks again when the player is this much further away, or they would start and stop all the time.</summary>
        private const float Slack = 2f;
        private const float RunDistance = 9f;

        /// <summary>From the own place beside the player. The last steps are only worth it when the player stands still.</summary>
        private const float AtPlaceDistance = 0.6f;
        private const float LeftPlaceDistance = 1.2f;
        private const float LeftPlaceDistanceOnTheWay = 2.8f;

        /// <summary>So near to the player, it does not matter when the own place cannot be reached.</summary>
        private const float NearEnoughDistance = 7f;
        private const float SecondsToReachPlace = 3f;
        private const float SamePlaceDistance = 0.5f;

        /// <summary>Behind this distance the player is more important than a fight, until the thrall is near again.</summary>
        private const float FarBehindDistance = 20f;
        private const float CaughtUpDistance = 8f;
        private const float FightDistance = 25f;
        private const float DangerDistance = 12f;
        private const float DistanceToHide = 8f;
        private const float StayDistance = 1.5f;
        private const float LeftStayDistance = 3f;
        private const float LookAngle = 30f;
        private const float SecondsBetweenLooks = 0.5f;

        /// <summary>From the player. An aggressive thrall leaves everything outside alone.</summary>
        private const float AttackDistance = 18f;

        /// <summary>While the player walks on, each step is a new way, so the walk itself never notices that it leads nowhere.</summary>
        private const float SecondsUntilStuck = 7f;
        private const float MovedDistance = 1.5f;

        private readonly Companion _companion;
        private bool _isWalking;
        private bool _isFarBehind;
        private bool _isAtPlace;
        private Vector3? _unreachablePlace;
        private Character _nearest;
        private float _nextLook;
        private Vector3 _lastPlace;
        private float _secondsInPlace;

        public ThrallLife(Companion companion) => _companion = companion;

        public void Update(SettlerMind mind, Player leader, float dt)
        {
            if (leader.IsTeleporting())
            {
                mind.Stop();
                return;
            }

            if (_companion.Boat != null)
            {
                _companion.Ride.Update(mind, dt);
                return;
            }

            float distance = Utils.DistanceXZ(mind.transform.position, leader.transform.position);
            _isFarBehind = !_companion.IsStaying && distance > (_isFarBehind ? CaughtUpDistance : FarBehindDistance);
            Character enemy = _isFarBehind ? null : FindEnemy(mind, leader);
            if (enemy != null && _companion.MayFight)
            {
                CartPulling.LetGo(mind.Body, _companion.Cart);
                mind.Combat.Fight(mind, enemy, dt);
                return;
            }

            mind.Combat.Relax(mind);
            if (_companion.IsStaying)
            {
                StayThere(mind, enemy, dt);
            }
            else if (!CartPulling.TryFetch(_companion, mind, dt) && !TryKeepAway(mind, leader, dt))
            {
                Follow(mind, leader, distance, enemy, dt);
            }
        }

        private Character FindEnemy(SettlerMind mind, Player leader)
        {
            Vector3 center = _companion.IsStaying ? _companion.StayPlace : leader.transform.position;
            Character own = Attackers.OfSettler(mind.Body);
            bool canFightOwn = own != null && Vector3.Distance(own.transform.position, center) < FightDistance && mind.Combat.CanReach(own);
            Character enemy = canFightOwn ? own : LeaderFights.FindFor(mind, center, FightDistance);
            return enemy == null && _companion.Order == ThrallOrder.Aggressive ? FindPrey(mind, center) : enemy;
        }

        private Character FindPrey(SettlerMind mind, Vector3 center)
        {
            Character nearest = FindNearest(mind, center);
            return nearest != null && Vector3.Distance(nearest.transform.position, center) < AttackDistance && mind.Combat.CanReach(nearest) ? nearest : null;
        }

        private void StayThere(SettlerMind mind, Character enemy, float dt)
        {
            _isAtPlace = Utils.DistanceXZ(mind.transform.position, _companion.StayPlace) < (_isAtPlace ? LeftStayDistance : StayDistance);
            mind.Body.Status = "Waiting here for you";
            if (_isAtPlace)
            {
                Watch(mind, enemy);
            }
            else if (mind.WalkTo(_companion.StayPlace, StayDistance * 0.5f, false, dt, true) == WalkResult.Stuck)
            {
                // Better here than walking against a wall for ever.
                _companion.Stay(mind.transform.position);
            }
        }

        private void Follow(SettlerMind mind, Player leader, float distance, Character enemy, float dt)
        {
            bool isPulling = CartPulling.IsPulling(mind.Body, _companion.Cart);
            if (!isPulling && Formation.TryGetPlace(_companion, out Vector3 place))
            {
                FollowAt(mind, leader, place, enemy, dt);
                return;
            }

            float near = isPulling ? NearDistanceWithCart : NearDistance;
            _isWalking = distance > (_isWalking ? near : near + Slack);
            mind.Body.Status = isPulling ? "Pulling a cart for you" : DescribeFollowing();
            if (!_isWalking)
            {
                _secondsInPlace = 0f;
                Watch(mind, enemy);
                return;
            }

            bool isRunning = distance > RunDistance || leader.IsRunning();
            WalkResult result = mind.WalkTo(leader.transform.position, near, isRunning, dt, !isPulling);
            bool isStuck = GetsNowhere(mind, dt) || result == WalkResult.Stuck;
            if (isStuck && !isPulling && IsOnSafeGround(leader))
            {
                _secondsInPlace = 0f;
                mind.Body.PutAt(Companions.PlaceBeside(leader));
            }
        }

        /// <param name="place">The own one in the group around the player.</param>
        private void FollowAt(SettlerMind mind, Player leader, Vector3 place, Character enemy, float dt)
        {
            float distance = Utils.DistanceXZ(mind.transform.position, place);
            float farEnough = Formation.IsLeaderStanding ? LeftPlaceDistance : LeftPlaceDistanceOnTheWay;
            bool isUnreachable = _unreachablePlace.HasValue && Vector3.Distance(_unreachablePlace.Value, place) < SamePlaceDistance;
            _isWalking = !isUnreachable && distance > (_isWalking ? AtPlaceDistance : farEnough);
            mind.Body.Status = DescribeFollowing();
            if (!_isWalking)
            {
                _secondsInPlace = 0f;
                Watch(mind, enemy);
                return;
            }

            _unreachablePlace = null;
            WalkResult result = mind.WalkTo(place, AtPlaceDistance, distance > RunDistance || leader.IsRunning(), dt, true);
            bool isStuck = GetsNowhere(mind, dt) || result == WalkResult.Stuck;
            bool isNear = Vector3.Distance(mind.transform.position, leader.transform.position) < NearEnoughDistance;
            if (isNear && (isStuck || _secondsInPlace > SecondsToReachPlace))
            {
                _unreachablePlace = place;
            }
            else if (isStuck)
            {
                _secondsInPlace = 0f;
                mind.Body.PutAt(place + Vector3.up * 0.2f);
            }
        }

        private bool GetsNowhere(SettlerMind mind, float dt)
        {
            _secondsInPlace += dt;
            if (Vector3.Distance(mind.transform.position, _lastPlace) > MovedDistance)
            {
                _lastPlace = mind.transform.position;
                _secondsInPlace = 0f;
            }

            return _secondsInPlace > SecondsUntilStuck;
        }

        private string DescribeFollowing()
        {
            switch (_companion.Order)
            {
                case ThrallOrder.Aggressive:
                    return "Following you, and looking for enemies";
                case ThrallOrder.Passive:
                    return "Following you, without fighting";
                default:
                    return "Following you";
            }
        }

        public static bool IsOnSafeGround(Player leader) => leader.IsOnGround() && !leader.InWater() && !IsOnShip(leader);

        public static bool IsOnShip(Player leader) => leader.IsAttachedToShip() || leader.GetStandingOnShip() != null;

        private static void Watch(SettlerMind mind, Character enemy)
        {
            mind.Stop();
            if (enemy != null)
            {
                mind.Face(enemy.GetCenterPoint(), LookAngle);
            }
        }

        /// <summary>Goes behind the player, seen from the enemy. So the thrall is never far away.</summary>
        private bool TryKeepAway(SettlerMind mind, Player leader, float dt)
        {
            if (_companion.MayFight || _isFarBehind)
            {
                return false;
            }

            bool hasCart = CartPulling.IsPulling(mind.Body, _companion.Cart);
            Character danger = hasCart ? FindNearest(mind, mind.transform.position) : Attackers.OfSettler(mind.Body);
            if (danger == null || Vector3.Distance(danger.transform.position, mind.transform.position) > DangerDistance)
            {
                return false;
            }

            Vector3 away = leader.transform.position - danger.transform.position;
            away.y = 0f;
            Vector3 place = leader.transform.position + away.normalized * DistanceToHide;
            if (!leader.InInterior() && ZoneSystem.instance.GetGroundHeight(place, out float height))
            {
                place.y = height;
            }

            mind.Body.Status = $"Keeping away from {Localization.instance.Localize(danger.m_name)}";
            if (mind.WalkTo(place, NearDistance, true, dt) == WalkResult.Arrived)
            {
                Watch(mind, danger);
            }

            return true;
        }

        private Character FindNearest(SettlerMind mind, Vector3 center)
        {
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + SecondsBetweenLooks;
                _nearest = Character.GetAllCharacters()
                    .Where(character => !character.IsDead() && (_companion.Order != ThrallOrder.Aggressive || mind.Combat.CanReach(character)) && character.GetFaction() != Character.Faction.AnimalsVeg && character.GetFaction() != Character.Faction.TrainingDummy && BaseAI.IsEnemy(mind.Body, character))
                    .OrderBy(character => Vector3.Distance(character.transform.position, center))
                    .FirstOrDefault();
            }

            return _nearest != null && !_nearest.IsDead() ? _nearest : null;
        }
    }
}
