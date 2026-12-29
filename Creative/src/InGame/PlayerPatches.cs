using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>
    /// The game moves the speed halfway to the wanted speed in every step, which feels like gliding. The wanted speed is
    /// found again from the speeds before and after, and used at once.
    /// </summary>
    [HarmonyPatch(typeof(Character), "UpdateDebugFly")]
    internal static class StopFlyingAtOncePatch
    {
        private const float StandingStill = 0.01f;

        private static void Prefix(Character __instance, out Vector3 __state) => __state = GameAccess.Velocity(__instance);

        private static void Postfix(Character __instance, Vector3 __state)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            if (!plugin.Cheats.Has(__instance, plugin.Options.IsFlying))
            {
                return;
            }

            Vector3 wanted = (2f * GameAccess.Velocity(__instance)) - __state;
            wanted = wanted.magnitude < StandingStill ? Vector3.zero : wanted;
            GameAccess.Velocity(__instance) = wanted;
            GameAccess.Body(__instance).linearVelocity = wanted;
        }
    }

    /// <summary>
    /// The game does not update the animation while flying, so whatever the player did when taking off, such as walking or
    /// swimming, would go on in the air.
    /// </summary>
    [HarmonyPatch(typeof(Character), "UpdateDebugFly")]
    internal static class StandStillWhileFlyingPatch
    {
        private static readonly int[] s_speeds = Hashes("forward_speed", "sideway_speed", "turn_speed");
        private static readonly int[] s_movements = Hashes("inWater", "falling", "encumbered", "slipping", "skating", "skategliding");
        private static readonly int s_isOnGround = ZSyncAnimation.GetHash("onGround");

        private static void Postfix(Character __instance)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            if (plugin.Cheats.Has(__instance, plugin.Options.IsFlying))
            {
                ShowStanding(__instance.GetZAnim());
            }
        }

        private static int[] Hashes(params string[] names) => names.Select(ZSyncAnimation.GetHash).ToArray();

        private static void ShowStanding(ZSyncAnimation animation)
        {
            foreach (int speed in s_speeds)
            {
                animation.SetFloat(speed, 0f);
            }

            foreach (int movement in s_movements)
            {
                animation.SetBool(movement, false);
            }

            animation.SetBool(s_isOnGround, true);
        }
    }

    /// <summary>
    /// The keys that fly up and down also jump and crouch, because the game thinks that a flying player stands on the ground.
    /// Flying reads the keys itself. Jumping still works for leaving a seat, a ship or an animal. It runs last, because Building Tools changes
    /// the crouch key as well.
    /// </summary>
    [HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
    internal static class DoNotJumpOrCrouchWhileFlyingPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(Player __instance, ref bool jump, ref bool crouch)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            if (plugin.Cheats.Has(__instance, plugin.Options.IsFlying))
            {
                jump = jump && __instance.IsAttached();
                crouch = false;
                GameAccess.IsCrouchSwitchedOn(__instance) = false;
            }
        }
    }

    /// <summary>The camera would zoom while the player scrolls in the settings.</summary>
    [HarmonyPatch(typeof(ZInput), "Internal_GetMouseScrollWheel")]
    internal static class KeepWheelFromGamePatch
    {
        private static void Postfix(ref float __result) => __result = CreativePlugin.Instance.Settings.IsBlockingInput ? 0f : __result;
    }

    [HarmonyPatch]
    internal static class UseNoStaminaPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { nameof(Player.UseStamina), nameof(Player.UseEitr) }.Select(method => AccessTools.Method(typeof(Player), method));
        }

        private static bool Prefix(Player __instance)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            return !plugin.Cheats.Has(__instance, plugin.Options.HasUnlimitedStamina);
        }
    }

    [HarmonyPatch]
    internal static class AlwaysHaveStaminaPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { nameof(Player.HaveStamina), nameof(Player.HaveEitr) }.Select(method => AccessTools.Method(typeof(Player), method));
        }

        private static void Postfix(Player __instance, ref bool __result)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            __result = __result || plugin.Cheats.Has(__instance, plugin.Options.HasUnlimitedStamina);
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.GetMaxCarryWeight))]
    internal static class CarryAnyWeightPatch
    {
        private const float AnyWeight = 99999f;

        private static void Postfix(Player __instance, ref float __result)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            __result = plugin.Cheats.Has(__instance, plugin.Options.HasNoWeightLimit) ? AnyWeight : __result;
        }
    }

    /// <summary>The game only asks whether building is free before it builds, and still takes the materials that the player carries.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
    internal static class KeepMaterialsPatch
    {
        private static bool Prefix(Player __instance)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            return !plugin.Cheats.Has(__instance, plugin.Options.HasFreeBuilding);
        }
    }

    /// <summary>Tells <see cref="KeepSkillsPatch"/> that skills are lost because of a death, and not for another reason.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
    internal static class DyingPlayerPatch
    {
        internal static bool KeepsSkills { get; private set; }

        private static void Prefix(Player __instance)
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            KeepsSkills = plugin.Cheats.Has(__instance, plugin.Options.KeepsSkills);
        }

        /// <summary>A finalizer also runs after an error.</summary>
        private static void Finalizer() => KeepsSkills = false;
    }

    /// <summary>A death lowers all skills, or removes them in worlds with that rule.</summary>
    [HarmonyPatch]
    internal static class KeepSkillsPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { nameof(Skills.LowerAllSkills), nameof(Skills.Clear) }.Select(method => AccessTools.Method(typeof(Skills), method));
        }

        private static bool Prefix() => !DyingPlayerPatch.KeepsSkills;
    }

    /// <summary>The network is ready for own messages at this point, both on servers and for players.</summary>
    [HarmonyPatch(typeof(Game), "Start")]
    internal static class StartWorldPatch
    {
        private static void Postfix()
        {
            CreativePlugin plugin = CreativePlugin.Instance;
            plugin.World.OnWorldStarted();
            plugin.Cheats.OnWorldStarted();
            plugin.Teleporter.Forget();
        }
    }

    /// <summary>
    /// The game ignores the player's keys while its own text window is open, so the settings and the search field
    /// pretend to be one.
    /// </summary>
    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    internal static class BlockInputWhileTypingPatch
    {
        private static void Postfix(ref bool __result)
        {
            __result = __result || CreativePlugin.Instance.Settings.IsBlockingInput || CreativePlugin.Instance.Menu.IsTyping;
        }
    }

    /// <summary>The letters E and I would close the inventory while the player writes in the search field.</summary>
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
    internal static class KeepInventoryOpenWhileTypingPatch
    {
        private static bool Prefix()
        {
            Player player = Player.m_localPlayer;
            bool canStayOpen = player != null && !player.IsDead() && !player.InCutscene() && !player.IsTeleporting();
            return !canStayOpen || !CreativePlugin.Instance.Menu.IsTyping;
        }
    }

    [HarmonyPatch(typeof(Minimap), "RemovePinUnderPointer")]
    internal static class OpenMapMenuPatch
    {
        private static bool Prefix() => !CreativePlugin.Instance.MapMenu.TryOpen();
    }

    /// <summary>A click in the menu on the map also reaches the map below it.</summary>
    [HarmonyPatch]
    internal static class DoNotClickThroughMapMenuPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { "OnMapLeftClick", "OnMapDblClick" }.Select(method => AccessTools.Method(typeof(Minimap), method));
        }

        private static bool Prefix() => !CreativePlugin.Instance.MapMenu.IsBlockingClicks;
    }
}
