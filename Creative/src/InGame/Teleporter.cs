using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>Teleports the player to a point on the map, and back again.</summary>
    internal sealed class Teleporter
    {
        private const float WaterLevel = 30f;
        private const float DropHeight = 1f;
        private const int MostRemembered = 20;

        private readonly List<Vector3> _earlierPositions = new List<Vector3>();

        public bool CanGoBack => _earlierPositions.Count > 0;

        public void Forget() => _earlierPositions.Clear();

        public void GoTo(Vector3 mapPoint)
        {
            Player player = Player.m_localPlayer;
            Vector3 start = player.transform.position;
            if (TryTeleport(player, new Vector3(mapPoint.x, HeightAt(mapPoint), mapPoint.z)))
            {
                _earlierPositions.Add(start);
                if (_earlierPositions.Count > MostRemembered)
                {
                    _earlierPositions.RemoveAt(0);
                }
            }
        }

        public void GoBack()
        {
            int last = _earlierPositions.Count - 1;
            if (last >= 0 && TryTeleport(Player.m_localPlayer, _earlierPositions[last]))
            {
                _earlierPositions.RemoveAt(last);
            }
        }

        private static bool TryTeleport(Player player, Vector3 target)
        {
            bool hasStarted = player.TeleportTo(target, player.transform.rotation, true);
            if (hasStarted)
            {
                Minimap.instance.SetMapMode(Minimap.MapMode.Small);
                InventoryGui.instance.Hide();
            }
            else
            {
                player.Message(MessageHud.MessageType.Center, "Wait a moment before you teleport again");
            }

            return hasStarted;
        }

        /// <summary>The ground far away is not loaded, but the world generator knows how high it was made.</summary>
        private static float HeightAt(Vector3 mapPoint)
        {
            bool isLoaded = ZoneSystem.instance.GetGroundHeight(mapPoint, out float height);
            height = isLoaded ? height : WorldGenerator.instance.GetHeight(mapPoint.x, mapPoint.z);
            return Mathf.Max(height, WaterLevel) + DropHeight;
        }
    }
}
