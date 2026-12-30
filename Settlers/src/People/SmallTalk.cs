using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>What settlers say to each other. Only shown on the computer that moves them.</summary>
    internal static class SmallTalk
    {
        private const float SecondsToRead = 4f;
        private const float HearingDistance = 12f;

        private static readonly string[] s_lines =
        {
            "Nice weather today.",
            "Did you hear the wolves last night?",
            "The walls look strong.",
            "I could eat a whole boar.",
            "My bed is far too hard.",
            "One more mug of mead, and I'll sing.",
            "They say there is gold under the hills.",
            "I saw a troll once. It was this big!",
            "Have you seen my socks?",
            "{0} works us hard.",
            "I'd like a house by the sea.",
            "Somebody left the gate open again.",
            "{0} knows how to build a hall.",
            "I would follow {0} into battle.",
        };

        /// <summary>Movements of the player that end by themselves.</summary>
        private static readonly string[] s_gestures = { "emote_nonono", "emote_thumbsup", "emote_shrug", "emote_laugh", "emote_comehere" };

        public static void Say(SettlerBody speaker)
        {
            if (Chat.instance != null && Hud.instance != null)
            {
                Chat.instance.SetNpcText(speaker.gameObject, Vector3.up * 2.1f, HearingDistance, SecondsToRead, string.Empty, string.Format(s_lines[Random.Range(0, s_lines.Length)], TitleOf(speaker)), false);
            }

            speaker.PlayAnimation(s_gestures[Random.Range(0, s_gestures.Length)]);
        }

        /// <summary>What the settlers call the player: more in a larger town.</summary>
        private static string TitleOf(SettlerBody speaker) => Titles.For(Cities.FindTown(speaker.TableId)?.Record.Level ?? 1);
    }
}
