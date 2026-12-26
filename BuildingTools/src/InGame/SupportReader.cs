using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Reads from the game how much pieces can carry.</summary>
    internal static class SupportReader
    {
        private static readonly MethodInfo ReadProperties = AccessTools.Method(typeof(WearNTear), "GetMaterialProperties");

        private static readonly Dictionary<WearNTear.MaterialType, SupportMaterial> Materials =
            new Dictionary<WearNTear.MaterialType, SupportMaterial>();

        /// <summary>Null for pieces that never fall down.</summary>
        public static SupportMaterial? MaterialOf(Piece piece)
        {
            WearNTear wear = piece.GetComponent<WearNTear>();
            // Despite its name, this is true for the pieces that need support.
            return wear == null || !wear.m_noSupportWear ? (SupportMaterial?)null : MaterialOf(wear);
        }

        private static SupportMaterial MaterialOf(WearNTear wear)
        {
            if (!Materials.TryGetValue(wear.m_materialType, out SupportMaterial material))
            {
                object[] values = new object[4];
                ReadProperties.Invoke(wear, values);
                material = new SupportMaterial((float)values[0], (float)values[1], (float)values[2], (float)values[3]);
                Materials.Add(wear.m_materialType, material);
            }

            return material;
        }

        /// <summary>The support that a built piece has now.</summary>
        public static float SupportOf(Piece standing)
        {
            // Pieces that never fall do not save any support. They carry as much as their material can.
            WearNTear wear = standing.GetComponent<WearNTear>();
            return wear == null ? 0f : SupportOf(wear);
        }

        public static float SupportOf(WearNTear standing)
        {
            float full = MaterialOf(standing).Max;
            return standing.GetComponent<ZNetView>()?.GetZDO()?.GetFloat(ZDOVars.s_support, full) ?? full;
        }

        /// <summary>1 for a piece on the ground, and 0 for one that is about to fall.</summary>
        public static float StrengthOf(Piece standing)
        {
            SupportMaterial? material = MaterialOf(standing);
            return material.HasValue
                ? Mathf.InverseLerp(material.Value.Min, material.Value.Max, SupportOf(standing))
                : 1f;
        }
    }
}
