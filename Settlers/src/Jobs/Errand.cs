using System;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    internal enum ErrandState
    {
        Running,
        Done,

        /// <summary>There is no way, or the thing is gone.</summary>
        GivenUp,
    }

    /// <summary>Walking to a place and doing something there for a while.</summary>
    internal sealed class Errand
    {
        /// <summary>In metres. Those who found no way are put on a free place near it, so it cannot be less.</summary>
        private const float FarthestFromPlace = 4f;

        private bool _isThere;
        private bool _hadGoal;
        private float _wait;
        private int _done;

        public Vector3 Place { get; set; }

        /// <summary>What to look at while working.</summary>
        public Vector3 Focus { get; set; }

        /// <summary>Other settlers leave this alone. The errand ends when it disappears. Can be null.</summary>
        public Component Goal { get; set; }

        public float Distance { get; set; } = 1.3f;

        /// <summary>Whether the settler takes ladders and steep hills when there is no other way.</summary>
        public bool MayClimb { get; set; }

        /// <summary>A place in the town that must always be reached.</summary>
        public bool IsAtHome { get; set; }

        public string WalkStatus { get; set; }

        public string WorkStatus { get; set; }

        /// <summary>Null for empty hands.</summary>
        public ItemDrop.ItemData Tool { get; set; }

        public string Animation { get; set; } = "interact";

        /// <summary>For a normal settler.</summary>
        public float SecondsForEach { get; set; } = 2f;

        public int Times { get; set; } = 1;

        /// <summary>Called once before the first movement. Can be null.</summary>
        public Action OnStart { get; set; }

        /// <summary>Called with each movement. Can be null.</summary>
        public Action OnMove { get; set; }

        public Action OnDone { get; set; }

        /// <summary>Called when there is no way. Can be null.</summary>
        public Action OnStuck { get; set; }

        /// <summary>The first movement of the attack of a tool or weapon.</summary>
        public static string AnimationOf(ItemDrop.ItemData tool)
        {
            Attack attack = tool.m_shared.m_attack;
            return attack.m_attackChainLevels > 1 ? attack.m_attackAnimation + "0" : attack.m_attackAnimation;
        }

        public ErrandState Update(SettlerMind mind, float dt)
        {
            _hadGoal = _hadGoal || Goal != null;
            if (_hadGoal && Goal == null)
            {
                return ErrandState.GivenUp;
            }

            mind.Body.Goal = Goal;
            return _isThere ? Work(mind, dt) : Walk(mind, dt);
        }

        private ErrandState Walk(SettlerMind mind, float dt)
        {
            mind.Body.Status = WalkStatus;
            if (IsAtHome)
            {
                _isThere = mind.WalkHomeTo(Place, Distance, false, dt);
                return ErrandState.Running;
            }

            WalkResult result = mind.WalkTo(Place, Distance, false, dt, MayClimb);
            _isThere = result == WalkResult.Arrived;
            if (result == WalkResult.Stuck)
            {
                OnStuck?.Invoke();
                return ErrandState.GivenUp;
            }

            return ErrandState.Running;
        }

        private ErrandState Work(SettlerMind mind, float dt)
        {
            // Somebody who ran from a monster in the meantime must go back first.
            if (Utils.DistanceXZ(mind.transform.position, Place) > Distance + FarthestFromPlace)
            {
                _isThere = false;
                return ErrandState.Running;
            }

            mind.Body.Status = WorkStatus;
            mind.Body.HoldTool(Tool);
            mind.Face(Focus, 30f);
            _wait -= dt;
            if (_wait > 0f)
            {
                return ErrandState.Running;
            }

            if (_done >= Times)
            {
                OnDone();
                return ErrandState.Done;
            }

            if (_done == 0)
            {
                OnStart?.Invoke();
            }

            _done++;
            _wait = SecondsForEach / Mathf.Max(0.1f, mind.Efficiency);
            mind.Body.PlayAnimation(Animation);
            OnMove?.Invoke();
            return ErrandState.Running;
        }
    }
}
