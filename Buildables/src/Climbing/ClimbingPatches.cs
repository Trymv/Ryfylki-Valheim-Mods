using HarmonyLib;
using RyfylkiBuildables.Pieces;
using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    [HarmonyPatch(typeof(Character), "UpdateMotion")]
    internal static class ClimbInsteadOfWalkingPatch
    {
        private static bool Prefix(Character __instance, float dt)
        {
            if (TrapdoorPass.IsPassingBy(__instance))
            {
                TrapdoorPass.Move((Player)__instance, dt);
                return false;
            }

            if (!Climber.IsClimber(__instance))
            {
                return true;
            }

            Climber.Move((Player)__instance, dt);
            return false;
        }
    }

    /// <summary>Stops dodging, crouching and other things that need the feet on the ground.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.IsAttached))]
    internal static class AttachedToLadderPatch
    {
        private static void Postfix(Player __instance, ref bool __result) => __result = __result || Climber.IsClimber(__instance) || TrapdoorPass.IsPassingBy(__instance);
    }

    [HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
    internal static class ClimbingControlsPatch
    {
        private static void Prefix(Player __instance, ref Vector3 movedir, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block, ref bool blockHold, ref bool jump, ref bool crouch, ref bool run, ref bool autoRun, ref bool dodge)
        {
            if (__instance == Player.m_localPlayer && TrapdoorPass.CanPassHovered(__instance))
            {
                // The key for going through a trapdoor is normally also the one for crouching.
                crouch = false;
            }

            if (!Climber.IsClimber(__instance) && !TrapdoorPass.IsPassingBy(__instance))
            {
                return;
            }

            Climber.SetControls(movedir.z, run, jump);
            movedir = Vector3.zero;
            attack = attackHold = secondaryAttack = secondaryAttackHold = block = blockHold = false;
            jump = crouch = run = autoRun = dodge = false;
        }
    }

    /// <summary>
    /// On a ladder only doors can be used, so that E steps off everywhere else. With the hammer in hand the game uses nothing
    /// at all, but scaffoldings are built and climbed at the same time.
    /// </summary>
    [HarmonyPatch(typeof(Player), "UpdateHover")]
    internal static class LadderHoverPatch
    {
        private const float DoorReach = 3.5f;

        private static void Postfix(Player __instance)
        {
            if (__instance != Player.m_localPlayer || __instance.IsDead())
            {
                return;
            }

            if (Climber.IsClimbing)
            {
                GameAccess.Hovering(__instance) = FindDoor(__instance);
                StepOffWithUseKey(__instance);
            }
            else if (__instance.InPlaceMode())
            {
                GameAccess.FindHoverObject(__instance, out GameObject hover, out Character _);
                GameAccess.Hovering(__instance) = IsUsableWhileBuilding(hover) ? hover : null;
            }
        }

        private static bool IsUsableWhileBuilding(GameObject thing)
        {
            return thing != null && (thing.GetComponent<ClimbableLadder>() != null || (TrapdoorPass.IsKeyHeld && thing.GetComponentInParent<TrapdoorLid>() != null));
        }

        private static void StepOffWithUseKey(Player player)
        {
            bool isPressed = ZInput.GetButtonDown("Use") || ZInput.GetButtonDown("JoyUse");
            if (isPressed && GameAccess.Hovering(player) == null && !Hud.InRadial() && GameAccess.CanTakeInput(player))
            {
                Climber.StepOff(player);
            }
        }

        /// <summary>The camera is behind the player and may see the ladder or a floor first, so the eyes of the player count too.</summary>
        private static GameObject FindDoor(Player player)
        {
            GameAccess.FindHoverObject(player, out GameObject hover, out Character _);
            if (IsDoor(hover))
            {
                return hover;
            }

            bool isHit = Physics.Raycast(player.m_eye.position, player.GetLookDir(), out RaycastHit hit, DoorReach, ClimbSpace.SolidLayers, QueryTriggerInteraction.Ignore);
            return isHit && IsDoor(hit.collider.gameObject) ? hit.collider.gameObject : null;
        }

        private static bool IsDoor(GameObject thing) => thing != null && thing.GetComponentInParent<Door>() != null;
    }

    /// <summary>E also chooses snap points while building. Using a ladder must not do both.</summary>
    [HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButtonDown), typeof(string))]
    internal static class SnapKeyPatch
    {
        /// <summary>Last, because Jotunn reads the button again and would bring back what is hidden here.</summary>
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string name, ref bool __result)
        {
            if (__result && name == "TabRight" && IsUsedForLadder())
            {
                __result = false;
            }
        }

        private static bool IsUsedForLadder()
        {
            Player player = Player.m_localPlayer;
            return Climber.IsClimbing || Climber.LastUseFrame == Time.frameCount || (player != null && player.InPlaceMode() && GameAccess.Hovering(player) != null);
        }
    }

    /// <summary>Every player gets the pose, so others can be seen climbing.</summary>
    [HarmonyPatch(typeof(Player), "Awake")]
    internal static class AddPosePatch
    {
        private static void Postfix(Player __instance) => __instance.gameObject.AddComponent<ClimbingPose>();
    }
}
