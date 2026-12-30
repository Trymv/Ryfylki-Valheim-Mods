using System.Collections.Generic;
using System.Linq;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// A group of own pins on the map. They are only for looking: the game ignores clicks on pins that are not saved.
    /// </summary>
    internal sealed class MapMarkers
    {
        /// <summary>The game has no filter for this type, so hiding other icons does not hide these.</summary>
        private const Minimap.PinType PinType = Minimap.PinType.None;

        private readonly Dictionary<ZDOID, Minimap.PinData> _pins = new Dictionary<ZDOID, Minimap.PinData>();
        private Minimap _map;

        public bool IsEmpty => _pins.Count == 0;

        public IEnumerable<Minimap.PinData> Pins => _pins.Values;

        /// <summary>Adds, moves and removes pins until they are the same as the given ones.</summary>
        public void Show(Minimap map, IEnumerable<MapMarker> markers)
        {
            UseMap(map);
            Dictionary<ZDOID, MapMarker> wanted = new Dictionary<ZDOID, MapMarker>();
            foreach (MapMarker marker in markers)
            {
                wanted[marker.Id] = marker;
            }

            foreach (KeyValuePair<ZDOID, Minimap.PinData> pin in _pins.Where(pin => !wanted.TryGetValue(pin.Key, out MapMarker marker) || !IsRight(pin.Value, marker)).ToList())
            {
                _map.RemovePin(pin.Value);
                _pins.Remove(pin.Key);
            }

            foreach (MapMarker marker in wanted.Values.Where(marker => !_pins.ContainsKey(marker.Id)))
            {
                Minimap.PinData pin = _map.AddPin(marker.Position, PinType, marker.Name, false, false);
                pin.m_icon = marker.Picture;
                _pins.Add(marker.Id, pin);
            }
        }

        public void RemoveAll(Minimap map)
        {
            UseMap(map);
            foreach (Minimap.PinData pin in _pins.Values)
            {
                _map.RemovePin(pin);
            }

            _pins.Clear();
        }

        private void UseMap(Minimap map)
        {
            if (map != _map)
            {
                // The pins belonged to a map that is gone.
                _pins.Clear();
                _map = map;
            }
        }

        private static bool IsRight(Minimap.PinData pin, MapMarker marker) => pin.m_name == marker.Name && pin.m_pos == marker.Position;
    }
}
