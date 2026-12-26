using System.Collections.Generic;
using System.Linq;
using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>Time, weather and the map.</summary>
    internal sealed class WorldPage : MenuPage
    {
        // Parts of a day on the clock of the game, where the sun is up from 0.15 to 0.85.
        private static readonly KeyValuePair<string, float>[] s_times =
        {
            new KeyValuePair<string, float>("Morning", 0.17f),
            new KeyValuePair<string, float>("Day", 0.5f),
            new KeyValuePair<string, float>("Evening", 0.8f),
            new KeyValuePair<string, float>("Night", 0.92f)
        };

        private readonly ConfirmButton _mapButton = new ConfirmButton("Discover the whole map", "Click again. This cannot be undone");
        private Vector2 _scrollPosition;

        public WorldPage(CreativePlugin plugin) : base(plugin)
        {
        }

        public override string Name => "World";

        public override void Draw(Rect area)
        {
            GUILayout.BeginArea(area);
            GUILayout.Label("Time", MenuStyle.Heading);
            DrawTimes();
            GUILayout.Label("Map", MenuStyle.Heading);
            if (_mapButton.Draw())
            {
                Minimap.instance.ExploreAll();
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "The whole map is discovered");
            }

            GUILayout.Label("Right-click the large map to teleport.", MenuStyle.Hint);
            GUILayout.Label("Weather", MenuStyle.Heading);
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            DrawWeather(area.width);
            GUILayout.EndScrollView();
            GUILayout.Label("Everyone on the server gets the same time and weather. Players without this mod do not see chosen weather or a stopped sun.", MenuStyle.Hint);
            GUILayout.EndArea();
        }

        private void DrawTimes()
        {
            GUILayout.BeginHorizontal();
            foreach (KeyValuePair<string, float> time in s_times)
            {
                if (Button(time.Key))
                {
                    Plugin.World.Ask(WorldRequest.SetTime, string.Empty, time.Value);
                }
            }

            GUILayout.EndHorizontal();
            bool isFrozen = Plugin.World.State.IsTimeFrozen;
            if (GUILayout.Button(isFrozen ? "The sun stands still" : "The sun moves as normal", isFrozen ? MenuStyle.OnButton : MenuStyle.OffButton, GUILayout.Height(MenuStyle.RowHeight)))
            {
                Plugin.World.Ask(WorldRequest.FreezeTime, string.Empty, isFrozen ? 0f : 1f);
            }
        }

        private void DrawWeather(float width)
        {
            const int ColumnCount = 3;
            string current = Plugin.World.State.Weather;
            string[] names = new[] { string.Empty }.Concat(EnvMan.instance.m_environments.Select(weather => weather.m_name).Distinct().OrderBy(name => name)).ToArray();
            for (int i = 0; i < names.Length; i += ColumnCount)
            {
                GUILayout.BeginHorizontal();
                foreach (string name in names.Skip(i).Take(ColumnCount))
                {
                    string text = name.Length == 0 ? "Normal weather" : name.Replace('_', ' ');
                    if (Choice(text, name == current, GUILayout.Width((width - 34f) / ColumnCount), GUILayout.Height(28f)))
                    {
                        Plugin.World.Ask(WorldRequest.SetWeather, name);
                    }
                }

                GUILayout.EndHorizontal();
            }
        }
    }
}
