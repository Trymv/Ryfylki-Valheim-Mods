using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace Ryfylki.Shared
{
    /// <summary>
    /// On a server of somebody else, the settings of the server count. They are shown in the window but cannot be changed, and the
    /// player's own settings come back afterwards. The player's own file is never changed by this.
    /// </summary>
    internal sealed class ServerSettings : IDisposable
    {
        /// <summary>Put this among the tags of a setting that every player chooses alone. Keys are always like that.</summary>
        public const string OwnChoice = "RyfylkiOwnChoice";

        private const string InternalSection = "9. Internal";
        private const float SecondsBetweenQuestions = 5f;
        private const float SecondsBeforeSending = 0.5f;
        private const int MostQuestions = 6;
        private const int MostSettings = 1000;

        private readonly string _askName;
        private readonly string _answerName;
        private readonly ConfigFile _config;
        private readonly ManualLogSource _log;
        private readonly Action _onValuesChanged;
        private readonly Dictionary<ConfigEntryBase, string> _ownValues = new Dictionary<ConfigEntryBase, string>();
        private readonly bool _savesNormally;
        private ZRoutedRpc _network;
        private float _nextQuestion;
        private int _questions;
        private float _sendTime = float.MaxValue;

        public ServerSettings(string modId, ConfigFile config, ManualLogSource log, Action onValuesChanged)
        {
            _askName = modId + ".AskSettings";
            _answerName = modId + ".Settings";
            ServerMessages.Add(_answerName);
            _config = config;
            _log = log;
            _onValuesChanged = onValuesChanged;
            _savesNormally = config.SaveOnConfigSet;
            config.SettingChanged += OnSettingChanged;
        }

        private static bool IsServer => ZNet.instance != null && ZNet.instance.IsServer();

        /// <summary>Must be called in every frame, also in the main menu and on a server without a player.</summary>
        public void Update()
        {
            if (ZNet.instance == null || ZRoutedRpc.instance == null)
            {
                Leave();
                return;
            }

            if (_network != ZRoutedRpc.instance)
            {
                Join();
            }

            if (!IsServer)
            {
                AskServer();
            }
            else if (Time.unscaledTime >= _sendTime)
            {
                _sendTime = float.MaxValue;
                ZNet.instance.GetPeers().Where(peer => peer.IsReady()).ToList().ForEach(peer => SendTo(peer.m_uid));
            }
        }

        public void Dispose()
        {
            Leave();
            _config.SettingChanged -= OnSettingChanged;
        }

        private static bool IsShared(ConfigEntryBase entry)
        {
            return entry.SettingType != typeof(KeyCode) && entry.Definition.Section != InternalSection && !entry.Description.Tags.Contains(OwnChoice);
        }

        private void Join()
        {
            Leave();
            _network = ZRoutedRpc.instance;
            _network.Register(_askName, OnAsked);
            _network.Register<ZPackage>(_answerName, OnAnswered);
        }

        private void Leave()
        {
            _network = null;
            _questions = 0;
            _nextQuestion = 0f;
            _sendTime = float.MaxValue;
            if (_ownValues.Count > 0)
            {
                TakeBackOwnValues();
            }
        }

        /// <summary>A server without the mod does not answer. Then the player's own settings count.</summary>
        private void AskServer()
        {
            ZNetPeer server = ZNet.instance.GetServerPeer();
            if (_ownValues.Count > 0 || _questions >= MostQuestions || Time.unscaledTime < _nextQuestion || server == null || !server.IsReady())
            {
                return;
            }

            _questions++;
            _nextQuestion = Time.unscaledTime + SecondsBetweenQuestions;
            _network.InvokeRoutedRPC(server.m_uid, _askName);
        }

        private void OnAsked(long sender)
        {
            if (IsServer)
            {
                SendTo(sender);
            }
        }

        private void SendTo(long player)
        {
            List<ConfigEntryBase> entries = _config.Keys.Select(key => _config[key]).Where(IsShared).ToList();
            ZPackage package = new ZPackage();
            package.Write(entries.Count);
            foreach (ConfigEntryBase entry in entries)
            {
                package.Write(entry.Definition.Section);
                package.Write(entry.Definition.Key);
                package.Write(entry.GetSerializedValue());
            }

            _network.InvokeRoutedRPC(player, _answerName, package);
        }

        private void OnAnswered(long sender, ZPackage package)
        {
            ZNetPeer server = ZNet.instance == null ? null : ZNet.instance.GetServerPeer();
            if (IsServer || server == null || sender != server.m_uid)
            {
                return;
            }

            bool isFirst = _ownValues.Count == 0;
            try
            {
                int amount = Mathf.Min(package.ReadInt(), MostSettings);
                for (int i = 0; i < amount; i++)
                {
                    Use(new ConfigDefinition(package.ReadString(), package.ReadString()), package.ReadString());
                }
            }
            finally
            {
                SettingsTabs.Lock(_ownValues.Keys);
            }

            _onValuesChanged();
            if (isFirst)
            {
                _log.LogInfo($"This server decides {_ownValues.Count} settings. Your own come back when you leave.");
            }
        }

        /// <summary>The server may have another version of the mod, with settings that do not exist here.</summary>
        private void Use(ConfigDefinition name, string value)
        {
            if (!_config.ContainsKey(name) || !IsShared(_config[name]))
            {
                return;
            }

            ConfigEntryBase entry = _config[name];
            if (!_ownValues.ContainsKey(entry))
            {
                _config.SaveOnConfigSet = false;
                _ownValues.Add(entry, entry.GetSerializedValue());
            }

            entry.SetSerializedValue(value);
        }

        private void TakeBackOwnValues()
        {
            SettingsTabs.Unlock(_ownValues.Keys);
            foreach (KeyValuePair<ConfigEntryBase, string> own in _ownValues)
            {
                own.Key.SetSerializedValue(own.Value);
            }

            _ownValues.Clear();
            _config.SaveOnConfigSet = _savesNormally;

            // Keys and other own choices may have been changed on the server, and those were not saved there.
            _config.Save();
            _onValuesChanged();
        }

        /// <summary>Waits a little, because a slider changes many times while it is pulled.</summary>
        private void OnSettingChanged(object sender, SettingChangedEventArgs change)
        {
            if (IsServer && IsShared(change.ChangedSetting))
            {
                _sendTime = Time.unscaledTime + SecondsBeforeSending;
            }
        }
    }
}
