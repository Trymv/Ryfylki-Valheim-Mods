using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>
    /// Whether everything that is saved at a place is in the world again. The game's own check also wants the places around it, and
    /// those are never loaded at the edge of what a player sees.
    /// </summary>
    internal static class LoadedPlaces
    {
        private static readonly List<ZDO> s_found = new List<ZDO>();

        public static bool IsLoaded(AreaRectangle area) => area.Corners().Concat(new[] { area.Center }).Select(ZoneSystem.GetZone).Distinct().All(IsLoaded);

        private static bool IsLoaded(Vector2s zone)
        {
            if (!ZoneSystem.instance.IsZoneLoaded(zone))
            {
                return false;
            }

            s_found.Clear();
            ZDOMan.instance.FindSectorObjects(zone, new SimulationDistance(0, 0), s_found);
            return s_found.All(data => ZNetScene.instance.GetPrefab(data.GetPrefab()) == null || ZNetScene.instance.FindInstance(data) != null);
        }
    }
}
