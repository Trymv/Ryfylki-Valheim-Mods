using RyfylkiSettlers.Common;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>A low tone for orders without a fight, a higher one for the others. Only heard on the own computer.</summary>
    internal static class HornSound
    {
        private const float Volume = 0.8f;

        private static AudioClip s_low;
        private static AudioClip s_high;

        public static void Play(Player player, bool isLow)
        {
            s_low = s_low != null ? s_low : Make("low horn", 116f, 1.7f);
            s_high = s_high != null ? s_high : Make("high horn", 174f, 1.2f);
            AudioSource.PlayClipAtPoint(isLow ? s_low : s_high, player.GetHeadPoint(), Volume * AudioMan.GetSFXVolume());
        }

        private static AudioClip Make(string name, float frequency, float seconds) => ToneClip.Make(name, HornTone.Make(frequency, seconds, ToneClip.SamplesEachSecond));
    }
}
