using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    internal static class Forest
    {
        /// <summary>How far above and below the middle of the area trees are found, in metres.</summary>
        private const float HeightReserve = 60f;

        private static readonly int s_layers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");

        public static List<TreeBase> TreesIn(AreaRectangle area) => FindIn<TreeBase>(area);

        /// <summary>From a point beside a tree to its trunk, in metres and without the height.</summary>
        public static float DistanceToBark(TreeBase tree, Vector3 point)
        {
            // Trees stand in the ground, and the trunk is measured where an axe hits it.
            const float hitHeight = 1f;
            Vector3 start = point + Vector3.up * hitHeight;
            Vector3 toMiddle = tree.transform.position - point;
            toMiddle.y = 0f;
            Ray ray = new Ray(start, toMiddle);
            float reach = toMiddle.magnitude + 1f;
            return tree.GetComponentsInChildren<Collider>()
                .Select(part => part.Raycast(ray, out RaycastHit hit, reach) ? hit.distance : toMiddle.magnitude)
                .DefaultIfEmpty(toMiddle.magnitude)
                .Min();
        }

        public static List<T> FindIn<T>(AreaRectangle area)
            where T : Component
        {
            Vector3 halfSize = new Vector3(area.Width * 0.5f, HeightReserve, area.Length * 0.5f);
            return Physics.OverlapBox(area.Center, halfSize, Quaternion.Euler(0f, area.Yaw, 0f), s_layers)
                .Select(part => part.GetComponentInParent<T>())
                .Where(found => found != null && area.Contains(found.transform.position))
                .Distinct()
                .ToList();
        }
    }
}
