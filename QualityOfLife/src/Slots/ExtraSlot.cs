using System;
using BepInEx.Configuration;
using UnityEngine;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>A place in the inventory that only takes some items.</summary>
    internal sealed class ExtraSlot
    {
        private readonly Func<bool> _isOn;
        private readonly Func<ItemDrop.ItemData, bool> _accepts;
        private readonly string _name;

        public ExtraSlot(Vector2i place, string name, Func<bool> isOn, Func<ItemDrop.ItemData, bool> accepts, bool isArmour = false, ConfigEntry<KeyCode> key = null, bool isForArrows = false)
        {
            Place = place;
            _name = name;
            _isOn = isOn;
            _accepts = accepts;
            IsArmour = isArmour;
            Key = key;
            IsForArrows = isForArrows;
        }

        /// <summary>The row counts from the first extra row.</summary>
        public Vector2i Place { get; }

        public bool IsArmour { get; }

        public ConfigEntry<KeyCode> Key { get; }

        public bool IsForArrows { get; }

        public bool IsOn => _isOn();

        public string Label => Key == null ? _name : $"{_name}\n{Key.Value}";

        public bool Accepts(ItemDrop.ItemData item) => IsOn && _accepts(item);
    }
}
