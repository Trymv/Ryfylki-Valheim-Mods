using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>Shows all boats and carts on the normal large map.</summary>
    internal static class VehiclePins
    {
        private const float SecondsBetweenChecks = 1f;
        private const float SecondsBetweenSearches = 5f;

        /// <summary>A large world holds hundreds of thousands of things, so a search takes several frames.</summary>
        private const int MostThingsInFrame = 20000;
        private const int MostAreasInFrame = 50000;

        private static readonly MapMarkers s_markers = new MapMarkers();
        private static readonly MapSwitch s_switch = new MapSwitch("RyfylkiVehicles", QualityOfLifePlugin.Options.VehiclePins, () => VehicleKinds.Picture);
        private static readonly HashSet<ZDOID> s_vehicles = new HashSet<ZDOID>();
        private static ZDOMan s_world;
        private static int s_nextArea;
        private static float s_nextSearch;
        private static float s_nextCheck;

        public static void Update(Minimap map)
        {
            s_switch.Update(map);
            if (!Minimap.IsOpen() || !QualityOfLifePlugin.Options.VehiclePins.Value || PortalMap.IsChoosing)
            {
                s_markers.RemoveAll(map);
                s_nextSearch = 0f;
                s_nextCheck = 0f;
                return;
            }

            VehicleKinds.Read();
            ForgetOtherWorld();
            if (Time.unscaledTime >= s_nextSearch && SearchPart())
            {
                s_nextSearch = Time.unscaledTime + SecondsBetweenSearches;
                s_nextCheck = 0f;
            }

            if (Time.unscaledTime >= s_nextCheck)
            {
                s_nextCheck = Time.unscaledTime + SecondsBetweenChecks;
                ShowAll(map);
            }
        }

        private static void ForgetOtherWorld()
        {
            if (s_world != ZDOMan.instance)
            {
                s_world = ZDOMan.instance;
                s_vehicles.Clear();
                s_nextArea = 0;
            }
        }

        /// <summary>Goes on where the last frame stopped. True when the whole world has been searched.</summary>
        private static bool SearchPart()
        {
            List<ZDO>[] areas = GameAccess.ThingsByArea(s_world);
            int end = Mathf.Min(areas.Length, s_nextArea + MostAreasInFrame);
            int things = 0;
            while (s_nextArea < end && things < MostThingsInFrame)
            {
                List<ZDO> area = areas[s_nextArea];
                s_nextArea++;
                if (area != null)
                {
                    things += area.Count;
                    s_vehicles.UnionWith(area.Where(VehicleKinds.IsVehicle).Select(vehicle => vehicle.m_uid));
                }
            }

            bool isDone = s_nextArea >= areas.Length;
            s_nextArea = isDone ? 0 : s_nextArea;
            return isDone;
        }

        /// <summary>They are looked up by number each time, because the game uses the data of broken things again for new ones.</summary>
        private static void ShowAll(Minimap map)
        {
            s_vehicles.RemoveWhere(vehicle => !IsStillThere(s_world.GetZDO(vehicle)));
            s_markers.Show(map, s_vehicles.Select(vehicle => VehicleKinds.MarkerOf(s_world.GetZDO(vehicle))));
        }

        private static bool IsStillThere(ZDO vehicle) => vehicle != null && vehicle.IsValid() && VehicleKinds.IsVehicle(vehicle);
    }
}
