using System;
using Ryfylki.Shared;

namespace RyfylkiUI.Sheet
{
    /// <summary>One line in the list of attributes. The value comes from another mod if one offers it, and otherwise from the game.</summary>
    internal sealed class AttributeRow
    {
        private readonly string _link;
        private readonly Func<Player, string> _ownValue;

        public AttributeRow(string name, string key, Func<Player, string> ownValue = null, bool isHeading = false)
        {
            Name = name;
            _link = ModLinks.Attribute + key;
            _ownValue = ownValue;
            IsHeading = isHeading;
        }

        public string Name { get; }

        /// <summary>Stands above the lines that follow it, and only shows when one of them does.</summary>
        public bool IsHeading { get; }

        /// <summary>Null when neither the game nor another mod knows this attribute.</summary>
        public string FindValue(Player player) => ModLinks.Find<Func<string>>(_link)?.Invoke() ?? _ownValue?.Invoke(player);
    }
}
