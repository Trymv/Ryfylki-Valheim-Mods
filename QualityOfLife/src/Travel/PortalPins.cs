using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>Shows all portals with their names on the normal large map.</summary>
    internal static class PortalPins
    {
        private const float SecondsBetweenChecks = 1f;

        private static readonly MapMarkers s_markers = new MapMarkers();
        private static readonly MapSwitch s_switch = new MapSwitch("RyfylkiPortals", QualityOfLifePlugin.Options.PortalPins, () => PortalIcon.Picture);
        private static float s_nextCheck;

        public static void Update(Minimap map)
        {
            s_switch.Update(map);
            if (!Minimap.IsOpen() || !QualityOfLifePlugin.Options.PortalPins.Value || PortalMap.IsChoosing)
            {
                s_markers.RemoveAll(map);
            }
            else if (s_markers.IsEmpty || Time.unscaledTime >= s_nextCheck)
            {
                // Portals can be built, moved, renamed and broken while the map is open.
                s_nextCheck = Time.unscaledTime + SecondsBetweenChecks;
                s_markers.Show(map, ZDOMan.instance.GetPortalList().Select(portal => new MapMarker(portal.m_uid, portal.GetPosition(), NameOf(portal), PortalIcon.Picture)));
            }
        }

        private static string NameOf(ZDO portal) => portal.GetString(ZDOVars.s_tag).RemoveRichTextTags();

        /// <summary>The game hides all names when the map is zoomed out.</summary>
        [HarmonyPatch(typeof(Minimap), "UpdatePins")]
        internal static class ShowNamesPatch
        {
            private static void Postfix()
            {
                if (!Minimap.IsOpen())
                {
                    return;
                }

                foreach (Minimap.PinData pin in s_markers.Pins)
                {
                    GameObject name = pin.m_NamePinData?.PinNameGameObject;
                    if (name != null)
                    {
                        name.SetActive(true);
                    }
                }
            }
        }
    }
}
