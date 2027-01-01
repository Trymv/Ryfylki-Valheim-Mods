using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Kills monsters, from a post, on a patrol, or wherever a settler is attacked. Needs pay each day.</summary>
    internal sealed class GuardJob : IJob, IAbsentJob
    {
        /// <summary>Guards follow monsters this far out of the town, in metres.</summary>
        public const float ChaseMargin = 6f;

        /// <summary>Archers shoot at monsters this far outside the town, without following them.</summary>
        public const float ShootMargin = 25f;

        private const float PostDistance = 0.8f;

        /// <summary>A guard who was pushed further away than this walks back.</summary>
        private const float LeftPostDistance = 1f;

        /// <summary>The last steps, which the maps of the game are too rough for.</summary>
        private const float ExactPostDistance = 0.25f;
        private const float SecondsForLastSteps = 2f;

        /// <summary>The round is worked out again after this time, because players build new roads.</summary>
        private const float SecondsBetweenRounds = 60f;
        private const float LookAngle = 25f;
        private const float PatrolDistance = 1.5f;
        private const float SecondsAtPatrolPlace = 4f;
        private const float LootDistance = 1.5f;

        /// <summary>One monster drops many things in the same place.</summary>
        private const float PickUpDistance = 2.5f;
        private const float SecondsBetweenLootSearches = 1f;

        /// <summary>How far inside the edge of the town the round goes, as a share of its sides.</summary>
        private const float RoundInset = 0.06f;

        /// <summary>Somebody this far above the post stands on the wall beside it, in metres.</summary>
        private const float HeightAbovePost = 0.6f;
        private const float HeightBelowPost = 1.2f;

        private readonly GuardPay _pay = new GuardPay();
        private readonly Healing _healing = new Healing();
        private readonly BallistaFilling _ballistas = new BallistaFilling();
        private readonly TownWalk _walk = new TownWalk(true);
        private Vector3 _knownPost;
        private float _direction;
        private bool _isAtPost;
        private float _secondsOfLastSteps;
        private List<Vector3> _round;
        private float _nextRound;
        private int _patrolIndex;
        private float _patrolWaitUntil;
        private readonly HashSet<ItemDrop> _unreachableLoot = new HashSet<ItemDrop>();
        private ItemDrop _loot;
        private float _nextLootSearch;
        private bool _isLootDelivered = true;

        public bool WorksAtNight => !SettlersPlugin.Options.DoGuardsSleep.Value;

        public bool CanFight(SettlerMind mind) => _pay.IsPaid(mind.Table, mind.Settler) && (_healing.HasPatient(mind) || FindEnemy(mind) != null);

        public bool WaitsAtHome(SettlerMind mind) => !_pay.IsPaid(mind.Table, mind.Settler);

        /// <summary>A hungry guard still fights when monsters come, only slower. One without pay does nothing.</summary>
        public string Problem(SettlerMind mind)
        {
            if (!_pay.IsPaid(mind.Table, mind.Settler))
            {
                return $"No pay: needs {SettlersPlugin.Options.GuardPay.Value} coins in the shared chest";
            }

            if (FindEnemy(mind) != null || _healing.HasPatient(mind))
            {
                return null;
            }

            // Without a post, guards walk around the town and still fight.
            return JobList.CommonProblem(mind.Table, mind.Settler) ?? BowProblem(mind.Settler);
        }

        public string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            return BowProblem(settler) ?? (settler.Duty == GuardDuty.Post && !settler.HasGuardPost ? "Needs a guard post" : null);
        }

        public void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            // Nothing attacks a town while nobody is near.
        }

        public void Update(SettlerMind mind, float dt)
        {
            if (_healing.TryHeal(mind, dt))
            {
                return;
            }

            Character enemy = FindEnemy(mind);
            if (enemy != null)
            {
                mind.LeaveHome();
                mind.Combat.Fight(mind, enemy, dt);
            }
            else if (!TryPickUpLoot(mind, dt) && !TryDeliverLoot(mind, dt))
            {
                mind.LeaveHome();
                mind.Combat.Relax(mind);
                if (!_ballistas.TryFill(mind, dt))
                {
                    DoDuty(mind, dt);
                }
            }
        }

        public bool FinishDay(SettlerMind mind, float dt)
        {
            if (_healing.TryHeal(mind, dt))
            {
                return false;
            }

            Character enemy = FindEnemy(mind);
            if (enemy != null)
            {
                mind.Combat.Fight(mind, enemy, dt);
                return false;
            }

            return !TryPickUpLoot(mind, dt) && Delivery.BringHome(mind, dt);
        }

        private static Character FindEnemy(SettlerMind mind) => Enemies.Find(mind, mind.Settler.Duty == GuardDuty.ProtectSettlers);

        private static string BowProblem(SettlerRecord settler) => settler.IsArcher && ToolBox.FindBow(settler) == null ? "Needs a bow or crossbow in a tool slot" : null;

        private void StandGuard(SettlerMind mind, float dt)
        {
            Vector3 post = mind.Settler.GuardPost;
            if (mind.Combat.Tower.TryStepDown(mind, dt))
            {
                mind.Body.Status = "Back to the guard post";
                return;
            }

            float height = mind.transform.position.y - post.y;
            _isAtPost = _isAtPost && Utils.DistanceXZ(mind.transform.position, post) < LeftPostDistance && height < HeightAbovePost && height > -HeightBelowPost;
            _isAtPost = _isAtPost || mind.WalkHomeTo(post, PostDistance, false, dt);
            mind.Body.Status = _isAtPost ? "On guard" : "Walking to the guard post";
            if (!_isAtPost)
            {
                _secondsOfLastSteps = 0f;
            }
            else if (_secondsOfLastSteps < SecondsForLastSteps && Utils.DistanceXZ(mind.transform.position, post) > ExactPostDistance)
            {
                _secondsOfLastSteps += dt;
                mind.Stroll();
                mind.MoveTowards(post - mind.transform.position, false);
            }
            else
            {
                _secondsOfLastSteps = SecondsForLastSteps;
                mind.Stop();
                Vector3 forward = Quaternion.Euler(0f, DirectionAt(mind, post), 0f) * Vector3.forward;
                mind.Face(mind.transform.position + forward * 10f + Vector3.up, LookAngle);
            }
        }

        /// <summary>What the player chose. Older posts look away from the middle of the town, or beside a wall that is in the way.</summary>
        private float DirectionAt(SettlerMind mind, Vector3 post)
        {
            if (mind.Settler.GuardDirection.HasValue)
            {
                return mind.Settler.GuardDirection.Value;
            }

            if (post != _knownPost)
            {
                _knownPost = post;
                Vector3 outwards = post - mind.Table.Record.Area.Center;
                _direction = Footing.FindView(post, Mathf.Atan2(outwards.x, outwards.z) * Mathf.Rad2Deg);
            }

            return _direction;
        }

        private List<Vector3> PlacesOf(SettlerMind mind)
        {
            if (mind.Settler.PatrolPlaces.Count > 1)
            {
                return mind.Settler.PatrolPlaces;
            }

            if (_round == null || Time.time >= _nextRound)
            {
                _nextRound = Time.time + SecondsBetweenRounds;
                _round = RoundThrough(mind.Table.Record.Area);
            }

            return _round;
        }

        /// <summary>Along the edge of the town, on the roads and floors near it.</summary>
        private static List<Vector3> RoundThrough(AreaRectangle area)
        {
            const float near = RoundInset;
            const float far = 1f - RoundInset;
            Vector2[] round = { new Vector2(near, near), new Vector2(0.5f, near), new Vector2(far, near), new Vector2(far, 0.5f), new Vector2(far, far), new Vector2(0.5f, far), new Vector2(near, far), new Vector2(near, 0.5f) };
            return round
                .Select(place => OnGround(area.PointAt(place.x, place.y)))
                .Select(edge => (Edge: edge, Road: RoadSearch.NearestTo(edge)))
                .Select(place => area.Contains(place.Road) ? place.Road : place.Edge)
                .ToList();
        }

        private static Vector3 OnGround(Vector3 point)
        {
            bool isKnown = ZoneSystem.instance.GetGroundHeight(point, out float height);
            return new Vector3(point.x, isKnown ? height : point.y, point.z);
        }

        private void DoDuty(SettlerMind mind, float dt)
        {
            switch (mind.Settler.Duty)
            {
                case GuardDuty.Patrol:
                    Patrol(mind, dt);
                    break;
                case GuardDuty.ProtectSettlers when !mind.Settler.HasGuardPost:
                    mind.Body.Status = "Looking after the settlers";
                    _walk.Update(mind, dt);
                    break;
                case GuardDuty.Post when !mind.Settler.HasGuardPost:
                    mind.Body.Status = "No guard post: walking around the town";
                    _walk.Update(mind, dt);
                    break;
                default:
                    StandGuard(mind, dt);
                    break;
            }
        }

        /// <summary>A place that cannot be reached is skipped.</summary>
        private void Patrol(SettlerMind mind, float dt)
        {
            mind.Body.Status = "On patrol";
            if (Time.time < _patrolWaitUntil)
            {
                return;
            }

            List<Vector3> places = PlacesOf(mind);
            _patrolIndex %= places.Count;
            if (!mind.Settler.DoesRunOnPatrol)
            {
                mind.Stroll();
            }

            mind.StayOnRoads();
            WalkResult result = mind.WalkTo(places[_patrolIndex], PatrolDistance, false, dt, true);
            if (result != WalkResult.Walking)
            {
                _patrolIndex++;
                _patrolWaitUntil = result == WalkResult.Arrived ? Time.time + SecondsAtPatrolPlace : 0f;
            }
        }

        private bool TryPickUpLoot(SettlerMind mind, float dt)
        {
            if (Time.time >= _nextLootSearch)
            {
                _nextLootSearch = Time.time + SecondsBetweenLootSearches;
                _unreachableLoot.RemoveWhere(item => item == null);
                _loot = Kills.LootFor(mind.Body, mind.transform.position, float.MaxValue).Find(item => !_unreachableLoot.Contains(item));
            }

            if (_loot == null)
            {
                return false;
            }

            mind.LeaveHome();
            mind.Body.Status = "Picking up loot";
            WalkResult result = mind.WalkTo(_loot.transform.position, LootDistance, false, dt);
            if (result == WalkResult.Arrived)
            {
                Kills.LootFor(mind.Body, _loot.transform.position, PickUpDistance).ForEach(item => PickUp(mind, item));
                mind.Table.Save();
                _loot = null;
                _nextLootSearch = 0f;
            }
            else if (result == WalkResult.Stuck)
            {
                _unreachableLoot.Add(_loot);
                _loot = null;
            }

            return true;
        }

        private static void PickUp(SettlerMind mind, ItemDrop item)
        {
            string prefabName = Utils.GetPrefabName(item.gameObject);
            mind.Settler.Carried.TryGetValue(prefabName, out int before);
            mind.Settler.Carried[prefabName] = before + item.m_itemData.m_stack;
            item.GetComponent<ZNetView>().ClaimOwnership();
            ZNetScene.instance.Destroy(item.gameObject);
        }

        /// <summary>For guards that stay on duty: one trip to the chest each evening.</summary>
        private bool TryDeliverLoot(SettlerMind mind, float dt)
        {
            bool isEvening = DayPlan.At(EnvMan.instance.GetDayFraction()) != DayPart.Work;
            _isLootDelivered &= isEvening;
            if (!isEvening || _isLootDelivered)
            {
                return false;
            }

            _isLootDelivered = Delivery.BringHome(mind, dt);
            return !_isLootDelivered;
        }
    }
}
