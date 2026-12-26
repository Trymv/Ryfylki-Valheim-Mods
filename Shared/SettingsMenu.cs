using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace Ryfylki.Shared
{
    /// <summary>
    /// A window with every setting: keys, features that can be turned off, and numbers. Each Ryfylki mod has a tab in it.
    /// </summary>
    internal sealed class SettingsMenu : IDisposable
    {
        private const float WindowWidth = 760f;
        private const float WindowHeight = 860f;
        private const float RowHeight = 34f;
        private const float NameWidth = 270f;
        private const float ControlWidth = 230f;
        private const float DesignHeight = 1080f;
        private const int WindowId = 740311;

        private const string KeySection = "1. Keys";
        private const string OpenKeyName = "Settings menu";
        private const string InternalSectionStart = "9";
        private const float TabHeight = 38f;

        private readonly ConfigFile _ownConfig;
        private readonly string _modName;
        private readonly Func<Player, bool> _canTakeInput;
        private ConfigFile _config;
        private ConfigEntryBase _entryWaitingForKey;
        private KeyCode[] _choosableKeys;
        private Vector2 _scrollPosition;
        private bool _isOpen;
        private int _closedFrame = -1;

        public SettingsMenu(string modName, ConfigFile config, Func<Player, bool> canTakeInput)
        {
            _modName = modName;
            _ownConfig = config;
            _config = config;
            _canTakeInput = canTakeInput;
            config.Bind(KeySection, OpenKeyName, KeyCode.F7, "Opens and closes this menu.");
            SettingsTabs.Add(modName, config);
        }

        /// <summary>
        /// True while the game should ignore the player's keys. It lasts one frame longer than the window, or the
        /// Escape key that closes the window would open the game's own menu as well.
        /// </summary>
        public bool IsBlockingInput => _isOpen || (_closedFrame >= 0 && Time.frameCount <= _closedFrame + 1);

        public void HandleKeys()
        {
            if (Player.m_localPlayer == null || !SettingsTabs.IsShownBy(_ownConfig))
            {
                _isOpen = false;
                _entryWaitingForKey = null;
                return;
            }

            if (_entryWaitingForKey != null)
            {
                ReadNewKey();
            }
            else if (_isOpen && (ZInput.GetKeyDown(KeyCode.Escape, false) || IsPressingOpenKey()))
            {
                Close();
            }
            else if (!_isOpen && IsPressingOpenKey() && _canTakeInput(Player.m_localPlayer))
            {
                _isOpen = true;
            }
        }

        public void Draw()
        {
            if (!_isOpen)
            {
                return;
            }

            Matrix4x4 normalMatrix = GUI.matrix;
            float scale = Screen.height / DesignHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Rect area = new Rect(((Screen.width / scale) - WindowWidth) * 0.5f, (DesignHeight - WindowHeight) * 0.5f, WindowWidth, WindowHeight);
            Fill(area, new Color(0.08f, 0.07f, 0.06f, 0.96f));
            GUI.Window(WindowId, area, _ => DrawContent(), SettingsTabs.InOrder.Count > 1 ? "Ryfylki - Settings" : _modName);
            GUI.matrix = normalMatrix;
        }

        public void Dispose()
        {
            _isOpen = false;
            SettingsTabs.Remove(_ownConfig);
        }

        private static bool IsPressingOpenKey() => SettingsTabs.InOrder.Exists(tab => ZInput.GetKeyDown((KeyCode)OpenKeyOf(tab.Value).BoxedValue, false));

        private static ConfigEntryBase OpenKeyOf(ConfigFile config) => config[new ConfigDefinition(KeySection, OpenKeyName)];

        private static void Fill(Rect area, Color color)
        {
            Color normalColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = normalColor;
        }

        private void Close()
        {
            _isOpen = false;
            _entryWaitingForKey = null;
            _closedFrame = Time.frameCount;
        }

        private void ReadNewKey()
        {
            if (ZInput.GetKeyDown(KeyCode.Escape, false))
            {
                _entryWaitingForKey = null;
                return;
            }

            _choosableKeys = _choosableKeys ?? FindChoosableKeys();
            KeyCode pressed = _choosableKeys.FirstOrDefault(key => ZInput.GetKeyDown(key, false));
            if (pressed != KeyCode.None)
            {
                _entryWaitingForKey.BoxedValue = pressed;
                _entryWaitingForKey = null;
            }
        }

        private static KeyCode[] FindChoosableKeys()
        {
            return Enum.GetValues(typeof(KeyCode)).Cast<KeyCode>()
                .Where(key => key > KeyCode.None && key < KeyCode.JoystickButton0 && key != KeyCode.Escape)
                .Where(key => key != KeyCode.Mouse0 && key != KeyCode.Mouse1)
                .Distinct()
                .Where(IsKnownToGame)
                .ToArray();
        }

        /// <summary>The game throws an exception for keys that its input system does not have.</summary>
        private static bool IsKnownToGame(KeyCode key)
        {
            try
            {
                ZInput.GetKey(key, false);
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is NullReferenceException || exception is KeyNotFoundException)
            {
                return false;
            }
        }

        private void DrawContent()
        {
            DrawTabs();
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            foreach (IGrouping<string, ConfigEntryBase> section in EntriesBySection())
            {
                GUILayout.Space(8f);
                GUILayout.Label($"<b><size=18>{section.Key.Substring(section.Key.IndexOf(' ') + 1)}</size></b>", RichLabel());
                foreach (ConfigEntryBase entry in section)
                {
                    DrawRow(entry);
                }
            }

            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset all to default", GUILayout.Height(RowHeight)))
            {
                ResetAll();
            }

            if (GUILayout.Button("Close", GUILayout.Height(RowHeight)))
            {
                Close();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawTabs()
        {
            List<KeyValuePair<string, ConfigFile>> tabs = SettingsTabs.InOrder;
            if (tabs.Count < 2)
            {
                return;
            }

            GUILayout.BeginHorizontal();
            foreach (KeyValuePair<string, ConfigFile> tab in tabs)
            {
                bool isChosen = tab.Value == _config;
                GUIStyle style = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, fontSize = 16 };
                Color color = isChosen ? new Color(1f, 0.85f, 0.35f).gamma : Color.white;
                foreach (GUIStyleState state in new[] { style.normal, style.hover, style.active, style.onNormal, style.onHover, style.onActive })
                {
                    state.textColor = color;
                }

                if (GUILayout.Toggle(isChosen, tab.Key, style, GUILayout.Height(TabHeight)) && !isChosen)
                {
                    _config = tab.Value;
                    _entryWaitingForKey = null;
                    _scrollPosition = Vector2.zero;
                }
            }

            GUILayout.EndHorizontal();
        }

        private IEnumerable<IGrouping<string, ConfigEntryBase>> EntriesBySection()
        {
            return VisibleKeys().Select(key => _config[key]).GroupBy(entry => entry.Definition.Section).OrderBy(section => section.Key);
        }

        private IEnumerable<ConfigDefinition> VisibleKeys() => _config.Keys.Where(key => !key.Section.StartsWith(InternalSectionStart, StringComparison.Ordinal));

        private void ResetAll()
        {
            _entryWaitingForKey = null;
            foreach (ConfigDefinition key in VisibleKeys().ToList())
            {
                _config[key].BoxedValue = _config[key].DefaultValue;
            }
        }

        private void DrawRow(ConfigEntryBase entry)
        {
            GUILayout.BeginHorizontal(GUILayout.MinHeight(RowHeight));
            GUILayout.Label(entry.Definition.Key, GUILayout.Width(NameWidth * 0.75f));
            DrawControl(entry);
            GUILayout.Space(12f);
            GUILayout.Label(entry.Description.Description, RichLabel());
            GUILayout.EndHorizontal();
        }

        private void DrawControl(ConfigEntryBase entry)
        {
            GUILayoutOption width = GUILayout.Width(ControlWidth);
            switch (entry.BoxedValue)
            {
                case KeyCode key:
                    DrawKeyButton(entry, key, width);
                    break;
                case bool isOn:
                    if (GUILayout.Button(isOn ? "On" : "Off", ColoredButton(isOn), width))
                    {
                        entry.BoxedValue = !isOn;
                    }

                    break;
                case int number:
                    AcceptableValueRange<int> wholeRange = (AcceptableValueRange<int>)entry.Description.AcceptableValues;
                    DrawSlider(number, wholeRange.MinValue, wholeRange.MaxValue, 1f, chosen => entry.BoxedValue = Mathf.RoundToInt(chosen));
                    break;
                case float number:
                    AcceptableValueRange<float> range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
                    DrawSlider(number, range.MinValue, range.MaxValue, 0.05f, chosen => entry.BoxedValue = chosen);
                    break;
                case Enum choice:
                    if (GUILayout.Button(choice.ToString(), width))
                    {
                        Array choices = Enum.GetValues(choice.GetType());
                        entry.BoxedValue = choices.GetValue((Array.IndexOf(choices, choice) + 1) % choices.Length);
                    }

                    break;
                default:
                    GUILayout.Label(entry.BoxedValue.ToString(), width);
                    break;
            }
        }

        private void DrawKeyButton(ConfigEntryBase entry, KeyCode key, GUILayoutOption width)
        {
            bool isWaiting = _entryWaitingForKey == entry;
            bool isUsedTwice = _config.Keys.Count(other => _config[other].BoxedValue is KeyCode otherKey && otherKey == key) > 1;
            string text = isWaiting ? "Press a key (Esc: cancel)" : key + (isUsedTwice ? "  (used twice!)" : string.Empty);
            if (GUILayout.Button(text, width))
            {
                _entryWaitingForKey = isWaiting ? null : entry;
            }
        }

        private static void DrawSlider(float value, float smallest, float largest, float step, Action<float> onChanged)
        {
            GUILayout.BeginVertical(GUILayout.Width(ControlWidth));
            GUILayout.Label(value.ToString("0.##"));
            float chosen = GUILayout.HorizontalSlider(value, smallest, largest);
            GUILayout.EndVertical();

            // Only when it moved: rounding an untouched value would change what is written in the file.
            if (Mathf.Abs(chosen - value) > step * 0.5f)
            {
                onChanged(Mathf.Clamp(Mathf.Round(chosen / step) * step, smallest, largest));
            }
        }

        private static GUIStyle RichLabel() => new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

        private static GUIStyle ColoredButton(bool isOn)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            Color color = isOn ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.5f, 0.45f).gamma;
            style.normal.textColor = color;
            style.hover.textColor = color;
            return style;
        }
    }
}
