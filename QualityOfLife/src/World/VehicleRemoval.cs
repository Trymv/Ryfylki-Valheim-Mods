using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Chests;
using UnityEngine;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>
    /// The hammer takes down boats, carts and siege machines like buildings. The game marks them as impossible to remove, so that
    /// mark is lifted during the strike only. Wards and the workbench are still checked by the game.
    /// </summary>
    internal static class VehicleRemoval
    {
        private const string CargoBox = "CargoCrate";

        /// <summary>The vehicle that the hammer strikes right now.</summary>
        private static Piece s_struckVehicle;

        private static bool IsVehicle(Piece piece)
        {
            return piece.GetComponentInChildren<Ship>() != null
                || piece.GetComponentInChildren<Vagon>() != null
                || piece.GetComponentInChildren<Catapult>() != null
                || piece.GetComponentInChildren<SiegeMachine>() != null;
        }

        private static bool IsInUse(Piece vehicle)
        {
            // The game only asks the ship about players on board when it has no cargo room.
            return vehicle.GetComponentsInChildren<Ship>().Any(ship => !ship.CanBeRemoved())
                || vehicle.GetComponentsInChildren<Vagon>().Any(cart => cart.IsAttached())
                || vehicle.GetComponentsInChildren<Container>().Any(cargo => cargo.IsInUse() || NearbyChests.IsOpenElsewhere(cargo));
        }

        private static void PrepareForRemoval(Piece vehicle)
        {
            foreach (Container cargo in vehicle.GetComponentsInChildren<Container>())
            {
                // Another player may have changed it less than a second ago.
                GameAccess.LoadChest(cargo);
            }

            // The owner drops the cargo. As the owner, this PC does it at once and with the boxes chosen below.
            vehicle.GetComponent<ZNetView>().ClaimOwnership();
            bool dropsCargoByItself = vehicle.GetComponent<WearNTear>() != null;
            foreach (Container cargo in vehicle.GetComponentsInChildren<Container>())
            {
                UseBoxes(cargo);
                if (!dropsCargoByItself)
                {
                    GameAccess.DropCargo(cargo);
                }
            }

            DropEngineFuel(vehicle);
        }

        private static void UseBoxes(Container cargo)
        {
            if (cargo.m_destroyedLootPrefab == null)
            {
                cargo.m_destroyedLootPrefab = ZNetScene.instance.GetPrefab(CargoBox);
            }
        }

        /// <summary>The game only drops the fuel of an engine that has health of its own, which one inside a vehicle may lack.</summary>
        private static void DropEngineFuel(Piece vehicle)
        {
            foreach (Smelter engine in vehicle.GetComponentsInChildren<Smelter>())
            {
                if (engine.GetComponent<WearNTear>() == null)
                {
                    GameAccess.DropSmelterItems(engine);
                }
            }
        }

        [HarmonyPatch(typeof(Player), "RemovePiece")]
        internal static class StrikePatch
        {
            private static void Prefix(Player __instance, out bool __state)
            {
                Piece piece = __instance.GetHoveringPiece();
                __state = false;
                if (piece == null || !QualityOfLifePlugin.Options.RemoveVehicles.Value || !IsVehicle(piece))
                {
                    return;
                }

                __state = piece.m_canBeRemoved;
                s_struckVehicle = piece;
                piece.m_canBeRemoved = true;
            }

            /// <summary>Also runs after an error, so a vehicle never stays marked as removable.</summary>
            private static void Finalizer(bool __state)
            {
                if (s_struckVehicle != null)
                {
                    s_struckVehicle.m_canBeRemoved = __state;
                }

                s_struckVehicle = null;
            }
        }

        /// <summary>The last question that the game asks before it removes something.</summary>
        [HarmonyPatch(typeof(Piece), nameof(Piece.CanBeRemoved))]
        internal static class LastCheckPatch
        {
            private static void Postfix(Piece __instance, ref bool __result)
            {
                if (!__result || s_struckVehicle == null || __instance != s_struckVehicle)
                {
                    return;
                }

                __result = !IsInUse(__instance);
                if (__result)
                {
                    PrepareForRemoval(__instance);
                }
            }
        }
    }
}
