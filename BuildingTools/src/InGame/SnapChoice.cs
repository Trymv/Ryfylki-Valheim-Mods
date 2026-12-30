using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>The snap point that the player has chosen with the same keys as in the game. Off from the start.</summary>
    internal sealed class SnapChoice
    {
        private const string PreviousButton = "TabLeft";
        private const string NextButton = "TabRight";
        private const float LongestSnap = 1.2f;
        private const int Off = -1;

        private int _index = Off;

        /// <summary>Null when snapping is off.</summary>
        public int? Index => _index == Off ? (int?)null : _index;

        public void Reset() => _index = Off;

        public void ChooseFirst() => _index = 0;

        /// <summary>Returns true when another point was chosen.</summary>
        public bool ReadKeys(int count, bool canBeOff = true)
        {
            int steps = (ZInput.GetButtonDown(NextButton) ? 1 : 0) - (ZInput.GetButtonDown(PreviousButton) ? 1 : 0);
            if (steps == 0 || count == 0)
            {
                return false;
            }

            _index = canBeOff
                ? (int)Mathf.Repeat(_index + 1 + steps, count + 1) - 1
                : (int)Mathf.Repeat(_index + steps, count);
            return true;
        }

        /// <summary>The closest snap point of what is built already, or null.</summary>
        public static Vector3? ClosestTo(Vector3 point)
        {
            List<Transform> snapPoints = new List<Transform>();
            Piece.GetSnapPoints(point, LongestSnap, snapPoints, new List<Piece>());
            return snapPoints.Select(snapPoint => snapPoint.position)
                .Where(position => Vector3.Distance(position, point) < LongestSnap)
                .OrderBy(position => Vector3.Distance(position, point))
                .Select(position => (Vector3?)position)
                .FirstOrDefault();
        }

        /// <summary>
        /// The keys for snap points also turn the held piece's own snap points, open doors and start running. This
        /// tells which of those must not happen now.
        /// </summary>
        public static bool IsTakenFromGame(string buttonName)
        {
            BuildingToolsPlugin plugin = BuildingToolsPlugin.Instance;
            if (plugin == null || plugin.Hammer == null || !(plugin.Filling.IsUsingSnapKeys || plugin.Hammer.IsUsingSnapKeys))
            {
                return false;
            }

            return (buttonName == "Use" && ZInput.GetButton(NextButton)) || (buttonName == "AutoRun" && ZInput.GetButton(PreviousButton));
        }
    }

    [HarmonyPatch]
    internal static class KeepKeysFromGamePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { nameof(ZInput.GetButton), nameof(ZInput.GetButtonDown) }
                .Select(name => AccessTools.Method(typeof(ZInput), name, new[] { typeof(string) }));
        }

        // Jotunn reads the buttons again in its own patch and forgets what other mods decided, so this one must run after it.
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string name, ref bool __result) => __result = __result && !SnapChoice.IsTakenFromGame(name)
            && BuildingToolsPlugin.Instance?.Hammer?.IsTakenFromGame(name) != true
            && BuildingToolsPlugin.Instance?.Filling?.IsTakenFromGame(name) != true
            && BuildingToolsPlugin.Instance?.Picker?.IsTakenFromGame(name) != true;
    }

    /// <summary>While a room is drawn, the snap keys choose a corner of the room and not of the held wall.</summary>
    [HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
    internal static class KeepSnapPointOfHeldPiecePatch
    {
        private static readonly AccessTools.FieldRef<Player, int> SnapPointField = AccessTools.FieldRefAccess<Player, int>("m_manualSnapPoint");

        private static void Prefix(Player __instance, out int __state) => __state = SnapPointField(__instance);

        private static void Postfix(Player __instance, int __state)
        {
            if (__instance == Player.m_localPlayer && BuildingToolsPlugin.Instance.Filling.IsUsingSnapKeys)
            {
                SnapPointField(__instance) = __state;
            }
        }
    }

    /// <summary>The game would tell about the snap point of the held wall, which does not change.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.Message))]
    internal static class HideSnapMessagePatch
    {
        private const string SnapMessage = "$msg_snapping ";

        private static bool Prefix(Player __instance, string msg)
        {
            return msg == null || __instance != Player.m_localPlayer || !msg.StartsWith(SnapMessage, System.StringComparison.Ordinal)
                || !BuildingToolsPlugin.Instance.Filling.IsUsingSnapKeys;
        }
    }
}
