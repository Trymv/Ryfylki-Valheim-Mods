using HarmonyLib;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>With the portal map the names do not have to match, so "connected" and "unconnected" mean nothing.</summary>
    [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.GetHoverText))]
    internal static class PortalText
    {
        private static readonly string[] s_states = { "$piece_portal_connected", "$piece_portal_unconnected" };

        private static void Postfix(ref string __result)
        {
            if (!QualityOfLifePlugin.Options.PortalMap.Value || Game.m_noMap)
            {
                return;
            }

            foreach (string state in s_states)
            {
                __result = __result.Replace($" [{Localization.instance.Localize(state)}]", string.Empty);
            }
        }
    }
}
