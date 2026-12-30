using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>
    /// The game only tells players about things near them. So the computer of a guest, which can be the one that runs a town, asks the
    /// host for the mines far away and the veins below them.
    /// </summary>
    internal static class MineNews
    {
        private const string AskMessage = "RyfylkiAskMines";
        private const string CountMessage = "RyfylkiMineCount";

        /// <summary>The host looks for mines this long after a question.</summary>
        private const float SecondsToHelp = 60f;

        private static ZRoutedRpc s_network;
        private static float s_helpsUntil;

        /// <summary>True on the host while guests want to know the mines.</summary>
        public static bool IsAsked => Time.time < s_helpsUntil;

        /// <summary>How many mines the host knows. Null before the first answer.</summary>
        public static int? Count { get; private set; }

        public static void Update()
        {
            if (ZRoutedRpc.instance != s_network)
            {
                Connect();
            }
        }

        public static void Ask() => ZRoutedRpc.instance.InvokeRoutedRPC(AskMessage);

        /// <summary>Once for each world that is played.</summary>
        private static void Connect()
        {
            s_network = ZRoutedRpc.instance;
            s_helpsUntil = 0f;
            Count = null;
            if (s_network != null)
            {
                s_network.Register(AskMessage, OnAsked);
                s_network.Register<int>(CountMessage, OnCount);
            }
        }

        private static void OnAsked(long sender)
        {
            if (!ZNet.instance.IsServer())
            {
                return;
            }

            s_helpsUntil = Time.time + SecondsToHelp;
            if (MineList.IsComplete)
            {
                List<MineSite> sites = MineList.All.ToList();
                sites.SelectMany(site => site.DataIds).ToList().ForEach(id => ZDOMan.instance.ForceSendZDO(sender, id));
                ZRoutedRpc.instance.InvokeRoutedRPC(sender, CountMessage, sites.Count);
            }
        }

        private static void OnCount(long sender, int count)
        {
            if (!ZNet.instance.IsServer())
            {
                Count = count;
            }
        }
    }
}
