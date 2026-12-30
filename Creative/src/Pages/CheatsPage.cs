using BepInEx.Configuration;
using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>The main switch, and a switch for each cheat.</summary>
    internal sealed class CheatsPage : MenuPage
    {
        private readonly ConfirmButton _firstTimeButton = new ConfirmButton("Turn on cheats", "Click again to turn on cheats for this character");
        private readonly ConfigEntry<bool>[] _switches;

        public CheatsPage(CreativePlugin plugin) : base(plugin)
        {
            CreativeSettings options = plugin.Options;
            _switches = new[]
            {
                options.HasFreeBuilding, options.IsFlying, options.HasGodMode, options.CanFlyThroughWalls, options.HasUnlimitedStamina,
                options.IsIgnoredByEnemies, options.HasNoWeightLimit, options.HasNoItemWear, options.HasNoPowerCooldown, options.KeepsSkills
            };
        }

        public override string Name => "Cheats";

        public override bool NeedsCheats => false;

        public override void Draw(Rect area)
        {
            GUILayout.BeginArea(area);
            DrawMainSwitch();
            GUILayout.Space(MenuStyle.Gap);
            DrawSwitches(area.width);
            GUILayout.Space(MenuStyle.Gap);
            DrawFlyingSpeed();
            GUILayout.Space(MenuStyle.Gap);
            if (Plugin.Cheats.IsOn)
            {
                DrawActions();
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(GUI.tooltip, MenuStyle.Hint, GUILayout.Height(MenuStyle.RowHeight * 1.5f));
            GUILayout.EndArea();
        }

        private void DrawMainSwitch()
        {
            if (!Plugin.World.IsAllowed)
            {
                GUILayout.Label(Plugin.World.HasAnswer
                    ? "You are not on the white list of this server, so you cannot use cheats. The item list still shows how things are made."
                    : "This server has not answered. Cheats only work on servers that have Ryfylki - Creative installed.", MenuStyle.Label);
            }
            else if (Plugin.Cheats.IsOn)
            {
                if (GUILayout.Button("Cheats are on", MenuStyle.OnButton, GUILayout.Height(MenuStyle.RowHeight * 1.3f)))
                {
                    Plugin.Cheats.Switch(false);
                }
            }
            else if (PlayerCheats.NeedsConfirmation)
            {
                GUILayout.Label("The game marks this character as one that has used cheats, which turns achievements off for it. This cannot be undone.", MenuStyle.Hint);
                if (_firstTimeButton.Draw())
                {
                    Plugin.Cheats.Switch(true);
                }
            }
            else if (GUILayout.Button("Cheats are off", MenuStyle.OffButton, GUILayout.Height(MenuStyle.RowHeight * 1.3f)))
            {
                Plugin.Cheats.Switch(true);
            }
        }

        private void DrawSwitches(float width)
        {
            const int ColumnCount = 2;
            for (int i = 0; i < _switches.Length; i += ColumnCount)
            {
                GUILayout.BeginHorizontal();
                for (int column = 0; column < ColumnCount && i + column < _switches.Length; column++)
                {
                    DrawSwitch(_switches[i + column], (width / ColumnCount) - MenuStyle.Gap);
                }

                GUILayout.EndHorizontal();
            }
        }

        private void DrawSwitch(ConfigEntry<bool> cheat, float width)
        {
            GUIContent text = new GUIContent($"{cheat.Definition.Key}: {(cheat.Value ? "on" : "off")}", cheat.Description.Description);
            bool looksOn = cheat.Value && Plugin.Cheats.IsOn;
            if (GUILayout.Button(text, looksOn ? MenuStyle.OnButton : MenuStyle.OffButton, GUILayout.Width(width), GUILayout.Height(MenuStyle.RowHeight)))
            {
                cheat.Value = !cheat.Value;
            }
        }

        private void DrawFlyingSpeed()
        {
            CreativeSettings options = Plugin.Options;
            GUILayout.Label($"Flying speed: {options.FlyingSpeed.Value:0} m/s   ({options.SlowerKey.Value} and {options.FasterKey.Value}, {options.FlyKey.Value} to fly)", MenuStyle.Label);
            float chosen = GUILayout.HorizontalSlider(options.FlyingSpeed.Value, CreativeSettings.SlowestFlying, CreativeSettings.FastestFlying);
            if (GUI.changed && Mathf.Abs(chosen - options.FlyingSpeed.Value) >= 1f)
            {
                options.FlyingSpeed.Value = Mathf.Round(chosen);
            }
        }

        private void DrawActions()
        {
            float radius = Plugin.Options.RemoveRadius.Value;
            GUILayout.BeginHorizontal();
            if (Button("Repair everything", $"Your items, and all buildings within {radius:0} m."))
            {
                Repairer.RepairEverything(Player.m_localPlayer, radius);
            }

            if (Plugin.Teleporter.CanGoBack && Button("Teleport back", "Returns to the place you teleported from."))
            {
                Plugin.Teleporter.GoBack();
            }

            GUILayout.EndHorizontal();
        }
    }
}
