using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>Looks whether a loaded vein sticks out of the ground somewhere.</summary>
    internal static class VeinExposure
    {
        /// <summary>All in metres.</summary>
        private const float LeastHeight = 0.1f;
        private const float StepBetweenPoints = 0.75f;
        private const float AboveRock = 1f;

        public static bool IsVisible(GameObject rock) => rock.GetComponentsInChildren<Collider>().Any(part => part.enabled && !part.isTrigger && IsPartVisible(part));

        private static bool IsPartVisible(Collider part)
        {
            Bounds bounds = part.bounds;
            int stepsAlongX = Mathf.CeilToInt(bounds.size.x / StepBetweenPoints);
            int stepsAlongZ = Mathf.CeilToInt(bounds.size.z / StepBetweenPoints);
            return Enumerable.Range(0, stepsAlongX + 1).Any(x => Enumerable.Range(0, stepsAlongZ + 1).Any(z => IsPointVisible(part, new Vector3(
                Mathf.Min(bounds.min.x + x * StepBetweenPoints, bounds.max.x),
                bounds.max.y,
                Mathf.Min(bounds.min.z + z * StepBetweenPoints, bounds.max.z)))));
        }

        /// <param name="top">As high as the highest point of the part.</param>
        private static bool IsPointVisible(Collider part, Vector3 top)
        {
            if (!Heightmap.GetHeight(top, out float ground) || top.y < ground + LeastHeight)
            {
                return false;
            }

            Ray down = new Ray(top + Vector3.up * AboveRock, Vector3.down);
            return part.Raycast(down, out RaycastHit _, top.y + AboveRock - ground - LeastHeight);
        }
    }
}
