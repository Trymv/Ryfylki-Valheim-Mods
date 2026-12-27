using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>
    /// Wooden arms that follow the pose. The game's stand only has straight ones that cannot move, so copies of those are fastened to
    /// the bones of its invisible body.
    /// </summary>
    internal sealed class StandArms
    {
        private const string WoodenArmName = "ArmLeft";
        private const float Thickness = 0.05f;

        /// <summary>The lower arm goes a little past the wrist, so it reaches what it holds.</summary>
        private const float HandLength = 0.09f;

        private readonly List<GameObject> _parts;

        private StandArms(List<GameObject> parts)
        {
            _parts = parts;
        }

        /// <summary>Null when the stand has another shape than expected, for example after an update of the game.</summary>
        public static StandArms Make(ArmorStand stand)
        {
            Transform original = stand.GetComponentsInChildren<Transform>(true).FirstOrDefault(part => part.name == WoodenArmName && part.GetComponent<MeshFilter>() != null);
            VisEquipment body = stand.m_visEquipment;
            if (original == null || body.m_leftHand == null || body.m_rightHand == null)
            {
                return null;
            }

            List<GameObject> parts = new List<GameObject>();
            AddArm(original, body.m_leftHand.parent, parts);
            AddArm(original, body.m_rightHand.parent, parts);
            return new StandArms(parts);
        }

        public void Show(bool isShown) => _parts.ForEach(part => part.SetActive(isShown));

        private static void AddArm(Transform original, Transform hand, List<GameObject> parts)
        {
            Transform lowerArm = hand.parent;
            Transform upperArm = lowerArm.parent;
            parts.Add(MakePart(original, upperArm, lowerArm, 0f));
            parts.Add(MakePart(original, lowerArm, hand, HandLength));
        }

        /// <summary>A plank along the bone, from its start to the next one.</summary>
        private static GameObject MakePart(Transform original, Transform bone, Transform nextBone, float extraLength)
        {
            GameObject part = Object.Instantiate(original.gameObject, bone);
            part.name = "RyfylkiArm";
            Bounds shape = part.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 direction = nextBone.localPosition.normalized;
            float boneScale = Mathf.Max(0.0001f, bone.lossyScale.x);
            float length = nextBone.localPosition.magnitude + (extraLength / boneScale);
            float thickness = Thickness / boneScale;
            Vector3 scale = new Vector3(length / shape.size.x, thickness / shape.size.y, thickness / shape.size.z);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, direction);
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;
            part.transform.localPosition = (direction * length * 0.5f) - (rotation * Vector3.Scale(shape.center, scale));
            return part;
        }
    }
}
