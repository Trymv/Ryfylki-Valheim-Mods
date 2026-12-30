using UnityEngine;
using UnityEngine.Rendering;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Materials for marks in the world that take their colour from the mesh or line.</summary>
    internal static class SeeThrough
    {
        private const int QueueAfterEverything = 4000;

        private static Material s_normal;
        private static Material s_throughWalls;

        /// <summary>Hidden by whatever is in front of it.</summary>
        public static Material Normal => s_normal = s_normal != null ? s_normal : new Material(Shader.Find("Sprites/Default"));

        /// <summary>Also seen through walls and the ground.</summary>
        public static Material ThroughWalls => s_throughWalls = s_throughWalls != null ? s_throughWalls : MakeThroughWalls();

        private static Material MakeThroughWalls()
        {
            // Unity's own shader for simple lines, and the only one here that can ignore what is in front.
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            Material material = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { color = Color.white, renderQueue = QueueAfterEverything };
            material.SetInt("_ZTest", (int)CompareFunction.Always);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Cull", (int)CullMode.Off);
            return material;
        }
    }
}
