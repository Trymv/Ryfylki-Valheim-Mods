using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace Ryfylki.Shared
{
    /// <summary>
    /// A window with every setting: keys, features that can be turned off, and numbers. Each Ryfylki mod has a tab in it,
    /// each section is a category on the left, and the search field looks through all mods. A click on a heading closes the category.
    /// </summary>
    internal sealed class SettingsMenu : IDisposable
    {
        /// <summary>A tag for decimal numbers that are written instead of chosen with a slider.</summary>
        public const string TypedNumber = "RyfylkiTypedNumber";

        private const float WindowWidth = 1060f;
        private const float WindowHeight = 860f;
        private const float RowHeight = 34f;
        private const float NameWidth = 270f;
        private const float ControlWidth = 230f;
        private const float DesignHeight = 1080f;
        private const int WindowId = 740311;

        private const string KeySection = "1. Keys";
        private const string OpenKeyName = "Settings menu";
        private const string InternalSection = "9. Internal";
        private const string ClosedName = "Closed categories";
        private const char ClosedSeparator = '|';
        private const string SearchFieldName = "RyfylkiSettingsSearch";
        private const string EverySection = "Everything";
        private const float CategoryWidth = 220f;
        private const float TabHeight = 38f;

        private readonly ConfigFile _ownConfig;
        private readonly string _modName;
        private readonly Func<Player, bool> _canTakeInput;
        private ConfigFile _config;
        private ConfigEntryBase _entryWaitingForKey;
        private ConfigEntryBase _entryWithTypedText;
        private string _typedText = string.Empty;
        private KeyCode[] _choosableKeys;
        private Vector2 _scrollPosition;
        private string _chosenSection = EverySection;
        private string _searchText = string.Empty;
        private bool _isTyping;

        /// <summary>Closed among the search results. A new search opens all, or it would look as if nothing was found.</summary>
        private readonly HashSet<string> _closedWhileSearching = new HashSet<string>();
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
                if (_isOpen)
                {
                    Close();
                }

                return;
            }

            if (_entryWaitingForKey != null)
            {
                ReadNewKey();
            }
            else if (_isOpen && (ZInput.GetKeyDown(KeyCode.Escape, false) || (!_isTyping && IsPressingOpenKey())))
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
            _isTyping = false;
            _entryWaitingForKey = null;
            _closedFrame = Time.frameCount;

            // Otherwise the search field keeps the keyboard, and other windows think that the player is still typing.
            GUIUtility.keyboardControl = 0;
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
            TextFieldKeys.LeaveFieldOnEnter();
            DrawTabs();
            DrawSearchField();
            DrawServerNote();
            GUILayout.BeginHorizontal();
            if (!IsSearching)
            {
                DrawCategories();
            }

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            DrawSections(IsSearching ? FoundSections() : ChosenSections());
            GUILayout.EndScrollView();
            GUILayout.EndHorizontal();
            DrawButtonsBelow();
        }

        private bool IsSearching => _searchText.Trim().Length > 0;

        private void DrawSearchField()
        {
            GUILayout.BeginHorizontal(GUILayout.Height(RowHeight));
            GUILayout.Label("Search all settings", GUILayout.Width(CategoryWidth * 0.6f));
            GUI.SetNextControlName(SearchFieldName);
            string newText = GUILayout.TextField(_searchText, GUILayout.Height(RowHeight - 6f));
            if (newText != _searchText)
            {
                _searchText = newText;
                _closedWhileSearching.Clear();
            }

            _isTyping = GUIUtility.keyboardControl != 0;
            if (GUILayout.Button("Clear", GUILayout.Width(80f), GUILayout.Height(RowHeight - 6f)))
            {
                _searchText = string.Empty;
                GUI.FocusControl(null);
            }

            GUILayout.EndHorizontal();
        }

        private void DrawServerNote()
        {
            bool isShown = SettingsTabs.InOrder.Exists(tab => (IsSearching || tab.Value == _config) && SettingsTabs.HasLocked(tab.Value));
            if (isShown)
            {
                GUILayout.Label("<color=#ffd95a>You play on a server. The grey settings show what the server uses, and only the server can change them. Your own come back when you leave.</color>", RichLabel());
            }
        }

        private void DrawCategories()
        {
            GUILayout.BeginVertical(GUILayout.Width(CategoryWidth));
            DrawCategoryButton(EverySection, EverySection);
            foreach (string section in SectionsOf(_config).Select(section => section.Key))
            {
                DrawCategoryButton(section, NameWithoutNumber(section));
            }

            GUILayout.EndVertical();
        }

        private void DrawCategoryButton(string section, string text)
        {
            bool isChosen = section == _chosenSection;
            if (GUILayout.Toggle(isChosen, text, ChoiceButton(isChosen, 14), GUILayout.Height(RowHeight)) && !isChosen)
            {
                _chosenSection = section;
                _entryWaitingForKey = null;
                _scrollPosition = Vector2.zero;
            }
        }

        private List<Section> ChosenSections()
        {
            return SectionsOf(_config).Where(section => _chosenSection == EverySection || section.Key == _chosenSection)
                .Select(section => new Section(_config, section.Key, NameWithoutNumber(section.Key), section.ToList())).ToList();
        }

        private List<Section> FoundSections()
        {
            string[] words = _searchText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return SettingsTabs.InOrder
                .SelectMany(tab => SectionsOf(tab.Value).Select(section => new Section(
                    tab.Value, section.Key, $"{tab.Key} - {NameWithoutNumber(section.Key)}", section.Where(entry => HasAllWords(entry, words)).ToList())))
                .Where(section => section.Entries.Count > 0).ToList();
        }

        private static bool HasAllWords(ConfigEntryBase entry, string[] words)
        {
            string text = $"{entry.Definition.Section} {entry.Definition.Key} {entry.Description.Description}";
            return words.All(word => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string NameWithoutNumber(string section) => section.Substring(section.IndexOf(' ') + 1);

        private void DrawSections(List<Section> sections)
        {
            if (sections.Count == 0)
            {
                GUILayout.Label("No setting has these words.");
            }

            // One chosen category is always open, as closing it would leave an empty window.
            bool canClose = IsSearching || _chosenSection == EverySection;
            if (canClose && sections.Count > 1)
            {
                DrawOpenAndCloseAll(sections);
            }

            foreach (Section section in sections)
            {
                GUILayout.Space(8f);
                bool isOpen = !canClose || !IsClosed(section);
                DrawHeading(section, isOpen, canClose);
                if (isOpen)
                {
                    section.Entries.ForEach(DrawRow);
                }
            }
        }

        private void DrawOpenAndCloseAll(List<Section> sections)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Open all categories"))
            {
                sections.ForEach(section => SetClosed(section, false));
            }

            if (GUILayout.Button("Close all categories"))
            {
                sections.ForEach(section => SetClosed(section, true));
            }

            GUILayout.EndHorizontal();
        }

        private void DrawHeading(Section section, bool isOpen, bool canClose)
        {
            if (!canClose)
            {
                GUILayout.Label($"<b><size=18>{section.Title}</size></b>", RichLabel());
                return;
            }

            GUIStyle style = new GUIStyle(GUI.skin.button) { richText = true, alignment = TextAnchor.MiddleLeft };
            if (GUILayout.Button($"<b><size=18>{(isOpen ? "-" : "+")}  {section.Title}</size></b>", style, GUILayout.Height(RowHeight)))
            {
                SetClosed(section, isOpen);
                _entryWaitingForKey = null;
            }
        }

        private bool IsClosed(Section section) => IsSearching ? _closedWhileSearching.Contains(section.Title) : ClosedIn(section.Config).Contains(section.Name);

        private void SetClosed(Section section, bool isClosed)
        {
            HashSet<string> closed = IsSearching ? _closedWhileSearching : ClosedIn(section.Config);
            string name = IsSearching ? section.Title : section.Name;
            bool isChanged = isClosed ? closed.Add(name) : closed.Remove(name);
            if (isChanged && !IsSearching)
            {
                ClosedEntryOf(section.Config).Value = string.Join(ClosedSeparator.ToString(), closed);
            }
        }

        private static HashSet<string> ClosedIn(ConfigFile config)
        {
            return new HashSet<string>(ClosedEntryOf(config).Value.Split(new[] { ClosedSeparator }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static ConfigEntry<string> ClosedEntryOf(ConfigFile config) => config.Bind(InternalSection, ClosedName, string.Empty, "Remembers what you closed in the settings window.");

        private void DrawButtonsBelow()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset this mod to default", GUILayout.Height(RowHeight)))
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
                if (GUILayout.Toggle(isChosen, tab.Key, ChoiceButton(isChosen, 16), GUILayout.Height(TabHeight)) && !isChosen)
                {
                    _config = tab.Value;
                    _chosenSection = EverySection;
                    _searchText = string.Empty;
                    _entryWaitingForKey = null;
                    _scrollPosition = Vector2.zero;
                }
            }

            GUILayout.EndHorizontal();
        }

        private static IEnumerable<IGrouping<string, ConfigEntryBase>> SectionsOf(ConfigFile config)
        {
            return VisibleKeysOf(config).Select(key => config[key]).GroupBy(entry => entry.Definition.Section).OrderBy(section => section.Key, StringComparer.Ordinal);
        }

        private static IEnumerable<ConfigDefinition> VisibleKeysOf(ConfigFile config) => config.Keys.Where(key => key.Section != InternalSection);

        private void ResetAll()
        {
            _entryWaitingForKey = null;
            foreach (ConfigDefinition key in VisibleKeysOf(_config).Where(key => !SettingsTabs.IsLocked(_config[key])).ToList())
            {
                _config[key].BoxedValue = _config[key].DefaultValue;
            }
        }

        private void DrawRow(ConfigEntryBase entry)
        {
            GUILayout.BeginHorizontal(GUILayout.MinHeight(RowHeight));
            GUILayout.Label(entry.Definition.Key, GUILayout.Width(NameWidth * 0.75f));
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !SettingsTabs.IsLocked(entry);
            DrawControl(entry);
            GUI.enabled = wasEnabled;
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
                case float number when entry.Description.Tags.Contains(TypedNumber):
                    DrawNumberField(entry, number, width);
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
                case string text:
                    string typed = GUILayout.TextField(text, width);
                    if (typed != text)
                    {
                        entry.BoxedValue = typed;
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
            bool isUsedTwice = entry.ConfigFile.Keys.Count(other => entry.ConfigFile[other].BoxedValue is KeyCode otherKey && otherKey == key) > 1;
            string text = isWaiting ? "Press a key (Esc: cancel)" : key + (isUsedTwice ? "  (used twice!)" : string.Empty);
            if (GUILayout.Button(text, width))
            {
                _entryWaitingForKey = isWaiting ? null : entry;
            }
        }

        /// <summary>Shows what was typed while you write, because "1." or an empty field is not a number yet.</summary>
        private void DrawNumberField(ConfigEntryBase entry, float number, GUILayoutOption width)
        {
            string fieldName = $"{entry.Definition.Section}.{entry.Definition.Key}";
            bool isWriting = _entryWithTypedText == entry && GUI.GetNameOfFocusedControl() == fieldName;
            string text = isWriting ? _typedText : number.ToString("0.##", CultureInfo.InvariantCulture);
            GUI.SetNextControlName(fieldName);
            string typed = GUILayout.TextField(text, width);
            if (typed == text)
            {
                return;
            }

            _entryWithTypedText = entry;
            _typedText = typed;
            if (float.TryParse(typed.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float written))
            {
                entry.BoxedValue = entry.Description.AcceptableValues?.Clamp(written) ?? written;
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

        private static GUIStyle ChoiceButton(bool isChosen, int fontSize)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, fontSize = fontSize };
            Color color = isChosen ? new Color(1f, 0.85f, 0.35f).gamma : Color.white;
            foreach (GUIStyleState state in new[] { style.normal, style.hover, style.active, style.onNormal, style.onHover, style.onActive })
            {
                state.textColor = color;
            }

            return style;
        }

        private static GUIStyle ColoredButton(bool isOn)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            Color color = isOn ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.5f, 0.45f).gamma;
            style.normal.textColor = color;
            style.hover.textColor = color;
            return style;
        }

        private sealed class Section
        {
            public Section(ConfigFile config, string name, string title, List<ConfigEntryBase> entries)
            {
                Config = config;
                Name = name;
                Title = title;
                Entries = entries;
            }

            public ConfigFile Config { get; }

            public string Name { get; }

            public string Title { get; }

            public List<ConfigEntryBase> Entries { get; }
        }
    }
}
