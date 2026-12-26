using System.Collections.Generic;

namespace RyfylkiCreative.InGame
{
    /// <summary>One way to get an item.</summary>
    internal sealed class ItemSource
    {
        public ItemSource(string description)
        {
            Description = description;
        }

        public string Description { get; }

        /// <summary>The IDs of the needed items, and how many.</summary>
        public List<KeyValuePair<string, int>> Ingredients { get; } = new List<KeyValuePair<string, int>>();

        public ItemSource With(ItemDrop ingredient, int amount)
        {
            if (ingredient != null && amount > 0)
            {
                Ingredients.Add(new KeyValuePair<string, int>(ingredient.gameObject.name, amount));
            }

            return this;
        }
    }
}
