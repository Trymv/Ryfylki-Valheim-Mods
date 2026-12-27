using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>The things a piece needs besides its look: colliders, snap points and the two looks for its health.</summary>
    internal static class PieceParts
    {
        private const string SnapTag = "snappoint";
        private const float HiddenBelow = 0.015f;
        private const float DetailsBelow = 0.12f;

        public static Transform AddChild(Transform parent, string name, Vector3 position = default)
        {
            GameObject child = new GameObject(name) { layer = parent.gameObject.layer };
            child.transform.SetParent(parent, false);
            child.transform.localPosition = position;
            return child.transform;
        }

        public static void AddBox(Transform parent, Vector3 center, Vector3 size)
        {
            BoxCollider box = AddChild(parent, "collider", center).gameObject.AddComponent<BoxCollider>();
            box.size = size;
        }

        /// <param name="name">Shown when the player chooses the point with Q and E.</param>
        public static void AddSnapPoint(Transform piece, string name, Vector3 position)
        {
            GameObject point = AddChild(piece, name, position).gameObject;
            point.tag = SnapTag;
            point.SetActive(false);
        }

        /// <summary>Small parts are not drawn from far away.</summary>
        /// <param name="details">The parent of the small parts.</param>
        public static void AddDetailLevels(Transform look, Transform details)
        {
            Renderer[] all = look.GetComponentsInChildren<Renderer>(true);
            Renderer[] large = System.Array.FindAll(all, part => !part.transform.IsChildOf(details));
            LODGroup levels = look.gameObject.AddComponent<LODGroup>();
            levels.SetLODs(new[] { new LOD(DetailsBelow, all), new LOD(HiddenBelow, large) });
            levels.RecalculateBounds();
        }

        /// <summary>The game shows the worn look below 75 % health.</summary>
        public static void UseLooks(WearNTear wear, Transform normal, Transform worn)
        {
            wear.m_new = normal.gameObject;
            wear.m_worn = worn.gameObject;
            wear.m_broken = worn.gameObject;
            worn.gameObject.SetActive(false);
        }
    }
}
