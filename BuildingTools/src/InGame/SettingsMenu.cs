using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>A window with every setting of the mod: keys, features that can be turned off, and numbers.</summary>
    internal sealed class SettingsMenu
    {
        private const float WindowWidth = 760f;
        private const float WindowHeight = 860f;
        private const float RowHeight = 34f;
        private const float NameWidth = 270f;
        private const float ControlWidth = 230f;
        private const float DesignHeight = 1080f;
        private const int WindowId = 740311;

        private readonly ConfigFile _config;
        private readonly ConfigEntry<KeyCode> _openKey;
        private ConfigEntryBase _entryWaitingForKey;
        private KeyCode[] _choosableKeys;
        private Vector2 _scrollPosition;
        private bool _isOpen;
        private int _closedFrame = -1;

        public SettingsMenu(ConfigFile config, ConfigEntry<KeyCode> openKey)
        {
            _config = config;
            _openKey = openKey;
        }

        /// <summary>
        /// True while the game should ignore the player's keys. It lasts one frame longer than the window, or the
        /// Escape key that closes the window would open the game's own menu as well.
        /// </summary>
        public bool IsBlockingInput => _isOpen || (_closedFrame >= 0 && Time.frameCount <= _closedFrame + 1);

        public void HandleKeys()
        {
            if (Player.m_localPlayer == null)
            {
                _isOpen = false;
                _entryWaitingForKey = null;
                return;
            }

            if (_entryWaitingForKey != null)
            {
                ReadNewKey();
            }
            else if (_isOpen && (ZInput.GetKeyDown(KeyCode.Escape, false) || ZInput.GetKeyDown(_openKey.Value, false)))
            {
                Close();
            }
            else if (!_isOpen && ZInput.GetKeyDown(_openKey.Value, false) && FillController.CanTakeInput(Player.m_localPlayer))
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
            GuiPainter.Fill(area, new Color(0.08f, 0.07f, 0.06f, 0.96f));
            GUI.Window(WindowId, area, _ => DrawContent(), BuildingToolsPlugin.PluginName);
            GUI.matrix = normalMatrix;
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

        private IEnumerable<IGrouping<string, ConfigEntryBase>> EntriesBySection()
        {
            return _config.Keys.Where(key => !key.Section.StartsWith("9")).Select(key => _config[key]).GroupBy(entry => entry.Definition.Section).OrderBy(section => section.Key);
        }

        private void ResetAll()
        {
            _entryWaitingForKey = null;
            foreach (ConfigDefinition key in _config.Keys.ToList())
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
            Color color = isOn ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.55f, 0.5f);
            style.normal.textColor = color;
            style.hover.textColor = color;
            return style;
        }
    }
}
