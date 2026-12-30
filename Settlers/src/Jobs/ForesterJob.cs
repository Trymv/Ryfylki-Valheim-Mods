using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>
    /// Fells trees in the work area and plants new ones for a while, brings the wood to the chest, and then rests at home.
    /// With nothing to fell or plant, the small trees get some care.
    /// </summary>
    internal sealed class ForesterJob : IJob, IAbsentJob
    {
        private const float SecondsBetweenSearches = 3f;
        private const float SecondsForSwing = 1.6f;
        private const float SwingHitDelay = 0.5f;
        private const float SecondsForPlanting = 2f;
        private const float SecondsToAvoidTree = 120f;

        /// <summary>From the middle of the settler to the bark, in metres.</summary>
        private const float ReachToBark = 1.4f;
        private const float LongestReachToBark = 2.6f;
        private const float SecondsBeforeLongReach = 2f;
        private const float PlantDistance = 1.3f;
        private const float SecondsForCare = 3f;
        private const string PlantAnimation = "interact";

        /// <summary>To walk to a tree, fell it and plant the next, when nobody sees it.</summary>
        private const float SecondsForWay = 20f;

        private readonly Dictionary<TreeBase, float> _avoidedUntil = new Dictionary<TreeBase, float>();
        private Step _step = Step.Search;
        private TreeBase _tree;
        private Vector3 _lastPosition;
        private float _standingSeconds;
        private int _swingsLeft;
        private float _wait;
        private float _swingSeconds;
        private bool _isHitPending;
        private SaplingKind _kind;
        private Vector3 _plantPlace;
        private Plant _sapling;
        private float _breakTime;
        private bool _isWorkStarted;
        private float _restUntil;

        /// <summary>Why there was nothing to do, or null.</summary>
        private string _idleReason;

        private enum Step
        {
            Search,
            WalkToTree,
            Chop,
            WalkToPlant,
            Plant,
            WalkToSapling,
            CareForSapling,
            BringHome,
            Rest,
        }

        public bool WorksAtNight => false;

        public bool CanFight(SettlerMind mind) => false;

        public bool WaitsAtHome(SettlerMind mind) => false;

        public string Problem(SettlerMind mind) => JobList.CommonProblem(mind.Table, mind.Settler) ?? JobProblem(mind.Table, mind.Settler);

        public string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            string problem = JobList.ChestProblem(table, settler);
            if (problem != null)
            {
                return problem;
            }

            if (settler.WorkArea.IsEmpty)
            {
                return "Needs a work area";
            }

            return !settler.DoesOnlyPlant && ToolBox.FindAxe(settler) == null ? "Needs an axe in a tool slot" : null;
        }

        public void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            if (settler.DoesOnlyPlant)
            {
                return;
            }

            Container chest = table.Objects.FindChest(settler.ChestId);
            ItemDrop.ItemData axe = ToolBox.FindAxe(settler);
            int toolTier = axe.m_shared.m_toolTier;
            SteadyHarvest.Take(TreePlanter.StandIn(settler.WorkArea, SharedWork.ShareByPlace(table, SettlerJob.Forester)), time.Seconds, workSeconds, kind => SecondsForWay + SecondsForSwing * SwingsFor(kind.Plant.m_grownPrefabs[0].GetComponent<TreeBase>(), axe), kind =>
            {
                TreeBase tree = kind.Plant.m_grownPrefabs[0].GetComponent<TreeBase>();
                if (TreeLoot.ToolTierOf(tree) > toolTier)
                {
                    return false;
                }

                Goods.AddTimes(settler.Carried, Research.YieldOf(table, SettlerJob.Forester), found => TreeLoot.AddTo(found, tree, kind));
                return TreePlanter.TryTakeSeeds(settler, chest, kind);
            });
        }

        public bool FinishDay(SettlerMind mind, float dt)
        {
            _isWorkStarted = false;
            GoTo(mind, Step.Search);
            return Delivery.BringHome(mind, dt);
        }

        public void Update(SettlerMind mind, float dt)
        {
            _wait -= dt;
            if (!_isWorkStarted)
            {
                _isWorkStarted = true;
                _breakTime = Time.time + SettlersPlugin.Options.WorkSeconds.Value;
            }

            if (_step != Step.Rest)
            {
                mind.LeaveHome();
            }

            switch (_step)
            {
                case Step.WalkToTree:
                    WalkToTree(mind, dt);
                    break;
                case Step.Chop:
                    Chop(mind);
                    break;
                case Step.WalkToPlant:
                    WalkToPlant(mind, dt);
                    break;
                case Step.Plant:
                    Plant(mind);
                    break;
                case Step.WalkToSapling:
                    WalkToSapling(mind, dt);
                    break;
                case Step.CareForSapling:
                    CareForSapling(mind);
                    break;
                case Step.BringHome:
                    BringHome(mind, dt);
                    break;
                case Step.Rest:
                    Rest(mind, dt);
                    break;
                default:
                    Search(mind);
                    break;
            }
        }

        private static Container ChestOf(SettlerMind mind) => mind.Table.Objects.FindChest(mind.Settler.ChestId);

        private void Search(SettlerMind mind)
        {
            bool mayFell = !mind.Settler.DoesOnlyPlant;
            _idleReason = mayFell ? _idleReason : "Waiting for trees to grow";
            mind.Body.Status = _idleReason ?? "Looking for trees";
            if (_wait > 0f)
            {
                return;
            }

            _wait = SecondsBetweenSearches;
            if (Time.time >= _breakTime)
            {
                GoTo(mind, Step.BringHome);
            }
            else if (!(mayFell && TryFindTree(mind)) && !TryFindPlantPlace(mind) && !TryFindSapling(mind))
            {
                // Trees need a long time to grow, so there is time to bring everything home.
                GoTo(mind, Step.BringHome);
            }
        }

        private void GoTo(SettlerMind mind, Step step)
        {
            _step = step;
            bool isAtTree = step == Step.WalkToTree || step == Step.Chop;
            bool isAtSapling = step == Step.WalkToSapling || step == Step.CareForSapling;
            mind.Body.Goal = isAtTree ? _tree : isAtSapling ? _sapling : (Component)null;
        }

        private bool IsAvoided(TreeBase tree) => _avoidedUntil.TryGetValue(tree, out float until) && Time.time < until;

        private static bool IsTakenByOther(TreeBase tree, SettlerBody body) => SettlerBody.All.Any(other => other != body && other.Goal == tree);

        private bool TryFindTree(SettlerMind mind)
        {
            int toolTier = ToolBox.FindAxe(mind.Settler).m_shared.m_toolTier;
            TreeBase[] trees = Forest.TreesIn(mind.Settler.WorkArea).Where(tree => !IsAvoided(tree) && !IsTakenByOther(tree, mind.Body)).ToArray();
            TreeBase[] possible = trees.Where(tree => TreeLoot.ToolTierOf(tree) <= toolTier).ToArray();
            _tree = possible.OrderBy(tree => Vector3.Distance(tree.transform.position, mind.transform.position)).FirstOrDefault();
            _idleReason = _tree != null ? null : trees.Length > possible.Length ? "Needs a better axe for the trees here" : "Waiting for trees to grow";
            _standingSeconds = 0f;
            GoTo(mind, _tree == null ? Step.Search : Step.WalkToTree);
            return _tree != null;
        }

        private bool TryFindPlantPlace(SettlerMind mind)
        {
            _kind = TreePlanter.ChooseKind(mind.Settler, ChestOf(mind));
            bool isFound = _kind != null && TreePlanter.TryFindPlace(mind.Table, mind.Settler, _kind, out _plantPlace);
            GoTo(mind, isFound ? Step.WalkToPlant : Step.Search);
            return isFound;
        }

        private void WalkToTree(SettlerMind mind, float dt)
        {
            if (_tree == null || mind.Settler.DoesOnlyPlant)
            {
                GoTo(mind, Step.Search);
                return;
            }

            mind.Body.Status = "Walking to a tree";
            if (IsInReach(mind, dt))
            {
                mind.Stop();
                StartChopping(mind);
            }
            else if (mind.WalkTo(_tree.transform.position, 0f, false, dt) == WalkResult.Stuck)
            {
                _avoidedUntil[_tree] = Time.time + SecondsToAvoidTree;
                GoTo(mind, Step.Search);
            }
        }

        /// <summary>Thick trunks and bushes keep the settler away, so somebody who gets no closer may chop from further away.</summary>
        private bool IsInReach(SettlerMind mind, float dt)
        {
            Vector3 position = mind.transform.position;
            const float slowest = 0.3f;
            bool isStanding = Vector3.Distance(position, _lastPosition) < slowest * dt;
            _lastPosition = position;
            _standingSeconds = isStanding ? _standingSeconds + dt : 0f;
            float distance = Forest.DistanceToBark(_tree, position);
            return distance <= (_standingSeconds > SecondsBeforeLongReach ? LongestReachToBark : ReachToBark);
        }

        private static int SwingsFor(TreeBase tree, ItemDrop.ItemData axe) => WorkMath.SwingsNeeded(TreeLoot.HealthOfParts(tree), axe.GetDamage().m_chop);

        private void StartChopping(SettlerMind mind)
        {
            ItemDrop.ItemData axe = ToolBox.FindAxe(mind.Settler);
            mind.Body.HoldTool(axe);
            _swingsLeft = SwingsFor(_tree, axe);
            _isHitPending = false;
            _wait = 0f;
            GoTo(mind, Step.Chop);
        }

        private void Chop(SettlerMind mind)
        {
            if (_tree == null || mind.Settler.DoesOnlyPlant)
            {
                GoTo(mind, Step.Search);
                return;
            }

            mind.Body.Status = "Chopping a tree";
            mind.Face(_tree.transform.position + Vector3.up, 30f);
            if (_isHitPending && _wait < _swingSeconds - SwingHitDelay)
            {
                _isHitPending = false;
                _swingsLeft--;
                _tree.m_hitEffect.Create(_tree.transform.position + Vector3.up, Quaternion.identity);
            }

            if (_wait > 0f)
            {
                return;
            }

            if (_swingsLeft <= 0)
            {
                Fell(mind);
                return;
            }

            _swingSeconds = SecondsForSwing / Mathf.Clamp(mind.Efficiency, 0.5f, 2f);
            _wait = _swingSeconds;
            _isHitPending = true;
            Swing(mind);
        }

        private static void Swing(SettlerMind mind)
        {
            Attack attack = ToolBox.FindAxe(mind.Settler).m_shared.m_attack;
            mind.Body.PlayAnimation(attack.m_attackChainLevels > 1 ? attack.m_attackAnimation + "0" : attack.m_attackAnimation);
        }

        private void Fell(SettlerMind mind)
        {
            SettlerRecord settler = mind.Settler;
            Vector3 place = _tree.transform.position;
            SaplingKind kind = TreeKinds.SaplingOf(Utils.GetPrefabName(_tree.gameObject));
            Goods.AddTimes(settler.Carried, Research.YieldOf(mind.Table, SettlerJob.Forester), found => TreeLoot.AddTo(found, _tree, kind));
            _tree.m_destroyedEffect.Create(place, _tree.transform.rotation, _tree.transform);
            Remove(_tree);
            _tree = null;
            _kind = TreePlanter.ChooseKind(settler, ChestOf(mind));
            _plantPlace = place;
            _wait = 0f;
            GoTo(mind, _kind != null && TreePlanter.IsGoodPlace(settler, _kind, place) ? Step.WalkToPlant : Step.Search);
            mind.Table.Save();
        }

        private static void Remove(TreeBase tree)
        {
            tree.GetComponent<ZNetView>().ClaimOwnership();

            // It is destroyed at the end of the frame, and must not block the new tree until then.
            tree.gameObject.SetActive(false);
            ZNetScene.instance.Destroy(tree.gameObject);
        }

        private void WalkToPlant(SettlerMind mind, float dt)
        {
            mind.Body.Status = "Going to plant a tree";
            WalkResult result = mind.WalkTo(_plantPlace, PlantDistance, false, dt);
            if (result == WalkResult.Arrived)
            {
                mind.Body.HoldTool(null);
                mind.Body.PlayAnimation(PlantAnimation);
                _wait = SecondsForPlanting;
                GoTo(mind, Step.Plant);
            }
            else if (result == WalkResult.Stuck)
            {
                GoTo(mind, Step.Search);
            }
        }

        private void Plant(SettlerMind mind)
        {
            mind.Body.Status = "Planting a tree";
            mind.Face(_plantPlace, 30f);
            if (_wait <= 0f)
            {
                if (TreePlanter.TryPlant(mind.Settler, ChestOf(mind), _kind, _plantPlace))
                {
                    mind.Table.Save();
                }

                GoTo(mind, Step.Search);
            }
        }

        private bool TryFindSapling(SettlerMind mind)
        {
            _sapling = Saplings.Find(mind.Settler, mind.Body);
            GoTo(mind, _sapling == null ? Step.Search : Step.WalkToSapling);
            return _sapling != null;
        }

        private void WalkToSapling(SettlerMind mind, float dt)
        {
            if (_sapling == null)
            {
                GoTo(mind, Step.Search);
                return;
            }

            mind.Body.Status = "Going to a small tree";
            WalkResult result = mind.WalkTo(_sapling.transform.position, PlantDistance, false, dt);
            if (result == WalkResult.Arrived)
            {
                mind.Body.HoldTool(null);
                mind.Body.PlayAnimation(PlantAnimation);
                _wait = SecondsForCare;
                GoTo(mind, Step.CareForSapling);
            }
            else if (result == WalkResult.Stuck)
            {
                Saplings.RememberVisit(_sapling);
                GoTo(mind, Step.Search);
            }
        }

        private void CareForSapling(SettlerMind mind)
        {
            if (_sapling == null)
            {
                GoTo(mind, Step.Search);
                return;
            }

            mind.Body.Status = "Taking care of a small tree";
            mind.Face(_sapling.transform.position, 30f);
            if (_wait <= 0f)
            {
                Saplings.HelpGrow(_sapling);
                Saplings.RememberVisit(_sapling);
                GoTo(mind, Step.Search);
            }
        }

        private void BringHome(SettlerMind mind, float dt)
        {
            if (Delivery.BringHome(mind, dt))
            {
                _restUntil = Time.time + WorkMath.RestSeconds(SettlersPlugin.Options.RestSeconds.Value, mind.Efficiency);
                GoTo(mind, Step.Rest);
            }
        }

        private void Rest(SettlerMind mind, float dt)
        {
            float secondsLeft = _restUntil - Time.time;
            if (secondsLeft > 0f)
            {
                mind.StayHome(_idleReason == null ? $"Resting for {Mathf.CeilToInt(secondsLeft)} s" : _idleReason, dt);
                return;
            }

            _isWorkStarted = false;
            GoTo(mind, Step.Search);
        }
    }
}
