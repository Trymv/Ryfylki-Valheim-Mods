using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.People;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiSettlers.Trade
{
    /// <summary>The look of the merchant and the cart, made from things of the game without the parts that make them work.</summary>
    internal static class MerchantModel
    {
        private const string CartName = "Cart";
        private const int Clothes = 10;
        private const int HairStyles = 20;
        private const int BeardStyles = 15;

        /// <summary>Beside the cart, seen from its middle.</summary>
        public static readonly Vector3 PersonPlace = new Vector3(1.5f, 0.05f, 1.2f);

        /// <summary>Broken parts of the cart, which the game only shows sometimes.</summary>
        private static readonly string[] s_hiddenParts = { "cart_Destruction", "worn", "broken" };

        public static void AddCart(Transform parent)
        {
            GameObject cart = ZNetScene.instance.GetPrefab(CartName);
            foreach (MeshRenderer source in cart.GetComponentsInChildren<MeshRenderer>(true).Where(part => IsShown(part.transform, cart.transform)))
            {
                CopyPart(source, cart.transform, parent);
            }

            BoxCollider box = new GameObject("collider") { layer = LayerMask.NameToLayer("Default") }.AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            box.center = new Vector3(0f, 0.75f, 0f);
            box.size = new Vector3(1.6f, 1.3f, 2.2f);
        }

        public static Transform AddPerson(Transform parent, int seed)
        {
            System.Random dice = new System.Random(seed);
            GameObject sleeping = new GameObject("sleeping");
            sleeping.SetActive(false);
            GameObject person = Object.Instantiate(ZNetScene.instance.GetPrefab(SettlerPrefab.Name), sleeping.transform);
            RemoveWorkingParts(person);
            person.name = MerchantStand.Title;
            person.transform.localPosition = Vector3.zero;

            // Without this, the game would make a networked object of it.
            bool wasDisabled = ZNetView.m_forceDisableInit;
            ZNetView.m_forceDisableInit = true;
            try
            {
                person.transform.SetParent(parent, false);
                person.transform.localPosition = PersonPlace;
                person.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
            finally
            {
                ZNetView.m_forceDisableInit = wasDisabled;
                Object.Destroy(sleeping);
            }

            StandStill(person);
            Dress(person.GetComponent<VisEquipment>(), dice);
            return person.transform;
        }

        private static bool IsShown(Transform part, Transform root)
        {
            bool isShown = true;
            Transform current = part;
            while (isShown && current != root)
            {
                isShown = current.gameObject.activeSelf && !s_hiddenParts.Contains(current.name);
                current = current.parent;
            }

            return isShown;
        }

        private static void CopyPart(MeshRenderer source, Transform root, Transform parent)
        {
            MeshFilter mesh = source.GetComponent<MeshFilter>();
            if (mesh == null || !source.enabled)
            {
                return;
            }

            GameObject part = new GameObject(source.name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = root.InverseTransformPoint(source.transform.position);
            part.transform.localRotation = Quaternion.Inverse(root.rotation) * source.transform.rotation;
            part.transform.localScale = source.transform.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            part.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
        }

        /// <summary>From the last to the first, because parts that were added later can need earlier ones.</summary>
        private static void RemoveWorkingParts(GameObject person)
        {
            IEnumerable<MonoBehaviour> working = person.GetComponentsInChildren<MonoBehaviour>(true).Where(part => part != null && !(part is VisEquipment) && !(part is ZNetView));
            foreach (MonoBehaviour part in working.Reverse().ToList())
            {
                Object.DestroyImmediate(part);
            }
        }

        private static void StandStill(GameObject person)
        {
            // Physics would keep the person where they were made while the cart drives away.
            foreach (Rigidbody physics in person.GetComponentsInChildren<Rigidbody>(true))
            {
                Object.DestroyImmediate(physics);
            }

            // The animator starts with getting up from a bed.
            Animator animator = person.GetComponentInChildren<Animator>();
            animator.applyRootMotion = false;
            animator.SetBool("wakeup", false);
            animator.SetBool("onGround", true);
        }

        private static void Dress(VisEquipment look, System.Random dice)
        {
            bool isWoman = dice.Next(2) == 0;
            float skin = 0.6f + (float)dice.NextDouble() * 0.4f;
            look.SetModel(isWoman ? 1 : 0);
            look.SetSkinColor(new Vector3(skin, skin, skin));
            look.SetHairColor(new Vector3(0.62f, 0.45f, 0.28f));
            look.SetHairItem(HashOf($"Hair{dice.Next(1, HairStyles + 1)}"));
            look.SetBeardItem(isWoman ? 0 : HashOf($"Beard{dice.Next(1, BeardStyles + 1)}"));
            look.SetChestItem(HashOf($"{(isWoman ? "ArmorDress" : "ArmorTunic")}{dice.Next(1, Clothes + 1)}"));
            look.SetShoulderItem(HashOf("CapeLinen"), dice.Next(0, 4), 1);
        }

        private static int HashOf(string prefab) => prefab.GetStableHashCode();
    }
}
