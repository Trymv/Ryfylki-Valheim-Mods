using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>Turns the cheats on and off for the player at this PC.</summary>
    internal sealed class PlayerCheats
    {
        private const float SpeedStep = 1.25f;
        private const int NormalFlyingSpeed = 20;
        private const string RememberedKeyStart = "RyfylkiCreative_CheatsOn_";

        private readonly CreativeSettings _options;
        private readonly WorldControl _world;
        private readonly Dictionary<ItemDrop.ItemData, float> _durabilities = new Dictionary<ItemDrop.ItemData, float>();
        private readonly HashSet<ConfigEntry<bool>> _applied = new HashSet<ConfigEntry<bool>>();
        private Player _player;
        private bool _isSwitchedOn;
        private bool _hasCheckedStart;

        public PlayerCheats(CreativeSettings options, WorldControl world)
        {
            _options = options;
            _world = world;
        }

        public bool IsOn => _isSwitchedOn && _world.IsAllowed && Player.m_localPlayer != null;

        /// <summary>The game marks characters that use its own cheats as well, and asks first.</summary>
        public static bool NeedsConfirmation => !Game.instance.GetPlayerProfile().m_usedCheats && !PlayerProfile.s_bypassCheatChecks;

        public bool Has(ConfigEntry<bool> cheat) => cheat.Value && IsOn;

        public bool Has(Character character, ConfigEntry<bool> cheat) => character == Player.m_localPlayer && Has(cheat);

        public void Switch(bool isOn)
        {
            _isSwitchedOn = isOn && _world.IsAllowed;
            if (_isSwitchedOn && !PlayerProfile.s_bypassCheatChecks)
            {
                Game.instance.GetPlayerProfile().m_usedCheats = true;
            }

            RememberChoice(Player.m_localPlayer);
            Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, _isSwitchedOn ? "Cheats are on" : "Cheats are off");
        }

        public void OnWorldStarted()
        {
            _isSwitchedOn = false;
            _hasCheckedStart = false;
            _options.IsFlying.Value = false;
        }

        public void Update()
        {
            Player player = Player.m_localPlayer;
            if (player == null || GameAccess.SavedData(player) == null)
            {
                return;
            }

            if (player != _player)
            {
                _player = player;
                _applied.Clear();
                _durabilities.Clear();
            }

            StartIfRemembered(player);
            ReadKeys(player);
            Apply(player);
            KeepItemsWhole(player);
            if (Has(_options.HasNoPowerCooldown))
            {
                player.m_guardianPowerCooldown = 0f;
            }
        }

        /// <summary>Saved with the character for each world, so cheats never start by themselves in a world where you play without them.</summary>
        private void RememberChoice(Player player)
        {
            if (_isSwitchedOn)
            {
                player.m_customData[RememberedKey()] = bool.TrueString;
            }
            else
            {
                player.m_customData.Remove(RememberedKey());
            }
        }

        private static string RememberedKey() => RememberedKeyStart + ZNet.instance.GetWorldUID().ToString(CultureInfo.InvariantCulture);

        private void StartIfRemembered(Player player)
        {
            if (_hasCheckedStart || !_world.IsAllowed)
            {
                return;
            }

            _hasCheckedStart = true;
            if (_options.RemembersCheats.Value && !NeedsConfirmation && player.m_customData.ContainsKey(RememberedKey()))
            {
                Switch(true);
            }
        }

        private void ReadKeys(Player player)
        {
            if (!IsOn || !GameAccess.CanTakeInput(player))
            {
                return;
            }

            if (ZInput.GetKeyDown(_options.FlyKey.Value, false))
            {
                _options.IsFlying.Value = !_options.IsFlying.Value;
                player.Message(MessageHud.MessageType.TopLeft, _options.IsFlying.Value ? $"Flying, {DescribeSpeed()}" : "Stopped flying");
            }

            if (ZInput.GetKeyDown(_options.FasterKey.Value, false))
            {
                ChangeSpeed(player, SpeedStep);
            }

            if (ZInput.GetKeyDown(_options.SlowerKey.Value, false))
            {
                ChangeSpeed(player, 1f / SpeedStep);
            }
        }

        private void ChangeSpeed(Player player, float factor)
        {
            float speed = Mathf.Round(_options.FlyingSpeed.Value * factor);
            if (Mathf.Approximately(speed, _options.FlyingSpeed.Value))
            {
                // Rounding would keep low speeds where they are.
                speed += factor > 1f ? 1f : -1f;
            }

            _options.FlyingSpeed.Value = Mathf.Clamp(speed, CreativeSettings.SlowestFlying, CreativeSettings.FastestFlying);
            player.Message(MessageHud.MessageType.TopLeft, "Flying speed: " + DescribeSpeed());
        }

        private string DescribeSpeed() => $"{_options.FlyingSpeed.Value:0} m/s";

        /// <summary>Only writes to the game when something changed, so the game's own commands still work without cheats.</summary>
        private void Apply(Player player)
        {
            if (HasChanged(_options.HasFreeBuilding, out bool isFree))
            {
                player.SetNoPlacementCost(isFree);
            }

            if (HasChanged(_options.HasGodMode, out bool isGod))
            {
                player.SetGodMode(isGod);
            }

            if (HasChanged(_options.IsIgnoredByEnemies, out bool isIgnored))
            {
                player.SetGhostMode(isIgnored);
                GameAccess.SavedData(player).Set(MonsterPeace.IgnoredPlayerKey, isIgnored);
            }

            if (HasChanged(_options.IsFlying, out bool isFlying))
            {
                GameAccess.IsFlying(player) = isFlying;
                GameAccess.SavedData(player).Set(ZDOVars.s_debugFly, isFlying);
                Character.m_debugFlySpeed = NormalFlyingSpeed;
            }

            if (isFlying)
            {
                Character.m_debugFlySpeed = Mathf.RoundToInt(_options.FlyingSpeed.Value);
            }

            ApplyWalls(player, isFlying);
        }

        private bool HasChanged(ConfigEntry<bool> cheat, out bool isWanted)
        {
            isWanted = Has(cheat);
            return isWanted ? _applied.Add(cheat) : _applied.Remove(cheat);
        }

        private void ApplyWalls(Player player, bool isFlying)
        {
            bool canPassWalls = isFlying && _options.CanFlyThroughWalls.Value;
            bool hasChanged = canPassWalls ? _applied.Add(_options.CanFlyThroughWalls) : _applied.Remove(_options.CanFlyThroughWalls);
            if (hasChanged)
            {
                GameAccess.Body(player).detectCollisions = !canPassWalls;
            }
        }

        /// <summary>Many places in the game wear items down, so the wear is taken back here instead.</summary>
        private void KeepItemsWhole(Player player)
        {
            if (!Has(_options.HasNoItemWear))
            {
                _durabilities.Clear();
                return;
            }

            List<ItemDrop.ItemData> equipped = player.GetInventory().GetAllItems().Where(item => item.m_equipped).ToList();
            foreach (ItemDrop.ItemData item in equipped)
            {
                if (_durabilities.TryGetValue(item, out float durability) && item.m_durability < durability)
                {
                    item.m_durability = durability;
                }
            }

            _durabilities.Clear();
            foreach (ItemDrop.ItemData item in equipped)
            {
                _durabilities[item] = item.m_durability;
            }
        }
    }
}
