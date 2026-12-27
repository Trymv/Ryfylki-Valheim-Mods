using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Farming
{
    /// <summary>Shift + E on a plant that is still growing takes it up again and gives back what it cost.</summary>
    internal static class PlantRemoval
    {
        private const int Cheated = 2;
        private const float FurthestLook = 50f;
        private const float PauseAfterRemoval = 0.5f;
        private static int s_mask;

        private static bool IsOn => QualityOfLifePlugin.Options.RemovePlants.Value;

        private static int Mask => s_mask != 0 ? s_mask : s_mask = LayerMask.GetMask("item", "piece", "piece_nonsolid", "Default", "static_solid", "Default_small", "terrain", "vehicle");

        /// <summary>With the cultivator in hand the game does not look for things to use, so this does it instead.</summary>
        public static void Update(Player player)
        {
            bool isAsked = IsOn && player.InPlaceMode() && ZInput.GetButtonDown("Use") && ZInput.GetButton("AltPlace") && Keys.CanPlay(player);
            Transform camera = isAsked ? GameCamera.instance.transform : null;
            if (camera == null || !Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, FurthestLook, Mask))
            {
                return;
            }

            bool isClose = Vector3.Distance(player.m_eye.position, hit.point) < player.m_maxInteractDistance;
            Piece piece = isClose ? PlantedPiece(hit.collider.GetComponentInParent<Plant>()) : null;
            if (piece != null)
            {
                Remove(player, piece);
            }
        }

        /// <summary>Null for wild plants. A plant that is fully grown is no longer a <see cref="Plant"/> in the game.</summary>
        private static Piece PlantedPiece(Plant plant)
        {
            Piece piece = plant == null ? null : plant.GetComponent<Piece>();
            return piece != null && piece.IsPlacedByPlayer() && GameAccess.SavedData(plant) != null ? piece : null;
        }

        private static void Remove(Player player, Piece piece)
        {
            if (!PrivateArea.CheckAccess(piece.transform.position))
            {
                player.Message(MessageHud.MessageType.Center, "$msg_privatezone");
                return;
            }

            piece.GetComponent<ZNetView>().ClaimOwnership();
            if (!player.NoCostCheat() && !ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey()))
            {
                GiveBack(piece);
            }

            piece.m_placeEffect.Create(piece.transform.position, piece.transform.rotation);
            ZNetScene.instance.Destroy(piece.gameObject);
        }

        /// <summary>The game itself gives nothing back for most plants. The items fall down and are picked up as usual.</summary>
        private static void GiveBack(Piece piece)
        {
            bool isCheated = GameAccess.SavedData(piece).GetInt(ZDOVars.s_cheated) == Cheated;
            foreach (Piece.Requirement cost in piece.m_resources)
            {
                if (cost.m_resItem != null && cost.m_amount > 0)
                {
                    ItemDrop item = Object.Instantiate(cost.m_resItem.gameObject, piece.transform.position + (Vector3.up * 0.5f), Quaternion.identity).GetComponent<ItemDrop>();
                    item.SetStack(cost.m_amount);
                    ItemDrop.OnCreateNew(item);
                    item.m_itemData.m_cheated = isCheated;
                }
            }
        }

        [HarmonyPatch(typeof(Player), "Interact")]
        internal static class RemovePatch
        {
            private static bool Prefix(Player __instance, GameObject go, bool hold, bool alt, ref float ___m_lastHoverInteractTime)
            {
                bool isAsked = IsOn && alt && !hold && __instance == Player.m_localPlayer && !__instance.InAttack() && !__instance.InDodge();
                Piece piece = isAsked ? PlantedPiece(go.GetComponentInParent<Plant>()) : null;
                if (piece == null)
                {
                    return true;
                }

                // Otherwise E would at once also be used on what stands behind the plant.
                ___m_lastHoverInteractTime = Time.time + PauseAfterRemoval;
                Remove(__instance, piece);
                return false;
            }
        }

        [HarmonyPatch(typeof(Plant), nameof(Plant.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(Plant __instance, ref string __result)
            {
                if (IsOn && __result.Length > 0 && PlantedPiece(__instance) != null)
                {
                    __result += Localization.instance.Localize("\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] Remove");
                }
            }
        }
    }
}
