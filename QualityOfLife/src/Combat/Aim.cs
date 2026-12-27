using System;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>Finds what is below the mark in the middle of the screen.</summary>
    internal static class Aim
    {
        private const float LookDistance = 30f;
        private static int s_mask;

        private static int Mask => s_mask != 0 ? s_mask : s_mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "vehicle", "terrain", "character", "character_net", "character_ghost", "hitbox", "character_noenv");

        /// <summary>The camera is behind the player, so what stands between them does not count.</summary>
        public static bool TryFindHit(Player player, out RaycastHit found)
        {
            found = default;
            Camera camera = Utils.GetMainCamera();
            if (camera == null)
            {
                return false;
            }

            Vector3 start = camera.transform.position;
            Vector3 look = camera.transform.forward;
            float distanceToPlayer = Vector3.Dot(player.GetCenterPoint() - start, look);
            RaycastHit[] hits = Physics.RaycastAll(start, look, LookDistance, Mask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (first, second) => first.distance.CompareTo(second.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.distance >= distanceToPlayer && hit.collider.GetComponentInParent<Character>() != player)
                {
                    found = hit;
                    return true;
                }
            }

            return false;
        }
    }
}
