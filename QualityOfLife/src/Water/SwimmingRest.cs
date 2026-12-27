using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>
    /// A swimmer who lies still gets stamina back, later and slower than on land. The game gives none at all in the water.
    /// Swimming uses stamina, and that starts the waiting time again.
    /// </summary>
    [HarmonyPatch(typeof(Player), "UpdateStats", typeof(float))]
    internal static class SwimmingRest
    {
        private const float StillSpeed = 0.5f;

        private static void Postfix(Player __instance, float dt, ref float ___m_stamina, float ___m_staminaRegenTimer)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            float extraDelay = options.SwimmingRestDelay.Value - __instance.m_staminaRegenDelay;
            if (__instance != Player.m_localPlayer || !options.SwimmingRest.Value || !IsResting(__instance) || ___m_staminaRegenTimer > -extraDelay)
            {
                return;
            }

            float most = __instance.GetMaxStamina();
            if (___m_stamina < most)
            {
                ___m_stamina = Mathf.Min(most, ___m_stamina + (NormalSpeed(__instance, ___m_stamina / most) * options.SwimmingRestSpeed.Value * dt));
            }
        }

        private static bool IsResting(Player player)
        {
            // Rising and sinking in a dive uses no stamina, but it is not lying still either.
            bool isStill = !Diving.IsActive || Mathf.Abs(GameAccess.Body(player).linearVelocity.y) < StillSpeed;
            return isStill && player.IsSwimming() && !player.IsOnGround() && !player.IsTeleporting() && !player.InAttack() && !player.InDodge() && !player.IsEncumbered();
        }

        /// <summary>The same formula as in the game: the less stamina is left, the faster it comes back.</summary>
        private static float NormalSpeed(Player player, float shareLeft)
        {
            float speed = player.m_staminaRegen * (1f + ((1f - shareLeft) * player.m_staminaRegenTimeMultiplier));
            float factor = player.IsBlocking() ? 0.8f : 1f;
            player.GetSEMan().ModifyStaminaRegen(ref factor);
            return speed * factor * Game.m_staminaRegenRate;
        }
    }
}
