using UnityEngine;

namespace RyfylkiSettlers.Common
{
    /// <summary>Remembers that Escape did something in this mod, so it does not open the menu of the game too.</summary>
    internal static class EscapeKey
    {
        private static int s_usedFrame = -10;

        public static bool IsUsed => Time.frameCount <= s_usedFrame + 1;

        public static void Use() => s_usedFrame = Time.frameCount;
    }
}
