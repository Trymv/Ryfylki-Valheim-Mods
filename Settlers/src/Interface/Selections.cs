using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Runs one selection at a time: attack chooses, and Escape cancels.</summary>
    internal static class Selections
    {
        private const float LongestAim = 80f;

        /// <summary>The click on the button in the window must not count.</summary>
        private const float SecondsBeforeClicks = 0.25f;

        private static WorldSelection s_current;
        private static CommanderTable s_table;
        private static bool s_needsTable;
        private static float s_startTime;
        private static bool s_isWaitingForRelease;

        /// <summary>Not when the player chose it without the window.</summary>
        private static bool s_reopensWindow;

        public static bool IsActive => s_current != null;

        /// <summary>Also after the last click until the button is released, or the player would punch when something was chosen.</summary>
        public static bool IsBlockingAttacks => IsActive || s_isWaitingForRelease;

        public static bool UsesWheelAndMapKey => IsActive && s_current.UsesWheelAndMapKey;

        /// <param name="table">The selection ends when it is gone. Null when none is needed.</param>
        public static void Start(CommanderTable table, WorldSelection selection)
        {
            Stop();
            Reveals.Stop();
            s_reopensWindow = CityWindow.IsOpen;
            CityWindow.Close();
            Player.m_localPlayer.HideHandItems();
            s_table = table;
            s_needsTable = table != null;
            s_current = selection;
            s_startTime = Time.time;
        }

        public static void Stop()
        {
            if (IsActive)
            {
                s_current.End();
                s_current = null;
                s_isWaitingForRelease = true;
            }
        }

        public static void Update(Player player)
        {
            if (!IsActive)
            {
                s_isWaitingForRelease &= ZInput.GetButton("Attack") || ZInput.GetButton("Block") || ZInput.GetButton("SecondaryAttack");
                return;
            }

            if (s_needsTable && (s_table == null || !s_table.IsReady))
            {
                Stop();
                return;
            }

            RaycastHit? hit = FindAim();
            s_current.Aim(hit);
            bool canUseKeys = Time.time - s_startTime > SecondsBeforeClicks && GameAccess.CanTakeInput(player);
            if (canUseKeys && ReadKeys(hit))
            {
                Finish();
            }
        }

        public static void DrawHint()
        {
            if (!IsActive)
            {
                return;
            }

            float middle = GuiTools.Width * 0.5f;
            string[] lines = s_current.Hint.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                bool isFirst = i == 0;
                GuiTools.DrawText(new Rect(middle - 500f, 160f + i * 30f, 1000f, 30f), lines[i], isFirst ? 24 : 18, isFirst ? GuiTools.Orange : Color.white);
            }
        }

        /// <returns>True when the selection is finished.</returns>
        private static bool ReadKeys(RaycastHit? hit)
        {
            if (ZInput.GetKeyDown(KeyCode.Escape, false))
            {
                EscapeKey.Use();
                return true;
            }

            int steps = ScrollWheel.ReadStep();
            if (steps != 0)
            {
                s_current.Scroll(steps, ZInput.GetKey(KeyCode.LeftShift, false) || ZInput.GetKey(KeyCode.RightShift, false));
            }

            if (s_current.UsesWheelAndMapKey && ZInput.GetButtonDown("Map"))
            {
                s_current.PressMove();
            }

            return ZInput.GetButtonDown("Block") ? s_current.RightClick() : ZInput.GetButtonDown("Attack") && s_current.Click(hit);
        }

        private static void Finish()
        {
            Stop();
            if (s_reopensWindow)
            {
                CityWindow.Reopen();
            }
        }

        private static RaycastHit? FindAim()
        {
            Transform camera = GameCamera.instance.transform;
            int layers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain");
            layers |= s_current.SeesVehicles ? LayerMask.GetMask("vehicle") : 0;
            return Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, LongestAim, layers) ? hit : (RaycastHit?)null;
        }
    }
}
