using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>
    /// Poses that the game does not have. The body stands upright, and the arms are bent until the hands are where the weapon should be.
    /// </summary>
    internal sealed class StandHands
    {
        /// <summary>A weapon with this much below the hand is a spear, polearm or staff, and stands on the ground.</summary>
        private const float ShaftLength = 0.55f;
        private const float LowestHands = 1.1f;
        private const float HighestHands = 1.4f;
        private const float PoleHandHeight = 1.25f;
        private const float DistanceInFront = 0.24f;
        private const float DistanceToSide = 0.42f;

        /// <summary>From the middle of one fist to the other above it.</summary>
        private const float FistDistance = 0.08f;
        private const float HalfFistOffset = 0.02f;

        private readonly Transform _ground;
        private readonly Hand _left;
        private readonly Hand _right;

        public StandHands(ArmorStand stand)
        {
            _ground = stand.transform;
            _left = new Hand(stand.m_visEquipment.m_leftHand, -1f);
            _right = new Hand(stand.m_visEquipment.m_rightHand, 1f);
        }

        /// <summary>Weapons are turned and moved in the hand for some poses.</summary>
        public void ResetGrips()
        {
            _left.ResetGrip();
            _right.ResetGrip();
        }

        /// <summary>The point goes into the ground in front, with both hands on the handle. Spears and polearms stand on their shaft.</summary>
        public void PlantInFront(ItemDrop.ItemData weapon)
        {
            bool isHeldLeft = StandPlace.IsHeldLeft(weapon);
            Hand holding = isHeldLeft ? _left : _right;
            Reach size = Reach.Of(weapon, holding.WeaponScale);
            bool isPole = IsPole(size, isHeldLeft);
            bool isPointDown = !isPole && !isHeldLeft;
            float height = isPole ? PoleHandHeight : Mathf.Clamp(size.Tip, LowestHands, HighestHands);
            _right.MoveTo(_ground, new Vector3(HalfFistOffset, height, DistanceInFront));
            _left.MoveTo(_ground, new Vector3(-HalfFistOffset, height + FistDistance, DistanceInFront));
            holding.StraightenWeapon(size.Direction, isPointDown);
            if (isPole)
            {
                holding.SlideWeapon(_ground.up * (size.Butt - height));
            }
        }

        /// <summary>Like a guard: beside the body with the point up.</summary>
        public void HoldUpright(ItemDrop.ItemData weapon)
        {
            bool isHeldLeft = StandPlace.IsHeldLeft(weapon);
            Hand holding = isHeldLeft ? _left : _right;
            Reach size = Reach.Of(weapon, holding.WeaponScale);
            holding.MoveTo(_ground, new Vector3(holding.Side * DistanceToSide, PoleHandHeight, DistanceInFront));
            holding.StraightenWeapon(size.Direction, false);
            if (IsPole(size, isHeldLeft))
            {
                holding.SlideWeapon(_ground.up * (size.Butt - PoleHandHeight));
            }
        }

        private static bool IsPole(Reach size, bool isHeldLeft) => !isHeldLeft && size.Butt > ShaftLength;

        /// <summary>How far a weapon goes from the hand to both ends, and where it points.</summary>
        private readonly struct Reach
        {
            private const string HeldModelName = "attach";

            /// <summary>Weapons point along the z axis of the hand. Polearms are tilted by about 20 degrees, others hardly.</summary>
            private const float MostTilt = 40f;

            private Reach(float tip, float butt, Vector3 direction)
            {
                Direction = direction;
                Tip = tip;
                Butt = butt;
            }

            public Vector3 Direction { get; }

            public float Tip { get; }

            public float Butt { get; }

            private static Reach None => new Reach(0f, 0f, Vector3.forward);

            public static Reach Of(ItemDrop.ItemData weapon, float scale)
            {
                Transform model = weapon?.m_dropPrefab == null ? null : weapon.m_dropPrefab.transform.Find(HeldModelName);
                if (model == null)
                {
                    return None;
                }

                MeshFilter[] parts = model.GetComponentsInChildren<MeshFilter>(true).Where(part => part.gameObject.activeSelf && part.sharedMesh != null).ToArray();
                if (parts.Length == 0)
                {
                    return None;
                }

                Vector3 direction = parts.Select(part => LongestSide(model, part)).OrderByDescending(side => side.sqrMagnitude).First().normalized;
                if (Vector3.Angle(direction, Vector3.forward) > MostTilt)
                {
                    direction = Vector3.forward;
                }

                float modelScale = scale * model.localScale.z;
                float[] ends = parts.SelectMany(part => CornersOf(part.sharedMesh.bounds).Select(corner => Vector3.Dot(direction, model.InverseTransformPoint(part.transform.TransformPoint(corner))))).ToArray();
                return new Reach(ends.Max() * modelScale, -ends.Min() * modelScale, direction);
            }

            /// <summary>Along the shaft or the blade, away from the hand.</summary>
            private static Vector3 LongestSide(Transform model, MeshFilter part)
            {
                Vector3 size = part.sharedMesh.bounds.size;
                Vector3 longest = Enumerable.Range(0, 3)
                    .Select(axis => new Vector3(axis == 0 ? size.x : 0f, axis == 1 ? size.y : 0f, axis == 2 ? size.z : 0f))
                    .Select(side => model.InverseTransformVector(part.transform.TransformVector(side)))
                    .OrderByDescending(side => side.sqrMagnitude).First();
                return longest.z < 0f ? -longest : longest;
            }

            private static Vector3[] CornersOf(Bounds bounds)
            {
                return Enumerable.Range(0, 8)
                    .Select(i => bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)))
                    .ToArray();
            }
        }

        /// <summary>An arm, and the point in its hand to which the game fastens weapons.</summary>
        private sealed class Hand
        {
            /// <summary>A completely straight arm looks stiff, and is where the calculation ends.</summary>
            private const float MostStretched = 0.999f;
            private static readonly Vector3 s_elbowDirection = new Vector3(0.55f, -1f, -0.3f);

            /// <summary>Closes each part of the fingers this much, which fits around a handle.</summary>
            private const float FingerBend = 55f;
            private static readonly string[] s_fingers = { "Index", "Middle", "Ring", "Pinky" };

            private readonly Dictionary<Transform, Quaternion> _openFingers = new Dictionary<Transform, Quaternion>();
            private readonly Transform _grip;
            private readonly Vector3 _gripPosition;
            private readonly Quaternion _gripRotation;

            public Hand(Transform grip, float side)
            {
                _grip = grip;
                _gripPosition = grip.localPosition;
                _gripRotation = grip.localRotation;
                Side = side;
            }

            /// <summary>1 for the right side of the stand, -1 for the left.</summary>
            public float Side { get; }

            public float WeaponScale => _grip.lossyScale.z;

            public void ResetGrip()
            {
                _grip.localPosition = _gripPosition;
                _grip.localRotation = _gripRotation;
                foreach (KeyValuePair<Transform, Quaternion> finger in _openFingers)
                {
                    finger.Key.localRotation = finger.Value;
                }

                _openFingers.Clear();
            }

            /// <summary>Makes a tilted weapon stand straight in the fist, with the point up or down.</summary>
            public void StraightenWeapon(Vector3 direction, bool isPointDown)
            {
                Quaternion turnedOver = Quaternion.Euler(0f, isPointDown ? 180f : 0f, 0f);
                _grip.localRotation = _gripRotation * turnedOver * Quaternion.FromToRotation(direction, Vector3.forward);
            }

            public void SlideWeapon(Vector3 distance) => _grip.position += distance;

            /// <summary>Closes the hand around an upright handle, with the thumb on top.</summary>
            /// <param name="ground">The stand itself.</param>
            /// <param name="place">The middle of the fist, seen from the stand.</param>
            public void MoveTo(Transform ground, Vector3 place)
            {
                Transform hand = _grip.parent;
                Transform lowerArm = hand.parent;
                Transform upperArm = lowerArm.parent;
                Vector3 target = ground.position + (ground.rotation * place);
                Vector3 forwards = Vector3.ProjectOnPlane(target - upperArm.position, ground.up);
                Quaternion toHand = Quaternion.Inverse(hand.rotation);
                Vector3 thumb = toHand * _grip.forward;
                Vector3 wristToFist = toHand * (_grip.position - hand.position);
                Quaternion handRotation = Quaternion.LookRotation(ground.up, forwards) * Quaternion.Inverse(Quaternion.LookRotation(thumb, wristToFist));
                Vector3 elbowDirection = ground.rotation * new Vector3(s_elbowDirection.x * Side, s_elbowDirection.y, s_elbowDirection.z);
                BendArm(upperArm, lowerArm, hand, target - (handRotation * wristToFist), elbowDirection);
                hand.rotation = handRotation;
                CloseFingers(hand);
            }

            private void CloseFingers(Transform hand)
            {
                foreach (Transform finger in hand.GetComponentsInChildren<Transform>().Where(IsFinger))
                {
                    if (!_openFingers.ContainsKey(finger))
                    {
                        _openFingers.Add(finger, finger.localRotation);
                    }

                    finger.localRotation = Quaternion.Euler(FingerBend, 0f, 0f);
                }
            }

            /// <summary>The bones are named like RightHandIndex1. The thumb stays as it is, and the ends of the fingers have no skin.</summary>
            private static bool IsFinger(Transform bone) => char.IsDigit(bone.name[bone.name.Length - 1]) && s_fingers.Any(finger => bone.name.Contains("Hand" + finger));

            /// <summary>Finds the elbow from the lengths of both parts of the arm.</summary>
            private static void BendArm(Transform upperArm, Transform lowerArm, Transform hand, Vector3 wrist, Vector3 elbowDirection)
            {
                Vector3 shoulder = upperArm.position;
                float upperLength = Vector3.Distance(shoulder, lowerArm.position);
                float lowerLength = Vector3.Distance(lowerArm.position, hand.position);
                Vector3 direction = (wrist - shoulder).normalized;
                float distance = Mathf.Clamp(Vector3.Distance(shoulder, wrist), Mathf.Abs(upperLength - lowerLength) + 0.01f, (upperLength + lowerLength) * MostStretched);
                float along = ((upperLength * upperLength) - (lowerLength * lowerLength) + (distance * distance)) / (2f * distance);
                float aside = Mathf.Sqrt(Mathf.Max(0f, (upperLength * upperLength) - (along * along)));
                Vector3 elbow = shoulder + (direction * along) + (Vector3.ProjectOnPlane(elbowDirection, direction).normalized * aside);
                upperArm.rotation = Quaternion.FromToRotation(lowerArm.position - shoulder, elbow - shoulder) * upperArm.rotation;
                Vector3 reachableWrist = shoulder + (direction * distance);
                lowerArm.rotation = Quaternion.FromToRotation(hand.position - lowerArm.position, reachableWrist - lowerArm.position) * lowerArm.rotation;
            }
        }
    }
}
