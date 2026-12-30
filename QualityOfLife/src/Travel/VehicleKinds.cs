using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>All boats and carts that exist in the game, also those from other mods, with their names and hammer pictures.</summary>
    internal static class VehicleKinds
    {
        private const string PictureOfAll = "Karve";

        private static readonly Dictionary<int, Piece> s_kinds = new Dictionary<int, Piece>();
        private static ZNetScene s_scene;

        /// <summary>For the switch on the map.</summary>
        public static Sprite Picture
        {
            get
            {
                Read();
                return s_kinds.TryGetValue(PictureOfAll.GetStableHashCode(), out Piece boat) ? boat.m_icon : s_kinds.Values.Select(kind => kind.m_icon).FirstOrDefault();
            }
        }

        public static bool IsVehicle(ZDO thing) => s_kinds.ContainsKey(thing.GetPrefab());

        public static MapMarker MarkerOf(ZDO vehicle)
        {
            Piece kind = s_kinds[vehicle.GetPrefab()];
            return new MapMarker(vehicle.m_uid, vehicle.GetPosition(), Localization.instance.Localize(kind.m_name), kind.m_icon);
        }

        public static void Read()
        {
            if (s_scene == ZNetScene.instance)
            {
                return;
            }

            s_scene = ZNetScene.instance;
            s_kinds.Clear();
            foreach (GameObject prefab in s_scene.m_prefabs.Where(prefab => prefab != null && (prefab.GetComponent<Ship>() != null || prefab.GetComponent<Vagon>() != null)))
            {
                Piece piece = prefab.GetComponent<Piece>();
                if (piece != null && piece.m_icon != null)
                {
                    s_kinds[prefab.name.GetStableHashCode()] = piece;
                }
            }
        }
    }
}
