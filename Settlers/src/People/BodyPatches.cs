using HarmonyLib;
using RyfylkiSettlers.Raids;
using RyfylkiSettlers.Thralls;

namespace RyfylkiSettlers.People
{
    [HarmonyPatch(typeof(Character), "UpdateMotion")]
    internal static class StayInPlacePatch
    {
        private static bool Prefix(Character __instance)
        {
            if (!(__instance is SettlerBody settler) || !settler.IsHeldInPlace)
            {
                return true;
            }

            settler.StayInPlace();
            return false;
        }
    }

    [HarmonyPatch(typeof(Character), "RPC_Damage")]
    internal static class SettlerDamagePatch
    {
        private static void Prefix(Character __instance, HitData hit)
        {
            if (__instance is SettlerBody settler)
            {
                // In the game, armour only counts for players.
                DamageLog.ApplyArmor(settler, hit);
                if (Footing.IsHigh(settler.transform.position))
                {
                    // Otherwise a fireball throws the guards off their tower.
                    hit.m_pushForce = 0f;
                }
            }
            else if (hit.GetAttacker() is SettlerBody attacker)
            {
                hit.ApplyModifier(SettlersPlugin.Options.Damage.Value * attacker.DamageFactor * CallToArms.DamageFactorOf(attacker));
            }
        }

        private static void Postfix(Character __instance, HitData hit)
        {
            Character attacker = hit.GetAttacker();
            if (__instance is SettlerBody victim)
            {
                if (attacker != null && !attacker.IsPlayer() && attacker != victim)
                {
                    Attackers.Remember(victim, attacker);
                }
            }
            else if (attacker is SettlerBody settler)
            {
                // What a thrall kills outside belongs to the player there.
                if (Companions.Find(settler.SettlerId) == null)
                {
                    Kills.RememberHit(settler, __instance);
                }
            }
            else if (__instance == Player.m_localPlayer)
            {
                LeaderFights.Remember(attacker);
            }
            else if (attacker != null && attacker.IsPlayer() && __instance.GetHealth() <= 0f)
            {
                Kills.Forget(__instance);
            }
        }
    }
}
