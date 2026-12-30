namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>Everything that the mod adds to the normal large map. The order here is the order of the switches.</summary>
    internal static class MapIcons
    {
        public static void Update()
        {
            Minimap map = Minimap.instance;
            if (map != null && ZDOMan.instance != null && ZNetScene.instance != null)
            {
                PortalPins.Update(map);
                VehiclePins.Update(map);
            }
        }
    }
}
