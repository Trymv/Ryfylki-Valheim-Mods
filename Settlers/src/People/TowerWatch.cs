using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// How an archer fights whose post is on a tower or a wall: from up there as long as anything can be hit, also from the top of
    /// the parapet. Goes down to help when nothing can be hit, and up again when something can.
    /// </summary>
    internal sealed class TowerWatch
    {
        private const int DirectionsAround = 16;
        private const float SecondsBetweenSearches = 30f;
        private const float SecondsBetweenChoices = 0.7f;
        private const float SecondsUntilGoingDown = 3f;
        private const float SecondsWithoutWay = 60f;
        private const float LookAngle = 25f;

        /// <summary>All distances are in metres.</summary>
        private const float WidthOfTop = 5.5f;
        private const float HighestParapet = 1.7f;
        private const float LowestStep = 0.8f;
        private const float HeightOfTop = 2f;
        private const float StillUpHeight = 1f;
        private const float HandToHand = 3f;
        private const float FarthestReturn = 40f;
        private const float DangerOnTheWay = 6f;
        private const float EyeHeight = 1.9f;
        private const float StepBetween = 0.5f;
        private const float WidthOfFeet = 0.25f;
        private const float LevelFeet = 0.25f;

        private static readonly float[] s_rings = { 0.9f, 1.6f, 2.3f, 3.1f, 4f, 5f };

        private readonly ShortStep _step = new ShortStep();
        private readonly List<Vector3> _places = new List<Vector3>();
        private Vector3 _knownPost;
        private float _nextSearch;
        private float _nextChoice;
        private float _nextReturnCheck;
        private float _secondsWithoutTarget;
        private float _noWayUntil;
        private bool _isGoingUp;
        private Character _target;
        private Vector3? _place;

        /// <returns>False when the settler shall fight as usual.</returns>
        public bool TryHandle(Combat combat, SettlerMind mind, Character enemy, float dt)
        {
            if (!HasTower(mind))
            {
                return false;
            }

            FindPlaces(mind.Settler.GuardPost);
            return IsUp(mind) ? TryShootFromTop(combat, mind, enemy, dt) : TryGoUp(combat, mind, enemy, dt);
        }

        /// <summary>Also for somebody who stands below the tower, as long as they can go up.</summary>
        public bool CanHitFromTop(SettlerMind mind, Character enemy)
        {
            if (!HasTower(mind) || Time.time < _noWayUntil || Vector3.Distance(mind.transform.position, mind.Settler.GuardPost) > FarthestReturn)
            {
                return false;
            }

            FindPlaces(mind.Settler.GuardPost);
            ItemDrop.ItemData bow = ToolBox.FindBow(mind.Settler);
            return _places.Exists(place => Archery.CanHitFrom(place, enemy, bow));
        }

        /// <summary>After a fight, from the top of the parapet back to the post.</summary>
        /// <returns>False when the settler stands somewhere else.</returns>
        public bool TryStepDown(SettlerMind mind, float dt)
        {
            const float aboveFloor = 0.5f;
            Vector3 post = mind.Settler.GuardPost;
            if (!Footing.IsHigh(post) || !IsUp(mind) || mind.transform.position.y < post.y + aboveFloor)
            {
                return false;
            }

            _step.GoTo(mind, post, dt);
            return true;
        }

        private static bool HasTower(SettlerMind mind)
        {
            SettlerRecord settler = mind.Settler;
            return mind.Table != null && settler.Job == SettlerJob.Guard && settler.HasGuardPost && settler.Duty != GuardDuty.Patrol && Archery.IsArcher(settler) && Footing.IsHigh(settler.GuardPost);
        }

        /// <summary>On the parapet counts too, but not on the stairs below the floor.</summary>
        private static bool IsUp(SettlerMind mind)
        {
            Vector3 offset = mind.transform.position - mind.Settler.GuardPost;
            return offset.y > -StillUpHeight && offset.y < HeightOfTop + StillUpHeight && new Vector2(offset.x, offset.z).magnitude < WidthOfTop;
        }

        private bool TryShootFromTop(Combat combat, SettlerMind mind, Character enemy, float dt)
        {
            _isGoingUp = false;
            if (mind.Threats.Any(threat => IsHandToHand(mind, threat)))
            {
                // Never from the parapet, or the settler would run over the edge.
                return TryStepDown(mind, dt);
            }

            ChooseTarget(mind, enemy);
            if (_target != null)
            {
                _secondsWithoutTarget = 0f;
                ShootFromPlace(combat, mind, dt);
                return true;
            }

            _secondsWithoutTarget += dt;
            if (_secondsWithoutTarget > SecondsUntilGoingDown)
            {
                combat.LowerBow(mind);
                return TryStepDown(mind, dt);
            }

            combat.LowerBow(mind);
            mind.Stop();
            mind.Body.Status = "Looking for enemies from above";
            mind.Face(enemy.GetCenterPoint(), LookAngle);
            return true;
        }

        private void ShootFromPlace(Combat combat, SettlerMind mind, float dt)
        {
            bool canHit = Archery.CanHit(mind, _target);
            if (!canHit && !_place.HasValue)
            {
                // It just went behind something. Another target or place is chosen in a moment.
                combat.LowerBow(mind);
                mind.Stop();
                return;
            }

            if (!canHit)
            {
                combat.LowerBow(mind);
                mind.Body.Status = "Stepping up to shoot";
                if (_step.GoTo(mind, _place.Value, dt) && !Archery.CanHit(mind, _target))
                {
                    // Not as good as it looked. The next search may find it again.
                    _places.Remove(_place.Value);
                    _nextChoice = 0f;
                }

                return;
            }

            combat.Shoot(mind, _target, dt);
        }

        /// <summary>Keeps the target as long as it can be hit, and otherwise takes the nearest one that can.</summary>
        private void ChooseTarget(SettlerMind mind, Character enemy)
        {
            bool canGoOn = _target != null && !_target.IsDead() && Archery.CanHit(mind, _target);
            if (canGoOn || (Time.time < _nextChoice && (_target == null || !_target.IsDead())))
            {
                return;
            }

            _nextChoice = Time.time + SecondsBetweenChoices;
            _target = null;
            _place = null;
            List<Character> enemies = mind.Threats.Concat(new[] { enemy }).Distinct().ToList();
            _target = enemies.Find(threat => Archery.CanHit(mind, threat));
            if (_target != null)
            {
                return;
            }

            ItemDrop.ItemData bow = ToolBox.FindBow(mind.Settler);
            foreach (Vector3 place in _places.OrderBy(place => Vector3.Distance(place, mind.transform.position)).TakeWhile(_ => _target == null))
            {
                _target = enemies.Find(threat => Archery.CanHitFrom(place, threat, bow));
                _place = place;
            }
        }

        private bool TryGoUp(Combat combat, SettlerMind mind, Character enemy, float dt)
        {
            if (Time.time >= _nextReturnCheck)
            {
                _nextReturnCheck = Time.time + SecondsBetweenChoices;
                bool isSafe = Vector3.Distance(enemy.transform.position, mind.transform.position) > DangerOnTheWay;
                _isGoingUp = isSafe && mind.Threats.Any(threat => CanHitFromTop(mind, threat));
            }

            if (!_isGoingUp)
            {
                return false;
            }

            combat.LowerBow(mind);
            mind.Body.Status = "Going up to shoot from above";
            if (mind.WalkTo(mind.Settler.GuardPost, 0.8f, true, dt, true) == WalkResult.Stuck)
            {
                _noWayUntil = Time.time + SecondsWithoutWay;
                _isGoingUp = false;
            }

            return true;
        }

        private static bool IsHandToHand(SettlerMind mind, Character threat)
        {
            Vector3 offset = threat.transform.position - mind.transform.position;
            return offset.magnitude - threat.GetRadius() < HandToHand && Mathf.Abs(offset.y) < HeightOfTop;
        }

        /// <summary>All places to stand on the same top, at most one for each ring and direction. Buildings change, so this is repeated.</summary>
        private void FindPlaces(Vector3 post)
        {
            if (Time.time < _nextSearch && post == _knownPost)
            {
                return;
            }

            _knownPost = post;
            _nextSearch = Time.time + SecondsBetweenSearches;
            _places.Clear();
            _places.Add(post);
            foreach (float ring in s_rings)
            {
                for (int i = 0; i < DirectionsAround; i++)
                {
                    Vector3 point = post + Quaternion.Euler(0f, i * 360f / DirectionsAround, 0f) * Vector3.forward * ring;
                    if (FreePlace.TryFindFloor(point, HighestParapet, LowestStep, out Vector3 floor) && IsWideEnough(floor) && IsOnSameTop(post, floor))
                    {
                        _places.Add(floor);
                    }
                }
            }
        }

        /// <summary>Nobody balances on the points of a palisade.</summary>
        private static bool IsWideEnough(Vector3 floor)
        {
            Vector3[] sides = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            return sides.All(side => FreePlace.HasFloorAt(floor + side * WidthOfFeet, LevelFeet));
        }

        /// <summary>With floor all the way and no wall between, so nobody jumps over to another tower.</summary>
        public static bool IsOnSameTop(Vector3 post, Vector3 floor)
        {
            float distance = Utils.DistanceXZ(post, floor);
            int steps = Mathf.CeilToInt(distance / StepBetween);
            return !Footing.IsBlocked(post + Vector3.up * EyeHeight, new Vector3(floor.x, post.y + EyeHeight, floor.z))
                && Enumerable.Range(1, steps).All(step => Footing.HasFloor(Vector3.Lerp(new Vector3(post.x, post.y + 0.8f, post.z), new Vector3(floor.x, post.y + 0.8f, floor.z), (float)step / steps)));
        }
    }
}
