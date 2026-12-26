using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// How far the ground can be moved from its original height. The game has 8 m written directly in its code, so
    /// the number is replaced there.
    /// </summary>
    internal static class TerrainLimit
    {
        public const float NormalLimit = 8f;

        // The game stops giving stone a bit before the ground is as deep as it can be.
        private const float DistanceToDeepest = 0.05f;

        // Making all the ground again is slow, so it waits until the slider in the settings stops.
        private const float SecondsBeforeRefresh = 0.5f;

        // Fields and not properties, because the game's own code reads them for every point of the ground.
        private static float _highest = NormalLimit;
        private static float _lowest = -NormalLimit;
        private static float _deepest = NormalLimit - DistanceToDeepest;

        private static float _refreshTime = float.PositiveInfinity;

        public static float Largest => _highest;

        public static void Set(float limit)
        {
            _highest = limit;
            _lowest = -limit;
            _deepest = limit - DistanceToDeepest;

            _refreshTime = Time.unscaledTime + SecondsBeforeRefresh;
        }

        /// <summary>The saved changes can be larger than the old limit showed, so the ground is made again.</summary>
        public static void RefreshWhenSettled()
        {
            if (Time.unscaledTime < _refreshTime)
            {
                return;
            }

            _refreshTime = float.PositiveInfinity;
            foreach (Heightmap heightmap in Heightmap.GetAllHeightmaps().Where(heightmap => heightmap != null && !heightmap.IsDistantLod))
            {
                heightmap.Poke(1);
            }
        }

        /// <summary>
        /// Ground that was dug with a higher limit is still saved as deeper than it is shown. The next change here must
        /// start from what is shown, or nothing seems to happen.
        /// </summary>
        [HarmonyPatch]
        internal static class StartFromVisibleGroundPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(TerrainComp), "LevelTerrain");
                yield return AccessTools.Method(typeof(TerrainComp), "RaiseTerrain");
            }

            private static void Prefix(Vector3 worldPos, float radius, Heightmap ___m_hmap, float[] ___m_levelDelta, float[] ___m_smoothDelta)
            {
                ___m_hmap.WorldToVertex(worldPos, out int middleX, out int middleY);
                int reach = Mathf.CeilToInt(radius / ___m_hmap.m_scale);
                int pointsPerSide = ___m_hmap.m_width + 1;
                for (int y = Mathf.Max(0, middleY - reach); y <= Mathf.Min(pointsPerSide - 1, middleY + reach); y++)
                {
                    for (int x = Mathf.Max(0, middleX - reach); x <= Mathf.Min(pointsPerSide - 1, middleX + reach); x++)
                    {
                        int index = (y * pointsPerSide) + x;
                        float smooth = ___m_smoothDelta[index];
                        ___m_levelDelta[index] = Mathf.Clamp(___m_levelDelta[index] + smooth, _lowest, _highest) - smooth;
                    }
                }
            }
        }

        [HarmonyPatch]
        internal static class ReplaceNumbersPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(TerrainComp), "ApplyToHeightmap");
                yield return AccessTools.Method(typeof(TerrainComp), "LevelTerrain");
                yield return AccessTools.Method(typeof(TerrainComp), "RaiseTerrain");
                yield return AccessTools.Method(typeof(Heightmap), "AtMaxWorldLevelDepth");
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
            {
                List<CodeInstruction> code = instructions.ToList();
                int count = 0;
                foreach (CodeInstruction instruction in code.Where(instruction => instruction.opcode == OpCodes.Ldc_R4))
                {
                    string field = FieldFor((float)instruction.operand);
                    if (field != null)
                    {
                        instruction.opcode = OpCodes.Ldsfld;
                        instruction.operand = AccessTools.Field(typeof(TerrainLimit), field);
                        count++;
                    }
                }

                if (count == 0)
                {
                    BuildingToolsPlugin.Log.LogWarning($"{original.Name} has changed in this version of the game, so the ground may stop at {NormalLimit} m.");
                }

                return code;
            }

            private static string FieldFor(float number)
            {
                if (Mathf.Approximately(number, NormalLimit))
                {
                    return nameof(_highest);
                }

                if (Mathf.Approximately(number, -NormalLimit))
                {
                    return nameof(_lowest);
                }

                return Mathf.Approximately(number, NormalLimit - DistanceToDeepest) ? nameof(_deepest) : null;
            }
        }
    }
}
