using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>Walking into a portal opens the map with all portals, and a click on one goes there.</summary>
    internal static class PortalMap
    {
        /// <summary>The game has no filter for this type. With another one it would show icons again that the player has hidden.</summary>
        private const Minimap.PinType PinType = Minimap.PinType.None;
        private const float SamePlace = 1f;
        private const float WideZoom = 0.3f;
        private const float AlwaysShowNames = 10f;
        private const float ClickFactor = 1.5f;
        private const float FurthestFromPortal = 4f;
        private const float SecondsBetweenChecks = 0.5f;

        private static readonly Dictionary<Minimap.PinData, ZDOID> s_portals = new Dictionary<Minimap.PinData, ZDOID>();
        private static TeleportWorld s_entrance;
        private static float s_normalNamesZoom;
        private static float s_nextCheck;
        private static int s_lastClickFrame = -1;

        public static bool IsChoosing => s_entrance != null || s_portals.Count > 0;

        public static void Update()
        {
            if (!IsChoosing)
            {
                return;
            }

            if (!Minimap.IsOpen() || !CanStillEnter(Player.m_localPlayer))
            {
                CloseMap();
            }
            else if (Time.time >= s_nextCheck)
            {
                s_nextCheck = Time.time + SecondsBetweenChecks;
                RemoveLostPortals();
            }
        }

        /// <summary>False when the portal is broken or the player has walked away from it.</summary>
        private static bool CanStillEnter(Player player)
        {
            return s_entrance != null && GameAccess.SavedData(s_entrance) != null && Vector3.Distance(s_entrance.transform.position, player.transform.position) < FurthestFromPortal;
        }

        private static void RemoveLostPortals()
        {
            foreach (Minimap.PinData pin in s_portals.Where(portal => FindPortal(portal.Value) == null).Select(portal => portal.Key).ToList())
            {
                Minimap.instance.RemovePin(pin);
                s_portals.Remove(pin);
            }
        }

        /// <summary>
        /// Null when the portal is gone. It is looked up by its number every time, because the game uses the data of broken
        /// things again for new ones.
        /// </summary>
        private static ZDO FindPortal(ZDOID number)
        {
            ZDO portal = ZDOMan.instance.GetZDO(number);
            return portal != null && ZDOMan.instance.GetPortalList().Contains(portal) ? portal : null;
        }

        private static void CloseMap()
        {
            Close();
            if (Minimap.IsOpen())
            {
                Minimap.instance.SetMapMode(Minimap.MapMode.Small);
            }
        }

        public static void Draw()
        {
            if (IsChoosing)
            {
                GuiTools.DrawText(new Rect(0f, 60f, GuiTools.Width, 34f), s_portals.Count > 0 ? "Click a portal to go there. Close the map to stay." : "There are no other portals", 24, GuiTools.Orange);
            }
        }

        private static void Open(TeleportWorld entrance, Player player)
        {
            if (IsChoosing || player.IsTeleporting() || !CanTravel(entrance, player))
            {
                return;
            }

            Minimap map = Minimap.instance;
            map.SetMapMode(Minimap.MapMode.Large);
            s_entrance = entrance;
            s_normalNamesZoom = map.m_showNamesZoom;
            map.m_showNamesZoom = AlwaysShowNames;
            map.LargeZoom = Mathf.Max(map.LargeZoom, WideZoom);
            foreach (ZDO portal in ZDOMan.instance.GetPortalList().Where(portal => Vector3.Distance(portal.GetPosition(), entrance.transform.position) > SamePlace))
            {
                Minimap.PinData pin = map.AddPin(portal.GetPosition(), PinType, portal.GetString(ZDOVars.s_tag).RemoveRichTextTags(), false, false);
                pin.m_icon = PortalIcon.Picture;
                s_portals[pin] = portal.m_uid;
            }
        }

        private static void Close()
        {
            Minimap map = Minimap.instance;
            if (map != null)
            {
                map.m_showNamesZoom = s_normalNamesZoom;
                s_portals.Keys.ToList().ForEach(map.RemovePin);
            }

            s_portals.Clear();
            s_entrance = null;
        }

        /// <summary>The same rules and messages as in the game.</summary>
        private static bool CanTravel(TeleportWorld entrance, Player player)
        {
            string problem = null;
            if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoPortals))
            {
                problem = "$msg_blocked";
            }
            else if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoBossPortals) && IsBossActive())
            {
                problem = "$msg_blockedbyboss";
            }
            else if (!player.IsTeleportable(entrance.m_allowAllItems))
            {
                problem = "$msg_noteleport";
            }

            if (problem != null)
            {
                player.Message(MessageHud.MessageType.Center, problem);
            }

            return problem == null;
        }

        private static bool IsBossActive()
        {
            return RandEventSystem.instance.GetBossEvent() != null || (ZoneSystem.instance.GetGlobalKey(GlobalKeys.activeBosses, out float count) && count > 0f);
        }

        private static void ChooseAt(Vector3 point)
        {
            Minimap.PinData pin = s_portals.Keys.OrderBy(candidate => Utils.DistanceXZ(candidate.m_pos, point)).FirstOrDefault();
            if (pin == null || Utils.DistanceXZ(pin.m_pos, point) > GameAccess.PinRadius * ClickFactor)
            {
                return;
            }

            ZDO portal = FindPortal(s_portals[pin]);
            if (portal == null)
            {
                RemoveLostPortals();
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "That portal is gone");
                return;
            }

            float exitDistance = s_entrance.m_exitDistance;
            Quaternion rotation = portal.GetRotation();
            Vector3 exit = portal.GetPosition() + (rotation * Vector3.forward * exitDistance) + Vector3.up;
            CloseMap();
            if (Player.m_localPlayer.TeleportTo(exit, rotation, true))
            {
                Game.instance.IncrementPlayerStat(PlayerStatType.PortalsUsed);
            }
        }

        [HarmonyPatch(typeof(TeleportWorldTrigger), "OnTriggerEnter")]
        internal static class EnterPatch
        {
            private static bool Prefix(Collider colliderIn, TeleportWorld ___m_teleportWorld)
            {
                Player player = colliderIn.GetComponent<Player>();
                if (player == null || player != Player.m_localPlayer || !QualityOfLifePlugin.Options.PortalMap.Value || Game.m_noMap || Minimap.instance == null)
                {
                    return true;
                }

                Open(___m_teleportWorld, player);
                return false;
            }
        }

        [HarmonyPatch(typeof(Minimap), nameof(Minimap.OnMapLeftClick))]
        internal static class ClickPatch
        {
            private static bool Prefix()
            {
                if (!IsChoosing || s_entrance == null)
                {
                    return true;
                }

                s_lastClickFrame = Time.frameCount;
                ChooseAt(GameAccess.MapPoint(ZInput.pointerPosition));
                return false;
            }
        }

        /// <summary>The click that chose a portal has closed this map already, but can still count as the second of two.</summary>
        [HarmonyPatch(typeof(Minimap), nameof(Minimap.OnMapDblClick))]
        internal static class NoNewPinPatch
        {
            private static bool Prefix() => !IsChoosing && s_lastClickFrame != Time.frameCount;
        }
    }
}
