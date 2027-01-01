using BepInEx.Configuration;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Farming
{
    /// <summary>A key takes up the plant you look at while it is still growing, and gives back what it cost.</summary>
    internal static class PlantRemoval
    {
        private const int Cheated = 2;
        private const float FurthestLook = 50f;
        private static int s_mask;

        private static ConfigEntry<KeyCode> RemoveKey => QualityOfLifePlugin.Options.RemovePlantKey;

        private static bool IsOn => QualityOfLifePlugin.Options.RemovePlants.Value;

        private static int Mask => s_mask != 0 ? s_mask : s_mask = LayerMask.GetMask("item", "piece", "piece_nonsolid", "Default", "static_solid", "Default_small", "terrain", "vehicle");

        /// <summary>With the cultivator in hand the game does not look for things to use, so this always looks by itself.</summary>
        public static void Update(Player player)
        {
            bool isAsked = IsOn && Keys.IsPressed(RemoveKey) && Keys.CanPlay(player);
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

        /// <summary>
        /// Null for plants that nobody can plant. Who planted it does not matter, because settlers of Ryfylki - Landnám leave
        /// no name on their plants. A plant that is fully grown is no longer a <see cref="Plant"/> in the game.
        /// </summary>
        private static Piece PlantedPiece(Plant plant) => plant == null || GameAccess.SavedData(plant) == null ? null : plant.GetComponent<Piece>();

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

        [HarmonyPatch(typeof(Plant), nameof(Plant.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(Plant __instance, ref string __result)
            {
                if (IsOn && RemoveKey.Value != KeyCode.None && __result.Length > 0 && PlantedPiece(__instance) != null)
                {
                    __result += $"\n[<color=yellow><b>{RemoveKey.Value}</b></color>] Remove";
                }
            }
        }
    }
}
