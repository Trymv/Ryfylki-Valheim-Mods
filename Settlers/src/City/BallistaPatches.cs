using HarmonyLib;
using RyfylkiSettlers.People;

namespace RyfylkiSettlers.City
{
    /// <summary>With the research, the ballistas of a town know their own people.</summary>
    internal static class BallistaDefence
    {
        public const string Title = "Ballista Defence";

        /// <summary>In metres outside the town. A bolt flies further than the ballista aims.</summary>
        private const float FarthestBolt = 60f;

        /// <summary>Whether a ballista that knows its people looks for a target now.</summary>
        public static bool IsAiming { get; set; }

        public static bool IsKnownBy(Turret ballista) => DefensiveMeasures.TownAround(ballista.transform.position)?.Record.HasBallistaDefence == true;

        /// <summary>Players, settlers and the animals of the town.</summary>
        public static bool IsFriend(Character character) => character.IsPlayer() || character is SettlerBody || character.IsTamed();

        public static bool IsFriendlyBolt(Character character, HitData hit)
        {
            return hit.m_hitType == HitData.HitType.Turret && IsFriend(character) && Cities.At(character.transform.position, FarthestBolt)?.Record.HasBallistaDefence == true;
        }
    }

    [HarmonyPatch(typeof(Turret), "UpdateTarget")]
    internal static class BallistaAimPatch
    {
        private static void Prefix(Turret __instance) => BallistaDefence.IsAiming = BallistaDefence.IsKnownBy(__instance);

        private static void Finalizer() => BallistaDefence.IsAiming = false;
    }

    /// <summary>The game asks this for everybody who could be the next target.</summary>
    [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.CanSenseTarget), typeof(UnityEngine.Transform), typeof(UnityEngine.Vector3), typeof(float), typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(Character), typeof(bool), typeof(bool))]
    internal static class BallistaTargetPatch
    {
        private static bool Prefix(Character target, ref bool __result)
        {
            bool isSpared = BallistaDefence.IsAiming && BallistaDefence.IsFriend(target);
            __result &= !isSpared;
            return !isSpared;
        }
    }

    /// <summary>Somebody who walks in the way of a bolt is not hurt either.</summary>
    [HarmonyPatch(typeof(Character), "RPC_Damage")]
    internal static class BallistaBoltPatch
    {
        private static bool Prefix(Character __instance, HitData hit) => !BallistaDefence.IsFriendlyBolt(__instance, hit);
    }
}
