using HarmonyLib;
using RyfylkiBuildables.Geometry;
using UnityEngine;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>For pieces that reach further out in the air than normal wood. The rest of the game's support still counts.</summary>
    internal sealed class AirSupport : MonoBehaviour
    {
        private const float LossPerMetreUp = 0.03f;

        /// <summary>
        /// Normal wood falls below 10. Hanging platforms hold a bit longer, so that a row can also start from a wall that is weak itself.
        /// Normal wood cannot be built on the last ones.
        /// </summary>
        private const float SmallestPlatformSupport = 2f;

        /// <summary>Set on the prefab, like the other public fields here.</summary>
        public float LengthOfPiece;

        public bool IsScaffold;

        private int PiecesInRow => IsScaffold ? AirReach.ScaffoldsInRow : AirReach.PlatformsInRow;

        [HarmonyPatch(typeof(WearNTear), "GetMaterialProperties")]
        private static class SupportPatch
        {
            /// <summary>Last, because Quality of Life+ makes the losses smaller, and these numbers must be the final ones.</summary>
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(WearNTear __instance, ref float minSupport, ref float horizontalLoss, ref float verticalLoss)
            {
                AirSupport support = __instance.GetComponent<AirSupport>();
                if (support != null)
                {
                    minSupport = support.IsScaffold ? minSupport : SmallestPlatformSupport;
                    horizontalLoss = ReachInAir.LossPerMetre(support.PiecesInRow, support.LengthOfPiece);
                    verticalLoss = Mathf.Min(LossPerMetreUp, horizontalLoss);
                }
            }
        }
    }
}
