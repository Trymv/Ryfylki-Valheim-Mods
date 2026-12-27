using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// Shows all portals with their names on the normal large map. They are only for looking: the game ignores clicks on pins
    /// that are not saved.
    /// </summary>
    internal static class PortalPins
    {
        /// <summary>The game has no filter for this type, so hiding other icons does not hide the portals.</summary>
        private const Minimap.PinType PinType = Minimap.PinType.None;
        private const float SecondsBetweenChecks = 1f;

        private static readonly Dictionary<ZDOID, Minimap.PinData> s_pins = new Dictionary<ZDOID, Minimap.PinData>();
        private static Minimap s_map;
        private static float s_nextCheck;

        public static void Update()
        {
            Minimap map = Minimap.instance;
            if (map != s_map)
            {
                // The pins belonged to a map that is gone.
                s_pins.Clear();
                s_map = map;
            }

            if (map == null)
            {
                return;
            }

            PortalSwitch.Update(map);
            if (!Minimap.IsOpen() || !QualityOfLifePlugin.Options.PortalPins.Value || PortalMap.IsChoosing)
            {
                RemoveAll();
            }
            else if (s_pins.Count == 0 || Time.unscaledTime >= s_nextCheck)
            {
                s_nextCheck = Time.unscaledTime + SecondsBetweenChecks;
                ShowAll();
            }
        }

        /// <summary>Portals can be built, moved, renamed and broken while the map is open.</summary>
        private static void ShowAll()
        {
            Dictionary<ZDOID, ZDO> portals = new Dictionary<ZDOID, ZDO>();
            foreach (ZDO portal in ZDOMan.instance.GetPortalList())
            {
                portals[portal.m_uid] = portal;
            }

            foreach (KeyValuePair<ZDOID, Minimap.PinData> pin in s_pins.Where(pin => !portals.TryGetValue(pin.Key, out ZDO portal) || !IsRight(pin.Value, portal)).ToList())
            {
                s_map.RemovePin(pin.Value);
                s_pins.Remove(pin.Key);
            }

            foreach (ZDO portal in portals.Values.Where(portal => !s_pins.ContainsKey(portal.m_uid)))
            {
                Minimap.PinData pin = s_map.AddPin(portal.GetPosition(), PinType, NameOf(portal), false, false);
                pin.m_icon = PortalIcon.Picture;
                s_pins.Add(portal.m_uid, pin);
            }
        }

        private static bool IsRight(Minimap.PinData pin, ZDO portal) => pin.m_name == NameOf(portal) && pin.m_pos == portal.GetPosition();

        private static string NameOf(ZDO portal) => portal.GetString(ZDOVars.s_tag).RemoveRichTextTags();

        private static void RemoveAll()
        {
            foreach (Minimap.PinData pin in s_pins.Values)
            {
                s_map.RemovePin(pin);
            }

            s_pins.Clear();
        }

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

                foreach (Minimap.PinData pin in s_pins.Values)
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
