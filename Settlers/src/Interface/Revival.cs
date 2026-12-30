using HarmonyLib;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Holding the use key at a dead settler brings them back, unless the player is hurt meanwhile.</summary>
    internal static class Revival
    {
        /// <summary>The game tells about a held key only every fifth of a second.</summary>
        private const float SecondsUntilReleased = 0.5f;
        private const float BarWidth = 360f;

        private static SettlerBody s_body;
        private static float s_startTime;
        private static float s_lastHeldTime;

        private static bool IsActive => s_body != null;

        public static string TimeLeftText(SettlerBody body)
        {
            SettlerRecord settler = Cities.FindTown(body.TableId)?.Record.Find(body.SettlerId);
            int seconds = settler == null ? 0 : Mathf.Max(0, (int)SettlerFate.SecondsToRevive(settler));
            return $"{seconds / 60}:{seconds % 60:00} left";
        }

        public static void HoldKey(SettlerBody body, bool isFirstPress)
        {
            s_lastHeldTime = Time.time;
            if (isFirstPress)
            {
                s_body = body;
                s_startTime = Time.time;
            }
        }

        public static void Update()
        {
            if (!IsActive)
            {
                return;
            }

            if (!s_body.IsFallen || Time.time - s_lastHeldTime > SecondsUntilReleased)
            {
                Stop();
            }
            else if (Time.time - s_startTime >= SettlersPlugin.Options.ReviveSeconds.Value)
            {
                Finish();
            }
        }

        /// <summary>The player has to let go of the key and start again.</summary>
        public static void Interrupt()
        {
            if (IsActive)
            {
                Stop();
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "You were interrupted");
            }
        }

        public static void Draw()
        {
            if (!IsActive)
            {
                return;
            }

            float share = Mathf.Clamp01((Time.time - s_startTime) / SettlersPlugin.Options.ReviveSeconds.Value);
            Rect area = new Rect((GuiTools.Width - BarWidth) * 0.5f, 640f, BarWidth, 18f);
            GuiTools.DrawText(new Rect(area.x, area.y - 34f, area.width, 30f), $"Reviving {s_body.GetHoverName()}", 22, GuiTools.Orange);
            GuiTools.Fill(area, new Color(0f, 0f, 0f, 0.7f));
            GuiTools.Fill(new Rect(area.x + 2f, area.y + 2f, (area.width - 4f) * share, area.height - 4f), new Color(0.35f, 0.8f, 0.3f));
        }

        private static void Stop() => s_body = null;

        private static void Finish()
        {
            SettlerBody body = s_body;
            Stop();
            ITown town = Cities.FindTown(body.TableId);
            if (town != null)
            {
                SettlerFate.ReviveOnTheSpot(town, body);
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{body.GetHoverName()} is alive again");
            }
        }
    }

    [HarmonyPatch(typeof(Player), "OnDamaged")]
    internal static class InterruptRevivalPatch
    {
        private static void Postfix(Player __instance)
        {
            if (__instance == Player.m_localPlayer)
            {
                Revival.Interrupt();
            }
        }
    }
}
