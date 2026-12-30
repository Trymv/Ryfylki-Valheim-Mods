using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiUI.Common
{
    /// <summary>Pictures that the game has loaded for its own windows.</summary>
    internal static class GameSprites
    {
        private static readonly Dictionary<string, Sprite> s_known = new Dictionary<string, Sprite>();

        /// <summary>Null when an update of the game took the picture away.</summary>
        public static Sprite Find(string name)
        {
            // Looks through everything that is loaded, so once for each name and again only when the picture was unloaded.
            if (!s_known.TryGetValue(name, out Sprite sprite) || (sprite == null && !ReferenceEquals(sprite, null)))
            {
                sprite = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(candidate => candidate.name == name);
                s_known[name] = sprite;
                if (sprite == null)
                {
                    UiPlugin.Log.LogWarning($"The game has no picture named {name}.");
                }
            }

            return sprite;
        }
    }
}
