using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>For settlers who do not work: they walk around in the town and talk to the others.</summary>
    internal sealed class FreeTime : IJob
    {
        private const float TalkDistance = 1.8f;
        private const float TalkEndDistance = 4f;
        private const float SecondsToTalk = 14f;
        private const float SecondsBetweenLines = 5f;
        private const float LongestApproach = 40f;
        private const float WalkDistance = 1.5f;
        private const float ChanceToTalk = 0.5f;
        private const float LookAngle = 30f;
        private const float SecondsWithoutPlace = 5f;

        private readonly string _reason;
        private Step _step = Step.Choose;
        private SettlerBody _partner;
        private Vector3 _place;
        private bool _mayClimb;
        private float _until;
        private float _nextLine;
        private bool _isDelivered;

        private enum Step
        {
            Choose,
            Walk,
            Approach,
            Talk,
            Stand,
        }

        /// <param name="reason">Why the settler does not work, for the player to read.</param>
        public FreeTime(string reason) => _reason = reason;

        public bool WorksAtNight => false;

        public bool CanFight(SettlerMind mind) => false;

        public string Problem(SettlerMind mind) => null;

        public bool WaitsAtHome(SettlerMind mind) => false;

        public bool FinishDay(SettlerMind mind, float dt)
        {
            _step = Step.Choose;
            return true;
        }

        public void Update(SettlerMind mind, float dt)
        {
            mind.LeaveHome();
            mind.HoldTorch();
            _isDelivered = _isDelivered || Delivery.BringHome(mind, dt);
            if (!_isDelivered)
            {
                return;
            }

            mind.Stroll();
            SettlerBody visitor = _step == Step.Talk ? null : SettlerBody.All.Find(other => other.IsTalkingTo(mind.Body));
            if (visitor != null)
            {
                Listen(mind, visitor);
                return;
            }

            switch (_step)
            {
                case Step.Walk:
                    Walk(mind, dt);
                    break;
                case Step.Approach:
                    Approach(mind, dt);
                    break;
                case Step.Talk:
                    Talk(mind);
                    break;
                case Step.Stand:
                    Stand(mind, dt);
                    break;
                default:
                    Choose(mind);
                    break;
            }
        }

        private static bool CanTalk(SettlerBody other, SettlerMind mind)
        {
            return other != null
                && other != mind.Body
                && other.TableId == mind.Body.TableId
                && !other.IsFallen
                && !other.IsAsleep
                && mind.Table.Record.Area.Contains(other.transform.position);
        }

        private void Choose(SettlerMind mind)
        {
            List<SettlerBody> others = SettlerBody.All.Where(other => CanTalk(other, mind)).ToList();
            _partner = others.Count > 0 && Random.value < ChanceToTalk ? others[Random.Range(0, others.Count)] : null;
            _until = Time.time + LongestApproach;
            if (_partner != null)
            {
                _step = Step.Approach;
            }
            else if (TownWalk.TryFindPlace(mind, out _place))
            {
                _step = Step.Walk;
                _mayClimb = !Footing.IsInTheOpen(mind.transform.position);
            }
            else
            {
                StandFor(SecondsWithoutPlace);
            }
        }

        private void Walk(SettlerMind mind, float dt)
        {
            mind.Body.Status = $"{_reason}: taking a walk";
            if (mind.WalkTo(_place, WalkDistance, false, dt, _mayClimb) != WalkResult.Walking)
            {
                StandFor(Random.Range(3f, 10f));
            }
        }

        private void Approach(SettlerMind mind, float dt)
        {
            mind.Body.Status = $"{_reason}: taking a walk";
            if (!CanTalk(_partner, mind) || Time.time > _until)
            {
                _step = Step.Choose;
                return;
            }

            // Behind a wall, the way goes on through the door until the two see each other.
            const float besideWall = 0.5f;
            bool isBehindWall = SmallTalk.IsWallBetween(mind.Body, _partner);
            WalkResult result = mind.WalkTo(_partner.transform.position, isBehindWall ? besideWall : TalkDistance, false, dt);
            if (result == WalkResult.Arrived && !isBehindWall)
            {
                _until = Time.time + SecondsToTalk;
                _nextLine = 0f;
                _step = Step.Talk;
            }
            else if (result != WalkResult.Walking)
            {
                _step = Step.Choose;
            }
        }

        private void Talk(SettlerMind mind)
        {
            bool isOver = Time.time > _until || !CanTalk(_partner, mind) || Vector3.Distance(_partner.transform.position, mind.transform.position) > TalkEndDistance || SmallTalk.IsWallBetween(mind.Body, _partner);
            if (isOver)
            {
                StandFor(1f);
                return;
            }

            mind.Body.TalkTo(_partner);
            Converse(mind, _partner, 0f);
        }

        private void Listen(SettlerMind mind, SettlerBody visitor)
        {
            _step = Step.Choose;
            Converse(mind, visitor, SecondsBetweenLines * 0.5f);
        }

        /// <param name="delay">Before the first words, so the two take turns.</param>
        private void Converse(SettlerMind mind, SettlerBody other, float delay)
        {
            mind.Stop();
            mind.Body.Status = $"{_reason}: talking to {other.GetHoverName()}";
            bool isFirst = Time.time - _nextLine > SecondsBetweenLines;
            _nextLine = isFirst ? Time.time + delay : _nextLine;
            if (mind.Face(other.GetHeadPoint(), LookAngle) && Time.time >= _nextLine)
            {
                _nextLine = Time.time + SecondsBetweenLines;
                SmallTalk.Say(mind.Body);
            }
        }

        private void StandFor(float seconds)
        {
            _until = Time.time + seconds;
            _step = Step.Stand;
        }

        private void Stand(SettlerMind mind, float dt)
        {
            mind.StandAround(dt);
            mind.Body.Status = $"{_reason}: enjoying the day";
            _step = Time.time > _until ? Step.Choose : Step.Stand;
        }
    }
}
