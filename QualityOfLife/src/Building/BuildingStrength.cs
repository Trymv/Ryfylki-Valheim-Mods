using System;
using HarmonyLib;

namespace RyfylkiQualityOfLife.Building
{
    /// <summary>
    /// Makes buildings reach higher and further out before they fall. The game takes away a part of the support for every metre, and this
    /// makes that part smaller. The largest and smallest support stay as they are, so materials still fit together as in the game.
    /// </summary>
    internal static class BuildingStrength
    {
        private static readonly float[] s_strengths = MakeNormalStrengths();
        private static readonly Action<WearNTear> s_forgetSupport = AccessTools.MethodDelegate<Action<WearNTear>>(AccessTools.Method(typeof(WearNTear), "ClearCachedSupport"));
        private static ZNet s_world;

        /// <summary>Must be called in every frame, also on a server without a player.</summary>
        public static void Update()
        {
            bool isNewWorld = !ReferenceEquals(s_world, ZNet.instance);
            s_world = ZNet.instance;
            bool isOnOtherServer = s_world != null && !s_world.IsServer();

            // A wrong pull on a slider must not bring a house down, so weaker materials wait until the world is loaded again.
            bool canBeWeaker = isNewWorld || s_world == null || isOnOtherServer;
            if (TakeOverSettings(canBeWeaker) && s_world != null)
            {
                WearNTear.GetAllInstances().ForEach(s_forgetSupport);
            }
        }

        private static float[] MakeNormalStrengths()
        {
            float[] strengths = new float[Enum.GetValues(typeof(WearNTear.MaterialType)).Length];
            for (int i = 0; i < strengths.Length; i++)
            {
                strengths[i] = 1f;
            }

            return strengths;
        }

        /// <summary>Tells whether anything was changed.</summary>
        private static bool TakeOverSettings(bool canBeWeaker)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            bool isChanged = false;
            foreach (BuildingMaterial material in options.BuildingMaterials)
            {
                float chosen = options.StrongerBuildings.Value ? 1f + material.Increase.Value : 1f;
                float current = s_strengths[(int)material.Type];
                if (chosen > current || (canBeWeaker && chosen < current))
                {
                    s_strengths[(int)material.Type] = chosen;
                    isChanged = true;
                }
            }

            return isChanged;
        }

        [HarmonyPatch(typeof(WearNTear), "GetMaterialProperties")]
        internal static class LossPatch
        {
            private static void Postfix(WearNTear __instance, ref float horizontalLoss, ref float verticalLoss)
            {
                int material = (int)__instance.m_materialType;
                if (material >= 0 && material < s_strengths.Length)
                {
                    horizontalLoss /= s_strengths[material];
                    verticalLoss /= s_strengths[material];
                }
            }
        }
    }
}
