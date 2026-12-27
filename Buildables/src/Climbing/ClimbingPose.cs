using RyfylkiBuildables.Geometry;
using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>
    /// The game has no climbing animation, so the hands and feet are put on the rungs here, after its own animation. It works
    /// for every player who climbs, with the data that they share.
    /// </summary>
    internal sealed class ClimbingPose : MonoBehaviour
    {
        private const float HandReach = 1.7f;
        private const float FootReach = 0.3f;
        private const float HandSide = 0.2f;
        private const float FootSide = 0.13f;
        private const float HandFromLadder = 0.07f;

        /// <summary>The bone is in the ankle, behind and above the toes that stand on the rung.</summary>
        private const float AnkleFromLadder = 0.16f;

        private const float AnkleAboveRung = 0.09f;
        private const float LiftDistance = 0.1f;
        private const float BlendsPerSecond = 6f;

        /// <summary>Higher than any ladder.</summary>
        private const float NoTop = 9999f;

        private static readonly int s_bottomData = "ryfylki.climbBottom".GetStableHashCode();
        private static readonly int s_upData = "ryfylki.climbUp".GetStableHashCode();
        private static readonly int s_shapeData = "ryfylki.climbShape".GetStableHashCode();

        private Player _player;
        private Limb _leftArm;
        private Limb _rightArm;
        private Limb _leftLeg;
        private Limb _rightLeg;
        private float _weight;
        private Vector3 _bottom;
        private Vector3 _up = Vector3.up;
        private Vector3 _toLadder;
        private Vector3 _right;
        private float _spacing;
        private float _top;

        public static void Share(Player player, ClimbableLadder ladder, Vector3 outward)
        {
            ZDO data = FindData(player);
            if (data != null)
            {
                float top = ladder.FindAbove(outward) == null ? ladder.Length : NoTop;
                data.Set(s_bottomData, ladder.Bottom);
                data.Set(s_upData, ladder.Up);
                data.Set(s_shapeData, new Vector3(LadderRungs.Spacing(ladder.Length), top, 0f));
            }
        }

        public static void ShareStop(Player player) => FindData(player)?.Set(s_shapeData, Vector3.zero);

        private static ZDO FindData(Player player)
        {
            ZNetView view = GameAccess.ViewOf(player);
            return view != null && view.IsValid() ? view.GetZDO() : null;
        }

        private void Awake()
        {
            _player = GetComponent<Player>();
            Animator animator = GetComponentInChildren<Animator>();
            _leftArm = Limb.Find(animator, "LeftArm", "LeftForeArm", "LeftHand");
            _rightArm = Limb.Find(animator, "RightArm", "RightForeArm", "RightHand");
            _leftLeg = Limb.Find(animator, "LeftUpLeg", "LeftLeg", "LeftFoot");
            _rightLeg = Limb.Find(animator, "RightUpLeg", "RightLeg", "RightFoot");
        }

        private void LateUpdate()
        {
            bool isClimbing = ReadLadder();
            _weight = Mathf.MoveTowards(_weight, isClimbing ? 1f : 0f, BlendsPerSecond * Time.deltaTime);
            if (_weight > 0f && !_player.IsDead())
            {
                Pose();
            }
        }

        /// <summary>Keeps the last ladder, so that the arms can move away from it softly.</summary>
        private bool ReadLadder()
        {
            ZDO data = FindData(_player);
            Vector3 shape = data == null ? Vector3.zero : data.GetVec3(s_shapeData, Vector3.zero);
            if (shape.x <= 0f)
            {
                return false;
            }

            _spacing = shape.x;
            _top = shape.y;
            _bottom = data.GetVec3(s_bottomData, Vector3.zero);
            _up = data.GetVec3(s_upData, Vector3.up);
            return true;
        }

        private void Pose()
        {
            // The directions of the ladder and not of the body, which needs a moment to lean.
            float body = Vector3.Dot(transform.position - _bottom, _up);
            _toLadder = Vector3.ProjectOnPlane(transform.forward, _up).normalized;
            _right = Vector3.Cross(_up, _toLadder);
            Vector3 elbows = -_up - (_toLadder * 0.4f);
            Vector3 knees = _toLadder + (_up * 0.3f);
            _leftArm.Reach(HandPlace(body, -HandSide, false), elbows - (_right * 0.7f), _weight);
            _rightArm.Reach(HandPlace(body, HandSide, true), elbows + (_right * 0.7f), _weight);
            _leftLeg.Reach(FootPlace(body, -FootSide, true), knees - (_right * 0.5f), _weight);
            _rightLeg.Reach(FootPlace(body, FootSide, false), knees + (_right * 0.5f), _weight);
        }

        private Vector3 HandPlace(float body, float side, bool isOtherSide)
        {
            GripPlan grip = GripPlan.For(body, _spacing, HandReach, isOtherSide);
            return PlaceOnLadder(Mathf.Min(grip.Height, _top), side, HandFromLadder + (grip.Lift * LiftDistance));
        }

        private Vector3 FootPlace(float body, float side, bool isOtherSide)
        {
            GripPlan grip = GripPlan.For(body, _spacing, FootReach, isOtherSide);
            return PlaceOnLadder(Mathf.Max(grip.Height, 0f) + AnkleAboveRung, side, AnkleFromLadder + (grip.Lift * LiftDistance));
        }

        private Vector3 PlaceOnLadder(float height, float side, float distance)
        {
            return _bottom + (_up * height) + (_right * side) - (_toLadder * distance);
        }

        /// <summary>An arm or a leg.</summary>
        private readonly struct Limb
        {
            private readonly Transform _root;
            private readonly Transform _joint;
            private readonly Transform _end;

            private Limb(Transform root, Transform joint, Transform end)
            {
                _root = root;
                _joint = joint;
                _end = end;
            }

            /// <summary>By the names in the player model. The game's own search only knows other names, and finds no arms or legs.</summary>
            public static Limb Find(Animator animator, string root, string joint, string end)
            {
                return new Limb(FindBone(animator, root), FindBone(animator, joint), FindBone(animator, end));
            }

            private static Transform FindBone(Animator animator, string name)
            {
                Transform bone = Utils.FindChild(animator.transform, name);
                if (bone == null)
                {
                    BuildablesPlugin.Log.LogWarning($"The player has no bone {name}, so climbing is shown without it.");
                }

                return bone;
            }

            public void Reach(Vector3 target, Vector3 bendDirection, float weight)
            {
                if (_root == null || _joint == null || _end == null)
                {
                    return;
                }

                Quaternion endRotation = _end.rotation;
                float upperLength = Vector3.Distance(_root.position, _joint.position);
                float lowerLength = Vector3.Distance(_joint.position, _end.position);
                Vector3 wanted = Vector3.Lerp(_end.position, target, weight);
                Vector3 end = LimbBend.ReachablePoint(_root.position, wanted, upperLength, lowerLength);
                Vector3 bend = Vector3.Slerp(_joint.position - ((_root.position + _end.position) * 0.5f), bendDirection, weight);
                Vector3 joint = LimbBend.FindJoint(_root.position, end, upperLength, lowerLength, bend);
                _root.rotation = Quaternion.FromToRotation(_joint.position - _root.position, joint - _root.position) * _root.rotation;
                _joint.rotation = Quaternion.FromToRotation(_end.position - _joint.position, end - _joint.position) * _joint.rotation;
                _end.rotation = endRotation;
            }
        }
    }
}
