using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace RyfylkiCreative.InGame
{
    /// <summary>
    /// Players that are ignored, and monsters that never attack. Both are saved in the shared data of the object, because
    /// a monster is often controlled by the PC of another player.
    /// </summary>
    internal static class MonsterPeace
    {
        public static readonly int IgnoredPlayerKey = "RyfylkiCreative_Ignored".GetStableHashCode();
        public static readonly int PeacefulMonsterKey = "RyfylkiCreative_Peaceful".GetStableHashCode();

        public static bool IsPeaceful(BaseAI monster)
        {
            ZDO savedData = GameAccess.SavedData(monster);
            return savedData != null && savedData.GetBool(PeacefulMonsterKey);
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.InGhostMode))]
    internal static class IgnoreOtherPlayersPatch
    {
        private static void Postfix(Player __instance, ref bool __result)
        {
            if (!__result && __instance != Player.m_localPlayer)
            {
                ZDO savedData = GameAccess.SavedData(__instance);
                __result = savedData != null && savedData.GetBool(MonsterPeace.IgnoredPlayerKey);
            }
        }
    }

    /// <summary>The game only checks for ignored players when a monster looks for a new target.</summary>
    [HarmonyPatch(typeof(MonsterAI), "UpdateTarget")]
    internal static class ForgetTargetPatch
    {
        private static void Prefix(MonsterAI __instance)
        {
            bool isPeaceful = MonsterPeace.IsPeaceful(__instance);
            if (isPeaceful || (GameAccess.TargetCreature(__instance) is Player player && player.InGhostMode()))
            {
                GameAccess.TargetCreature(__instance) = null;
            }

            if (isPeaceful)
            {
                GameAccess.TargetBuilding(__instance) = null;
            }
        }
    }

    [HarmonyPatch(typeof(BaseAI), "FindEnemy")]
    internal static class PeacefulMonstersFindNoEnemyPatch
    {
        private static void Postfix(BaseAI __instance, ref Character __result)
        {
            __result = __result != null && MonsterPeace.IsPeaceful(__instance) ? null : __result;
        }
    }

    [HarmonyPatch]
    internal static class PeacefulMonstersFindNoBuildingPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { "FindClosestStaticPriorityTarget", "FindRandomStaticTarget" }.Select(method => AccessTools.Method(typeof(BaseAI), method));
        }

        private static void Postfix(BaseAI __instance, ref StaticTarget __result)
        {
            __result = __result != null && MonsterPeace.IsPeaceful(__instance) ? null : __result;
        }
    }
}
