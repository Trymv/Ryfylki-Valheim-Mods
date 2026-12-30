using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    [HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
    internal static class FillInsteadOfPlacingPiecePatch
    {
        private static bool Prefix(Player __instance, Piece piece, ref bool __result)
        {
            if (BuildingToolsPlugin.Instance.Precise.TryClick(__instance))
            {
                __result = false;
                return false;
            }

            FillController filling = BuildingToolsPlugin.Instance.Filling;
            if (!filling.ShouldReplaceNormalPlacement(__instance))
            {
                string problem = __instance == Player.m_localPlayer ? BuildingToolsPlugin.Instance.Hoe.FindProblem(__instance, true) : null;
                if (problem != null)
                {
                    __instance.Message(MessageHud.MessageType.Center, problem);
                }

                return problem == null;
            }

            __result = filling.TryFill(__instance, piece);
            return false;
        }
    }

    /// <summary>
    /// After a tool has built, the game would take the materials for one piece. The tools pay for everything in one go
    /// instead, because what a swap gives back can land on the ground when the inventory is full. Goes first, so mods that take
    /// from chests see an empty list too.
    /// </summary>
    [HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
    internal static class DoNotPayTwicePatch
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(Player __instance, ref Piece.Requirement[] requirements)
        {
            if (__instance == Player.m_localPlayer && BuildingToolsPlugin.Instance.Filling.HasJustPaid)
            {
                requirements = System.Array.Empty<Piece.Requirement>();
            }
        }
    }

    /// <summary>
    /// The game hides the ghost piece and refuses the click when a crop or a stone is in front of the ground, so the
    /// outline would flicker on a planted field.
    /// </summary>
    [HarmonyPatch(typeof(Player), "PieceRayTest")]
    internal static class AimAtGroundBehindPlantsPatch
    {
        private static void Postfix(
            Player __instance, ref bool __result, ref Vector3 point, ref Vector3 normal, ref Piece piece, ref Heightmap heightmap, Collider waterSurface)
        {
            if (heightmap != null || waterSurface != null || __instance != Player.m_localPlayer || !BuildingToolsPlugin.Instance.HasHoeTools.Value)
            {
                return;
            }

            HoeTool tool = HoePieces.ToolInHand(__instance);
            RaycastHit? ground = tool == null
                ? null
                : Aim.FindGroundBehindPlants(__instance, __instance.m_maxPlaceDistance + tool.Piece.m_extraPlacementDistance);
            if (ground.HasValue)
            {
                __result = true;
                point = ground.Value.point;
                normal = ground.Value.normal;
                piece = null;
                heightmap = ground.Value.collider.GetComponent<Heightmap>();
            }
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
    internal static class UseHoeWithOtherShapesPatch
    {
        private static void Prefix(Player __instance, ref Piece piece, Vector3 pos, bool cheated, out HoeStroke __state)
        {
            __state = BuildingToolsPlugin.Instance.Hoe.Begin(__instance, ref piece, pos, cheated);
        }

        /// <summary>Also runs after an error, because the settings of the game's own hoe must always be put back.</summary>
        private static void Finalizer(HoeStroke __state) => __state?.Finish();
    }

    /// <summary>Remembers what is planted with the cultivator or built with the hammer, so it can be undone.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
    internal static class RememberPlacedPiecesPatch
    {
        private static void Prefix() => PlantRecorder.Start();

        private static void Postfix(Player __instance, Piece piece, Vector3 pos, Quaternion rot, bool cheated)
        {
            ZDOID? newId = PlantRecorder.Stop();
            HoeController hoe = BuildingToolsPlugin.Instance.Hoe;
            if (newId.HasValue && !PlantRecorder.IsPlantingAgain && hoe.IsPlanting(__instance, piece))
            {
                hoe.RememberPlant(__instance, new PlantedPiece { Prefab = piece, Position = pos, Rotation = rot, Id = newId.Value }, cheated);
            }
            else if (newId.HasValue && !PlantRecorder.IsPlantingAgain)
            {
                NormalBuilding.OnPlaced(__instance, new PlannedPiece(pos, rot, (byte[])null) { Piece = piece }, newId.Value, cheated);
            }
        }
    }

    [HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
    internal static class FindNewPlantPatch
    {
        private static void Postfix(Piece __instance)
        {
            PlantRecorder.OnPieceCreated(__instance);
            CutPiece.OnPieceWithoutHealthCreated(__instance);
        }
    }

    [HarmonyPatch(typeof(Player), "Interact")]
    internal static class PickUpManyThingsPatch
    {
        private static bool Prefix(Player __instance, GameObject go, bool hold) => !PickupHelper.TryPickUp(__instance, go, hold);
    }

    [HarmonyPatch]
    internal static class DescribePickupKeysPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { typeof(Pickable), typeof(PickableItem), typeof(ItemDrop) }.Select(type => AccessTools.Method(type, "GetHoverText"));
        }

        private static void Postfix(MonoBehaviour __instance, ref string __result) => __result = PickupHelper.DescribeKeys(__instance, __result);
    }

    [HarmonyPatch(typeof(ObjectDB), "UpdateRegisters")]
    internal static class AddHoePiecesPatch
    {
        private static void Postfix(ObjectDB __instance) => HoePieces.AddTo(__instance);
    }

    [HarmonyPatch(typeof(WearNTear), "Awake")]
    internal static class ShapeCutPiecePatch
    {
        private static void Postfix(WearNTear __instance)
        {
            CutPiece.OnPieceCreated(__instance.gameObject);
            BuildingToolsPlugin.Instance.Overlaps.OnPieceCreated(__instance);
        }
    }

    /// <summary>In debug mode the game toggles flying with Z, also when the player wants to undo.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.ToggleDebugFly))]
    internal static class KeepFlyingStateWhenUndoingPatch
    {
        private static bool Prefix(Player __instance, ref bool __result)
        {
            bool isUndoing = BuildingToolsPlugin.Instance.Filling.IsPressingUndo(__instance);
            __result = __instance.InDebugFlyMode();
            return !isUndoing;
        }
    }

    /// <summary>The camera would zoom while the player scrolls in the settings.</summary>
    [HarmonyPatch(typeof(ZInput), "Internal_GetMouseScrollWheel")]
    internal static class KeepWheelFromGamePatch
    {
        private static void Postfix(ref float __result) => __result = BuildingToolsPlugin.Instance.Settings.IsBlockingInput ? 0f : __result;
    }

    /// <summary>
    /// The game frees the mouse and ignores the keys while its own text window is open, so the settings menu
    /// pretends to be one.
    /// </summary>
    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    internal static class BlockInputInSettingsMenuPatch
    {
        private static void Postfix(ref bool __result)
        {
            __result = __result || BuildingToolsPlugin.Instance.Settings.IsBlockingInput;
        }
    }

    /// <summary>
    /// The game asks this before a click. The tools check the materials themselves, because a swap gives some back
    /// and copying costs nothing.
    /// </summary>
    [HarmonyPatch(typeof(Player), nameof(Player.HaveRequirements), typeof(Piece), typeof(Player.RequirementMode))]
    internal static class LetToolsCheckMaterialsPatch
    {
        private static void Postfix(Player __instance, Player.RequirementMode mode, ref bool __result)
        {
            __result = __result || (mode == Player.RequirementMode.CanBuild
                && (BuildingToolsPlugin.Instance.Filling.ShouldReplaceNormalPlacement(__instance) || BuildingToolsPlugin.Instance.Precise.IsForPlacedPiece));
        }
    }

    /// <summary>Only the camera asks for this and for CanRotatePiece, to decide whether the wheel zooms.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.GetPlacementStatus))]
    internal static class DoNotZoomWhileTurningPatch
    {
        private static void Postfix(Player __instance, ref Player.PlacementStatus __result)
        {
            __result = BuildingToolsPlugin.Instance.IsUsingWheel(__instance) ? Player.PlacementStatus.Valid : __result;
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.CanRotatePiece))]
    internal static class DoNotZoomWithPiecesThatCannotTurnPatch
    {
        private static void Postfix(Player __instance, ref bool __result)
        {
            __result = __result || BuildingToolsPlugin.Instance.IsUsingWheel(__instance);
        }
    }

    /// <summary>Only the camera asks for this, because the wheel zooms while the hammer repairs.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.InRepairMode))]
    internal static class DoNotZoomWithHammerMenuPatch
    {
        private static void Postfix(Player __instance, ref bool __result)
        {
            __result = __result && !BuildingToolsPlugin.Instance.IsUsingWheel(__instance);
        }
    }

    [HarmonyPatch(typeof(Player), "Repair")]
    internal static class UseHammerMenuInsteadOfRepairingPatch
    {
        private static bool Prefix(Player __instance) => !BuildingToolsPlugin.Instance.Precise.TryClick(__instance) && !BuildingToolsPlugin.Instance.Hammer.TryClick(__instance);
    }

    [HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
    internal static class DelayCrouchingPatch
    {
        private static void Prefix(Player __instance, ref bool crouch)
        {
            BuildingToolsPlugin plugin = BuildingToolsPlugin.Instance;
            if (__instance == Player.m_localPlayer)
            {
                crouch = plugin.Crouching.Filter(crouch, plugin.CanUseControlWithWheel(__instance));
            }
        }
    }

    /// <summary>The checks for other pieces, players and animals in the way. Wards and the rules of each piece still count.</summary>
    [HarmonyPatch]
    internal static class DisableCollisionChecksPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { "TestGhostClipping", "CheckPlacementGhostVSPlayers" }.Select(method => AccessTools.Method(typeof(Player), method));
        }

        private static void Postfix(ref bool __result) => __result = __result && !BuildingToolsPlugin.Instance.IsIgnoringCollisions.Value;
    }

    [HarmonyPatch(typeof(Menu), nameof(Menu.Show))]
    internal static class ExitDrawModeInsteadOfOpeningMenuPatch
    {
        private static bool Prefix()
        {
            BuildingToolsPlugin plugin = BuildingToolsPlugin.Instance;
            return !plugin.Filling.IsUsingEscape && !plugin.Hammer.IsUsingEscape && !plugin.Precise.IsUsingEscape;
        }
    }
}
