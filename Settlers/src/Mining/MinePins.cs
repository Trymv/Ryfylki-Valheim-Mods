using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>Shows the mines that the player has built on the large map. A picture beside the map turns this on and off.</summary>
    internal static class MinePins
    {
        /// <summary>The game has no filter for this type, so hiding other icons does not hide the mines.</summary>
        private const Minimap.PinType PinType = Minimap.PinType.None;
        private const float SecondsBetweenChecks = 1f;

        private static readonly MapSwitch s_switch = new MapSwitch("Mines", SettlersPlugin.Options.ShowMinesOnMap);
        private static readonly List<Minimap.PinData> s_pins = new List<Minimap.PinData>();
        private static Minimap s_map;
        private static float s_nextCheck;

        /// <summary>Then all mines must be known, also without a town.</summary>
        public static bool AreShown => SettlersPlugin.Options.ShowMinesOnMap.Value && Minimap.IsOpen();

        public static void Update(Player player)
        {
            Minimap map = Minimap.instance;
            if (map != s_map)
            {
                // The pins belonged to a map that is gone.
                s_pins.Clear();
                s_map = map;
            }

            GameObject mine = map == null || ZNetScene.instance == null ? null : ZNetScene.instance.GetPrefab(MinePiece.Hash);
            if (mine == null || player == null)
            {
                return;
            }

            Sprite picture = mine.GetComponent<Piece>().m_icon;
            s_switch.Update(map, picture);
            if (!AreShown)
            {
                s_nextCheck = 0f;
                RemoveWhere(pin => true);
            }
            else if (Time.unscaledTime >= s_nextCheck)
            {
                s_nextCheck = Time.unscaledTime + SecondsBetweenChecks;
                ShowAll(player.GetPlayerID(), picture);
            }
        }

        /// <summary>Mines can be built, named and broken while the map is open.</summary>
        private static void ShowAll(long playerId, Sprite picture)
        {
            List<(Vector3 Place, string Name)> mines = MineList.All
                .Where(site => site.BuilderId == playerId)
                .Select(site => (site.Place, site.Name.Length == 0 ? MinePiece.Title : site.Name.RemoveRichTextTags()))
                .ToList();
            RemoveWhere(pin => !mines.Contains((pin.m_pos, pin.m_name)));
            foreach ((Vector3 Place, string Name) mine in mines.Where(mine => !s_pins.Exists(pin => pin.m_pos == mine.Place)).ToList())
            {
                Minimap.PinData pin = s_map.AddPin(mine.Place, PinType, mine.Name, false, false);
                pin.m_icon = picture;
                s_pins.Add(pin);
            }
        }

        private static void RemoveWhere(System.Predicate<Minimap.PinData> isOld)
        {
            s_pins.FindAll(isOld).ForEach(s_map.RemovePin);
            s_pins.RemoveAll(isOld);
        }

        /// <summary>The game hides all names when the map is zoomed out.</summary>
        [HarmonyPatch(typeof(Minimap), "UpdatePins")]
        internal static class ShowNamesPatch
        {
            private static void Postfix()
            {
                if (Minimap.IsOpen())
                {
                    s_pins.Select(pin => pin.m_NamePinData?.PinNameGameObject).Where(name => name != null).ToList().ForEach(name => name.SetActive(true));
                }
            }
        }
    }
}
