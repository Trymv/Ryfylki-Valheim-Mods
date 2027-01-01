using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stations
{
    /// <summary>Shift + E loads a ballista with all the missiles it has room for, from the inventory and nearby chests.</summary>
    internal static class BallistaFilling
    {
        private static bool IsOn => QualityOfLifePlugin.Options.FillBallistas.Value;

        /// <summary>Others have endless ammo.</summary>
        public static bool NeedsAmmo(Turret ballista) => ballista.m_targetEnemies && ballista.m_maxAmmo > 0;

        private static int RoomIn(Turret ballista) => ballista.m_maxAmmo - ballista.GetAmmo();

        private static ItemDrop FindLoadedAmmo(Turret ballista) => ballista.m_allowedAmmo.Select(kind => kind.m_ammo).FirstOrDefault(ammo => ammo.name == ballista.GetAmmoType());

        private static void FetchFromChestsIfMissing(Turret ballista, Humanoid user)
        {
            if (ballista.GetAmmo() > 0)
            {
                ChestMaterials.FetchOneIfMissing(user, FindLoadedAmmo(ballista));
            }
            else if (user.GetInventory().GetAmmoItem(ballista.m_ammoType) == null)
            {
                ItemDrop inChests = ballista.m_allowedAmmo.Select(kind => kind.m_ammo).FirstOrDefault(ammo => ChestStock.Count(SmelterKind.NameOf(ammo)) > 0);
                ChestMaterials.FetchOneIfMissing(user, inChests);
            }
        }

        /// <summary>Written straight to the saved data, because the game's way plays a sound for each missile.</summary>
        private static void FillUp(Turret ballista, Humanoid user)
        {
            ItemDrop ammo = FindLoadedAmmo(ballista);
            if (ammo == null)
            {
                return;
            }

            string name = SmelterKind.NameOf(ammo);
            int added = ChestStock.TakeFromUserAndChests(user, name, RoomIn(ballista));
            if (added <= 0)
            {
                return;
            }

            GameAccess.SavedData(ballista).Set(ZDOVars.s_ammo, ballista.GetAmmo() + added);
            Game.instance.IncrementPlayerStat(PlayerStatType.TurretAmmoAdded, added);

            // The game has added and announced the first one.
            user.Message(MessageHud.MessageType.Center, $"$msg_added {name} x{added + 1}");
        }

        [HarmonyPatch(typeof(Turret), nameof(Turret.Interact))]
        internal static class FillPatch
        {
            private static void Prefix(Turret __instance, Humanoid character, bool hold, bool alt, out bool __state)
            {
                __state = IsOn && alt && !hold && character == Player.m_localPlayer && !BallistaSwitch.IsAsked(__instance) && NeedsAmmo(__instance) && GameAccess.SavedData(__instance) != null && RoomIn(__instance) > 0;
                if (__state)
                {
                    __instance.GetComponentInParent<ZNetView>().ClaimOwnership();
                    FetchFromChestsIfMissing(__instance, character);
                }
            }

            private static void Postfix(Turret __instance, Humanoid character, bool __result, bool __state)
            {
                if (__state && __result && GameAccess.IsOwner(__instance))
                {
                    FillUp(__instance, character);
                }
            }
        }

        [HarmonyPatch(typeof(Turret), nameof(Turret.GetHoverText))]
        internal static class HintPatch
        {
            private static void Postfix(Turret __instance, ref string __result)
            {
                if (IsOn && NeedsAmmo(__instance) && !string.IsNullOrEmpty(__result) && PrivateArea.CheckAccess(__instance.transform.position, 0f, false))
                {
                    __result += Localization.instance.Localize("\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] Fill completely");
                }
            }
        }
    }
}
