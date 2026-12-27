using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>The day and the time, above the small map.</summary>
    internal static class WorldClock
    {
        private const int MinutesPerDay = 24 * 60;
        private const float Width = 220f;
        private const float Height = 24f;
        private const float Margin = 20f;
        private const float TopWithoutMap = 20f;
        private static readonly Vector3[] s_corners = new Vector3[4];

        public static void Draw()
        {
            if (!QualityOfLifePlugin.Options.Clock.Value || EnvMan.instance == null || Hud.IsUserHidden() || Minimap.IsOpen())
            {
                return;
            }

            int minutes = Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * MinutesPerDay);
            Rect area = FindPlace();
            GuiTools.DrawText(area, $"Day {GameAccess.CurrentDay(EnvMan.instance)}   {minutes / 60:00}:{minutes % 60:00}", 18, Color.white);
        }

        private static Rect FindPlace()
        {
            Minimap map = Minimap.instance;
            if (map == null || !map.m_smallRoot.activeInHierarchy || map.m_mapImageSmall == null)
            {
                return new Rect(GuiTools.Width - Width - Margin, TopWithoutMap, Width, Height);
            }

            map.m_mapImageSmall.rectTransform.GetWorldCorners(s_corners);
            float middle = (s_corners[0].x + s_corners[2].x) * 0.5f / GuiTools.Scale;
            float top = (Screen.height - s_corners[2].y) / GuiTools.Scale;
            return new Rect(middle - (Width * 0.5f), Mathf.Max(0f, top - Height - 4f), Width, Height);
        }
    }
}
