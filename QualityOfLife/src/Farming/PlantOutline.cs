using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiQualityOfLife.Farming
{
    /// <summary>A line on the ground around the field that would be planted, also where nothing can grow.</summary>
    internal static class PlantOutline
    {
        private const float Width = 0.07f;
        private const float HeightAboveGround = 0.12f;
        private const float DistanceBetweenPoints = 0.5f;
        private static readonly Color s_color = new Color(1f, 0.6f, 0.15f, 0.95f);
        private static LineRenderer s_line;

        public static void Show(Vector3[] corners)
        {
            if (!QualityOfLifePlugin.Options.PlantOutline.Value)
            {
                Hide();
                return;
            }

            if (s_line == null)
            {
                s_line = Make();
            }

            Vector3[] points = FollowGround(corners);
            s_line.positionCount = points.Length;
            s_line.SetPositions(points);
            s_line.gameObject.SetActive(true);
        }

        public static void Hide()
        {
            if (s_line != null)
            {
                s_line.gameObject.SetActive(false);
            }
        }

        private static LineRenderer Make()
        {
            LineRenderer line = new GameObject("RyfylkiPlantOutline").AddComponent<LineRenderer>();
            line.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            line.useWorldSpace = true;
            line.loop = true;
            line.widthMultiplier = Width;
            line.startColor = s_color;
            line.endColor = s_color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static Vector3[] FollowGround(Vector3[] corners)
        {
            List<Vector3> points = new List<Vector3>();
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 from = corners[i];
                Vector3 to = corners[(i + 1) % corners.Length];
                int parts = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / DistanceBetweenPoints));
                for (int part = 0; part < parts; part++)
                {
                    Vector3 point = Vector3.Lerp(from, to, (float)part / parts);
                    point.y = (Heightmap.GetHeight(point, out float height) ? height : point.y) + HeightAboveGround;
                    points.Add(point);
                }
            }

            return points.ToArray();
        }
    }
}
