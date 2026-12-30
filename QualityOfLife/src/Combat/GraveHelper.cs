using System.Collections.Generic;
using HarmonyLib;
using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Combat
{
    /// <summary>Shows the way to the last gravestone, and empties it with one key.</summary>
    internal static class GraveHelper
    {
        private const string FoundData = "ryfylki.graveEmptied";
        private const float PickupDistance = 8f;
        private const float LoadedDistance = 40f;
        private const float GraveSpread = 30f;
        private const float EdgeMargin = 70f;
        private const float SecondsBetweenChecks = 0.5f;

        private static readonly List<TombStone> s_graves = new List<TombStone>();
        private static float s_nextCheck;
        private static float s_nearSince;
        private static float s_lastCheck;
        private static TombStone s_closest;

        private static bool IsOn => QualityOfLifePlugin.Options.GraveHelp.Value;

        public static void Update(Player player)
        {
            if (!IsOn)
            {
                return;
            }

            if (Time.time >= s_nextCheck)
            {
                s_nextCheck = Time.time + SecondsBetweenChecks;
                Check(player);
            }

            if (s_closest != null && Keys.CanPlay(player) && Keys.IsPressed(QualityOfLifePlugin.Options.GraveKey))
            {
                s_closest.GetComponent<Container>().TakeAll(player);
            }
        }

        public static void Draw()
        {
            Player player = Player.m_localPlayer;
            if (!IsOn || player.IsDead() || Hud.IsUserHidden() || InventoryGui.IsVisible() || Minimap.IsOpen() || !TryFindDeathPoint(player, out Vector3 grave))
            {
                return;
            }

            float distance = Vector3.Distance(grave, player.transform.position);
            Vector2 place = PlaceOnScreen(grave + Vector3.up);
            GuiTools.DrawText(new Rect(place.x - 150f, place.y - 14f, 300f, 28f), $"Gravestone {distance:0} m", 18, GuiTools.Orange);
            if (s_closest != null)
            {
                GuiTools.DrawText(new Rect(place.x - 200f, place.y + 12f, 400f, 28f), $"[{QualityOfLifePlugin.Options.GraveKey.Value}] Take everything", 18, Color.white);
            }
        }

        /// <summary>The game remembers the place forever, so it is marked as done when the stone is gone.</summary>
        private static void Check(Player player)
        {
            const float longestPause = 2f;
            if (Time.time - s_lastCheck > longestPause)
            {
                s_nearSince = Time.time;
            }

            s_lastCheck = Time.time;
            s_graves.RemoveAll(grave => grave == null);
            s_closest = s_graves.Find(grave => Vector3.Distance(grave.transform.position, player.transform.position) < PickupDistance && GameAccess.IsOwnGrave(grave));
            if (!TryFindDeathPoint(player, out Vector3 point) || Vector3.Distance(point, player.transform.position) > LoadedDistance
                || s_graves.Exists(grave => GameAccess.IsOwnGrave(grave) && Vector3.Distance(grave.transform.position, point) < GraveSpread))
            {
                s_nearSince = Time.time;
                return;
            }

            // The area may still be loading. Nothing is checked during a portal or after death, so that time does not count.
            const float secondsToLoad = 6f;
            if (Time.time - s_nearSince > secondsToLoad && !player.IsTeleporting())
            {
                player.m_customData[FoundData] = point.ToString();
            }
        }

        private static bool TryFindDeathPoint(Player player, out Vector3 point)
        {
            PlayerProfile profile = Game.instance.GetPlayerProfile();
            point = profile.HaveDeathPoint() ? profile.GetDeathPoint() : Vector3.zero;
            bool isDone = player.m_customData.TryGetValue(FoundData, out string done) && done == point.ToString();
            return profile.HaveDeathPoint() && !isDone;
        }

        /// <summary>At the edge of the screen when the grave is outside the view.</summary>
        private static Vector2 PlaceOnScreen(Vector3 grave)
        {
            bool isInFront = GuiTools.TryFindOnScreen(grave, out Vector2 place);
            Vector2 middle = new Vector2(GuiTools.Width, GuiTools.DesignHeight) * 0.5f;
            Vector2 direction = isInFront ? place - middle : middle - place;
            Vector2 room = middle - new Vector2(EdgeMargin * 2f, EdgeMargin);
            float overshoot = Mathf.Max(Mathf.Abs(direction.x) / room.x, Mathf.Abs(direction.y) / room.y);
            bool isAtEdge = overshoot > 1f || (!isInFront && overshoot > 0f);
            return middle + (isAtEdge ? direction / overshoot : direction);
        }

        [HarmonyPatch(typeof(TombStone), "Awake")]
        internal static class RegisterPatch
        {
            private static void Postfix(TombStone __instance) => s_graves.Add(__instance);
        }
    }
}
