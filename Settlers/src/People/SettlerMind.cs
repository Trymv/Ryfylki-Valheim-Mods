using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Raids;
using RyfylkiSettlers.Thralls;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    internal enum WalkResult
    {
        Walking,
        Arrived,

        /// <summary>No progress for a while.</summary>
        Stuck,
    }

    /// <summary>Decides what a settler does. It runs on the computer that owns the settler.</summary>
    internal sealed class SettlerMind : BaseAI
    {
        private const float SecondsWithoutTable = 10f;
        private const float DangerDistance = 15f;
        private const float FarthestAttacker = 30f;

        /// <summary>After the monster is gone. Without this, somebody near the edge would run in and out all the time.</summary>
        private const float SecondsToKeepHiding = 8f;
        private const float SecondsBetweenLooks = 0.5f;
        private const float SecondsBetweenMeals = 5f;
        private const float SecondsBetweenComfortChecks = 30f;
        private const float SecondsBetweenNoises = 1f;

        /// <summary>In metres. Monsters only attack what they see or hear, and without this settlers would make no sound at all.</summary>
        private const float NoiseOfSettler = 20f;

        private readonly HomeLife _home = new HomeLife();
        private IJob _job;
        private SettlerJob _jobKind;
        private bool _isFreeTime;
        private readonly Strike _strike = new Strike();
        private readonly ElbowRoom _elbowRoom = new ElbowRoom();
        private readonly Detour _detour = new Detour();
        private Journey _journey;
        private Departure _departure;
        private bool _isOutside;
        private Vector3 _lastPlace;
        private float _secondsInPlace;
        private bool _hasGivenUp;
        private float _timeWithoutTable;
        private float _nextLook;
        private float _nextMeal;
        private float _hidesUntil;
        private float _nextComfortCheck;
        private float _nextNoise;
        private bool _isDayFinished;
        private bool _isFighting;
        private bool _staysOnRoads;

        public SettlerBody Body { get; private set; }

        /// <summary>Null for a thrall who is out with a player, far from the town.</summary>
        public CommanderTable Table { get; private set; }

        /// <summary>Only valid during one update.</summary>
        public SettlerRecord Settler { get; private set; }

        public Combat Combat { get; } = new Combat();

        /// <summary>The nearest monster in the town, or null.</summary>
        public Character Threat { get; private set; }

        /// <summary>All monsters in the town, the nearest first.</summary>
        public List<Character> Threats { get; private set; } = new List<Character>();

        /// <summary>From where the settler stands to where they walk now.</summary>
        public List<Vector3> WayAhead => new[] { transform.position }.Concat(GameAccess.WayOf(this)).ToList();

        public float Efficiency { get; private set; } = 1f;

        public override bool UpdateAI(float dt)
        {
            if (Body.IsDead() || !base.UpdateAI(dt))
            {
                return false;
            }

            SmallTalk.HideUnheard(Body);
            Combat.Stamina.Update(Cities.FindTown(Body.TableId)?.Record.StaminaLevel ?? 0, dt);
            if (Body.IsStaggering())
            {
                Stop();
                return true;
            }

            if (Body.IsGliding)
            {
                return true;
            }

            Companion companion = Companions.Find(Body.SettlerId);
            if (companion != null)
            {
                return LiveOutside(companion, dt);
            }

            if (!FindOwnCity(dt))
            {
                return false;
            }

            _isOutside = false;
            Body.SetWalk(false);
            if (Table.Record.IsLeaving)
            {
                LeaveTown(dt);
                return true;
            }

            _departure = null;
            Eat();
            UpdateEfficiency();
            LookForThreat();
            ChooseJob();
            MakeNoise();
            if (CityWindow.IsLookingAt(Body))
            {
                WaitForPlayer();
            }
            else if (!TryHandleDanger(dt))
            {
                LiveTheDay(dt);
            }

            EdgeGuard.Check(Body);
            return true;
        }

        /// <summary>Call this in every update until it no longer says that the settler is walking.</summary>
        /// <param name="mayClimb">Whether the settler takes ladders and steep hills when there is no other way.</param>
        public WalkResult WalkTo(Vector3 target, float distance, bool run, float dt, bool mayClimb = false)
        {
            if (_journey == null || !_journey.IsTo(target))
            {
                _journey = new Journey(target, transform.position, _isOutside);
            }

            WalkResult result = _journey.HasArrived(transform.position, distance) ? WalkResult.Arrived : WalkResult.Walking;
            if (result == WalkResult.Walking)
            {
                m_pathAgentType = _journey.IsClimbing ? GentlePaths.Climber : GentlePaths.Walker;
                RoadPaths.AreUsed = !run || _staysOnRoads;
                RoadPaths.IsPatrol = _staysOnRoads;
                if (_journey.TryStepOnFloor(Body))
                {
                    ForgetStuckTime();
                    RoadPaths.IsPatrol = false;
                    _staysOnRoads = false;
                    return WalkResult.Walking;
                }

                if (_journey.Ladders != null)
                {
                    FollowLadders(run, dt);
                    return WalkResult.Walking;
                }

                bool isStanding = !TryFollowWay(target, run);
                bool isWrongFloor = mayClimb && !_journey.IsClimbing && EndsOnWrongFloor(target);
                bool needsOtherWay = (isWrongFloor || (mayClimb && isStanding)) && !_isOutside && Table != null;
                if (needsOtherWay && (_journey.TryCrossFloor(transform.position) || _journey.TryTakeLadders(this)))
                {
                    GameAccess.LastWaySearch(this) = 0f;
                    return WalkResult.Walking;
                }

                if (isWrongFloor)
                {
                    _journey.Climb();
                    GameAccess.LastWaySearch(this) = 0f;
                }

                if (isStanding && (TryLeaveFurniture() || IsWaitingForMap(target, dt)))
                {
                    return WalkResult.Walking;
                }

                bool wasClimbing = _journey.IsClimbing;
                Vector3? aside = _detour.Update(Body, NextBend(target), !isStanding, _isOutside, dt);
                if (aside.HasValue)
                {
                    MoveTowards(aside.Value, run);
                }

                GoAroundOthers(target);
                result = _journey.Update(transform.position, isStanding, mayClimb, dt);
                if (_journey.IsClimbing != wasClimbing)
                {
                    // The game would remember for some seconds that the other map had no way.
                    GameAccess.LastWaySearch(this) = 0f;
                }

                WatchForStuck(dt);
            }

            RoadPaths.IsPatrol = false;
            _staysOnRoads = false;

            if (result != WalkResult.Walking)
            {
                Stop();
            }

            if (result == WalkResult.Arrived)
            {
                ForgetStuckTime();
            }

            return result;
        }

        private void FollowLadders(bool run, float dt)
        {
            LadderWalk ladders = _journey.Ladders;
            m_pathAgentType = GentlePaths.Walker;
            bool isStanding = !TryFollowWay(ladders.Next, run);
            ladders.Update(this, isStanding, dt);
            ForgetStuckTime();
            RoadPaths.IsPatrol = false;
            _staysOnRoads = false;
            if (ladders.IsDone)
            {
                _journey.LeaveLadders();
                GameAccess.LastWaySearch(this) = 0f;
            }
        }

        /// <summary>No way leads down from a bed or a table, because in the map their edges are too high.</summary>
        private bool TryLeaveFurniture()
        {
            const float height = 0.3f;
            const float speed = 2.5f;
            if (!FreePlace.IsOnFurniture(transform.position) || !FreePlace.TryFind(transform.position, null, out Vector3 place))
            {
                return false;
            }

            Body.Glide(place, height, speed);
            GameAccess.LastWaySearch(this) = 0f;
            return true;
        }

        /// <summary>After the town was loaded, or in a corner where nobody was for a while.</summary>
        private bool IsWaitingForMap(Vector3 target, float dt)
        {
            const float secondsBetweenLooks = 1f;
            bool isWaiting = !_isOutside && !(GentlePaths.HasMap(transform.position, m_pathAgentType) && GentlePaths.HasMap(target, m_pathAgentType)) && _journey.MayWaitForMap(dt);
            if (isWaiting && Time.time - GameAccess.LastWaySearch(this) > secondsBetweenLooks)
            {
                GameAccess.LastWaySearch(this) = 0f;
            }

            return isWaiting;
        }

        /// <summary>
        /// The game's own method stops below or above the target, because it only looks at the distance seen from above. So nobody
        /// would ever walk up a tower from its foot.
        /// </summary>
        /// <returns>False when there is no way, or the settler is at the end of it.</returns>
        private bool TryFollowWay(Vector3 target, bool run)
        {
            const float levelStep = 0.3f;
            List<Vector3> way = GameAccess.WayOf(this);
            if (!FindPath(target) || way.Count == 0)
            {
                StopMoving();
                return false;
            }

            bool isLevel = Mathf.Abs(way[0].y - transform.position.y) < levelStep;
            if (!IsPast(way, run && isLevel))
            {
                MoveTowards(way[0] - transform.position, run);
                return true;
            }

            way.RemoveAt(0);
            if (way.Count == 0)
            {
                StopMoving();
            }

            return way.Count > 0;
        }

        private void GoAroundOthers(Vector3 target)
        {
            Body.SetMoveDir(Avoidance.Around(Body, Body.GetMoveDir(), NextBend(target), GentlePaths.IdOf(m_pathAgentType)));
        }

        /// <returns>The target itself on the last part of the way.</returns>
        private Vector3 NextBend(Vector3 target)
        {
            List<Vector3> way = GameAccess.WayOf(this);
            return way.Count > 1 ? way[0] : target;
        }

        /// <summary>Whether the next part of the way can begin. Corners are only cut where no wall is in the way, and never on stairs.</summary>
        private bool IsPast(List<Vector3> way, bool isFast)
        {
            const float exactly = 0.3f;
            const float roughly = 0.5f;
            const float roughlyWhenFast = 1f;
            const float aroundSomebody = 1.6f;
            float distance = Utils.DistanceXZ(way[0], transform.position);
            if (way.Count > 1 && distance < aroundSomebody && Avoidance.IsSomebodyAt(Body, way[0], roughlyWhenFast) && RoadPaths.HasRoom(transform.position, way[1], GentlePaths.IdOf(m_pathAgentType)))
            {
                // Somebody stands in the bend.
                return true;
            }

            if (distance >= (isFast ? roughlyWhenFast : roughly))
            {
                return false;
            }

            bool mustTurnExactly = way.Count > 1 && m_pathAgentType == GentlePaths.Walker && distance >= (isFast ? roughly : exactly);
            return !mustTurnExactly || RoadPaths.CanWalkStraight(transform.position, way[1], GentlePaths.IdOf(m_pathAgentType));
        }

        /// <summary>The way without ladders only leads to the foot of a tower, or to the edge of the floor above.</summary>
        private bool EndsOnWrongFloor(Vector3 target)
        {
            const float height = 2f;
            const float near = 4f;
            List<Vector3> way = GameAccess.WayOf(this);
            Vector3 end = way.Count > 0 ? way[way.Count - 1] : transform.position;
            float distance = Utils.DistanceXZ(end, target);
            return (Mathf.Abs(end.y - target.y) > height && distance < near) || (distance >= near && Footing.IsHigh(transform.position));
        }

        /// <summary>For places in the town that a settler must always be able to reach. Puts the settler there when there is no way.</summary>
        /// <returns>True when the settler is there.</returns>
        public bool WalkHomeTo(Vector3 target, float distance, bool run, float dt)
        {
            Vector3 start = transform.position;
            WalkResult result = WalkTo(target, distance, run, dt, true);
            if (result == WalkResult.Stuck)
            {
                List<Vector3> way = GameAccess.WayOf(this);
                string end = way.Count > 0 ? $"the way ended at {way[way.Count - 1]}" : "there was no way left";
                SettlersPlugin.Log.LogInfo($"{Settler.Name} found no way from {start} to {target} ({end}) and was put there.");
                Body.PutAt(FreePlace.TryFind(target, null, out Vector3 free) ? free : target + Vector3.up * 0.3f);
            }

            return result != WalkResult.Walking;
        }

        /// <summary>Slow steps in place of the normal jog. Only for this update.</summary>
        public void Stroll() => Body.SetWalk(true);

        /// <summary>For the round of a guard. Only for this update.</summary>
        public void StayOnRoads() => _staysOnRoads = true;

        public void Stop()
        {
            StopMoving();
            _journey = null;
        }

        /// <summary>For somebody who has nothing to do here, and makes room for the others.</summary>
        public void StandAround(float dt) => _elbowRoom.Stand(this, dt);

        /// <summary>For somebody who stands where they want to be.</summary>
        public void ForgetStuckTime()
        {
            _secondsInPlace = 0f;
            _hasGivenUp = false;
        }

        /// <returns>True when the settler looks at the point.</returns>
        public bool Face(Vector3 point, float angle)
        {
            LookAt(point);
            return IsLookingAt(point, angle);
        }

        public void WanderAround(Vector3 center, float dt)
        {
            m_pathAgentType = GentlePaths.Walker;
            RoadPaths.AreUsed = true;
            Stroll();
            RandomMovement(dt, center);
            GoAroundOthers(center);

            // Somebody who wanders often stands still, so it takes longer to notice.
            const float shareOfTime = 0.15f;
            WatchForStuck(dt * shareOfTime);
        }

        /// <summary>Guards and thralls carry their torch through the night while nothing attacks.</summary>
        public void HoldTorch() => Body.HoldTool(ToolBox.TorchFor(Settler));

        /// <summary>For breaks and for those who may not work.</summary>
        public void StayHome(string status, float dt)
        {
            Bed bed = FindBed();
            if (bed == null)
            {
                Wait(status, dt);
            }
            else
            {
                _home.StayUp(this, bed, status, false, dt);
            }
        }

        public void LeaveHome() => _home.Leave(this);

        protected override void Awake()
        {
            base.Awake();
            Body = GetComponent<SettlerBody>();
            m_avoidWater = true;
            Stop();
        }

        /// <summary>At the settler's own bed, from 1. Looked up now and then.</summary>
        public int Comfort { get; private set; } = 1;

        /// <summary>With a player. The town may be too far away to be loaded.</summary>
        private bool LiveOutside(Companion companion, float dt)
        {
            Table = Cities.Find(Body.TableId);
            Settler = companion.Settler;
            if (Settler == null || Player.m_localPlayer == null)
            {
                return false;
            }

            _job = null;
            _jobKind = Settler.Job;
            _strike.End(this);
            _isOutside = true;
            _timeWithoutTable = 0f;
            if (companion.Boat == null)
            {
                _home.Leave(this);
            }

            Body.SetWalk(false);
            if (Table != null)
            {
                Eat();
            }

            UpdateEfficiency();
            if (CityWindow.IsLookingAt(Body))
            {
                WaitForPlayer();
            }
            else
            {
                companion.Life.Update(this, Player.m_localPlayer, dt);
            }

            return true;
        }

        private void LeaveTown(float dt)
        {
            _strike.End(this);
            _home.Leave(this);
            _departure = _departure ?? new Departure(this);
            _departure.Update(this, dt);
        }

        private bool FindOwnCity(float dt)
        {
            Table = Cities.Find(Body.TableId);
            Settler = Table == null ? null : Table.Record.Find(Body.SettlerId);
            _timeWithoutTable = Settler == null ? _timeWithoutTable + dt : 0f;
            if (_timeWithoutTable > SecondsWithoutTable)
            {
                Body.Leave();
            }

            return Settler != null;
        }

        /// <summary>For somebody who wants to walk and gets nowhere: first without this enemy, and as the last help back to the table.</summary>
        private void WatchForStuck(float dt)
        {
            const float secondsUntilStuck = 30f;
            const float movedDistance = 1.5f;
            _secondsInPlace += dt;
            if (Vector3.Distance(transform.position, _lastPlace) > movedDistance)
            {
                _lastPlace = transform.position;
                ForgetStuckTime();
            }

            if (_secondsInPlace <= secondsUntilStuck || _isOutside || Table == null)
            {
                return;
            }

            _secondsInPlace = 0f;
            if (!_hasGivenUp && Combat.TryGiveUp())
            {
                _hasGivenUp = true;
            }
            else
            {
                _hasGivenUp = false;
                Vector3 hall = Table.transform.position;
                bool isFound = FreePlace.TryFind(hall, Table, out Vector3 place);
                SettlersPlugin.Log.LogInfo($"{Settler.Name} was stuck at {transform.position} ({Body.Status}) and was put beside the table.");
                Body.PutAt(isFound ? place : hall + Vector3.up);
                _journey = null;
            }
        }

        private Bed FindBed() => Table.Objects.FindBed(Settler.BedId);

        private void ChooseJob()
        {
            if (_job == null || _jobKind != Settler.Job || _isFreeTime != Settler.IsOffDuty)
            {
                Body.HoldTool(null);
                Body.StandUp();
                Body.Goal = null;
                _jobKind = Settler.Job;
                _isFreeTime = Settler.IsOffDuty;
                _job = _isFreeTime ? new FreeTime("Not working") : JobList.Make(_jobKind);
                Stop();
            }
        }

        private void WaitForPlayer()
        {
            Stop();
            if (!Body.IsResting)
            {
                Face(Player.m_localPlayer.GetHeadPoint(), 30f);
            }
        }

        /// <summary>Work in the day, some hours at home in the evening, and then to bed.</summary>
        private void LiveTheDay(float dt)
        {
            DayPart part = DayPlan.At(EnvMan.instance.GetDayFraction());
            Bed bed = FindBed();
            _isDayFinished &= part != DayPart.Work && !_job.CanFight(this);
            if (part == DayPart.Work || _job.WorksAtNight || bed == null)
            {
                Work(dt);
                return;
            }

            _strike.End(this);
            _isDayFinished = _isDayFinished || _job.FinishDay(this, dt);
            if (_isDayFinished && part == DayPart.Evening)
            {
                _home.StayUp(this, bed, "At home for the evening", false, dt);
            }
            else if (_isDayFinished)
            {
                _home.Sleep(this, bed, dt);
            }
        }

        private void Work(float dt)
        {
            if (_job.CanFight(this))
            {
                // Also on strike, guards protect the town.
                _strike.End(this);
            }
            else if (_strike.TryUpdate(this, dt))
            {
                return;
            }

            string problem = _job.Problem(this);
            if (problem == null)
            {
                _job.Update(this, dt);
            }
            else if (_job.WaitsAtHome(this))
            {
                StayHome(problem, dt);
            }
            else
            {
                Wait(problem, dt);
            }
        }

        /// <summary>Guards look for fights themselves. Others only fight back, or run home when they cannot.</summary>
        private bool TryHandleDanger(float dt)
        {
            if (_job.CanFight(this))
            {
                return false;
            }

            Character attacker = Attackers.OfSettler(Body);
            bool wasFighting = _isFighting;
            _isFighting = TryDefend(attacker, dt);
            if (_isFighting)
            {
                return true;
            }

            if (wasFighting)
            {
                Combat.PutWeaponsAway(this);
            }

            bool isAttacked = IsNear(attacker, FarthestAttacker);
            if (isAttacked || IsNear(Threat, DangerDistance))
            {
                _hidesUntil = Time.time + SecondsToKeepHiding;
            }

            bool isHiding = Time.time < _hidesUntil;
            if (isHiding)
            {
                Hide(isAttacked, dt);
            }

            return isHiding;
        }

        /// <summary>Settlers fight back. During a call to arms they also go to meet the enemies, as guards do.</summary>
        private bool TryDefend(Character attacker, float dt)
        {
            bool isCalled = Settler.Job != SettlerJob.Guard && CallToArms.IsActive(Table);
            bool isArmed = Body.HasWeapon || (isCalled && Archery.IsArcher(Settler));
            if (!isArmed || Body.GetHealthPercentage() < SettlersPlugin.Options.FleeHealth.Value)
            {
                return false;
            }

            Character ownAttacker = IsNear(attacker, FarthestAttacker) && Combat.CanReach(attacker) ? attacker : null;
            Character enemy = isCalled ? Enemies.Find(this, true) : ownAttacker;
            if (enemy == null)
            {
                return false;
            }

            _strike.End(this);
            _home.Leave(this);
            Combat.Fight(this, enemy, dt);
            return true;
        }

        private bool IsNear(Character character, float distance) => character != null && Vector3.Distance(character.transform.position, transform.position) < distance;

        private void Hide(bool isAttacked, float dt)
        {
            if (Body.IsResting && !isAttacked)
            {
                return;
            }

            Bed bed = FindBed();
            string status = isAttacked ? "Running from a monster" : "Hiding from monsters";
            _strike.End(this);
            _home.Leave(this);
            Body.HoldTool(null);
            Body.Status = status;
            WalkTo(bed == null ? Table.transform.position : bed.m_spawnPoint.position, 2f, true, dt, true);
        }

        private void MakeNoise()
        {
            if (Time.time >= _nextNoise && !Body.IsAsleep)
            {
                _nextNoise = Time.time + SecondsBetweenNoises;
                Body.AddNoise(NoiseOfSettler);
            }
        }

        /// <summary>Settlers who do not work do not eat either.</summary>
        private void Eat()
        {
            if (Time.time >= _nextMeal && !Settler.IsOffDuty)
            {
                _nextMeal = Time.time + SecondsBetweenMeals;
                if (FoodStore.IsHungry(Settler) && !FoodStore.TryEat(Table, Settler) && Settler.MealValue > 0f)
                {
                    Settler.MealValue = 0f;
                    Table.Save();
                }
            }
        }

        private void UpdateEfficiency()
        {
            if (Table != null && Time.time >= _nextComfortCheck)
            {
                _nextComfortCheck = Time.time + SecondsBetweenComfortChecks;
                Bed bed = FindBed();
                Comfort = Homes.ComfortOf(bed);
            }

            Efficiency = WorkMath.Efficiency(Settler.MealValue, Comfort, SettlersPlugin.Options.ComfortBonus.Value);
        }

        private void LookForThreat()
        {
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + SecondsBetweenLooks;
                Threats = Character.GetAllCharacters()
                    .Where(IsThreat)
                    .OrderBy(character => Vector3.Distance(character.transform.position, transform.position))
                    .ToList();
            }

            Threats.RemoveAll(threat => threat == null || threat.IsDead());
            Threat = Threats.FirstOrDefault();
        }

        private bool IsThreat(Character character)
        {
            Character.Faction faction = character.GetFaction();
            return faction != Character.Faction.AnimalsVeg
                && faction != Character.Faction.TrainingDummy
                && !character.IsDead()
                && IsEnemy(Body, character)
                && (Table.Record.Area.Contains(character.transform.position, GuardJob.ChaseMargin) || CanShootFromHere(character));
        }

        /// <summary>Archers leave monsters outside the town alone while something is in the way.</summary>
        private bool CanShootFromHere(Character character)
        {
            return Table.Record.Area.Contains(character.transform.position, GuardJob.ShootMargin) && Archery.IsArcher(Settler) && (Archery.CanHit(this, character) || Combat.Tower.CanHitFromTop(this, character));
        }

        private void Wait(string reason, float dt)
        {
            _home.Leave(this);
            Body.HoldTool(null);
            Body.Status = reason;
            if (Table.Record.Area.Contains(transform.position))
            {
                WanderAround(Table.transform.position, dt);
            }
            else
            {
                WalkHomeTo(Table.transform.position, 3f, false, dt);
            }
        }
    }
}
