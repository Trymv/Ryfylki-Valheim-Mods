using RyfylkiUI.Common;
using UnityEngine;

namespace RyfylkiUI.Display
{
    /// <summary>The size and place of the small map, with the same edge as the other parts.</summary>
    internal static class MapPlace
    {
        private static Minimap s_map;
        private static RectTransform s_area;

        public static void Update()
        {
            if (Minimap.instance == null || Minimap.instance.m_smallRoot == null)
            {
                return;
            }

            if (s_map != Minimap.instance)
            {
                s_map = Minimap.instance;
                s_area = (RectTransform)s_map.m_smallRoot.transform;
                UiParts.Fill(UiParts.MakeImage(s_area, "RyfylkiEdge", Drawings.Frame, Color.white).rectTransform, -1f);
            }

            UiOptions options = UiPlugin.Options;
            ScreenCorner corner = options.MapCorner.Value;
            bool isLeft = corner == ScreenCorner.TopLeft || corner == ScreenCorner.BottomLeft;
            bool isBottom = corner == ScreenCorner.BottomLeft || corner == ScreenCorner.BottomRight;
            Vector2 anchor = new Vector2(isLeft ? 0f : 1f, isBottom ? 0f : 1f);
            s_area.anchorMin = anchor;
            s_area.anchorMax = anchor;
            s_area.pivot = anchor;
            s_area.localScale = new Vector3(options.MapSize.Value, options.MapSize.Value, 1f);
            s_area.anchoredPosition = new Vector2(options.MapSideDistance.Value * (isLeft ? 1f : -1f), options.MapEdgeDistance.Value * (isBottom ? 1f : -1f));
        }
    }
}
