using System.Collections.Generic;
using HarmonyLib;

namespace Ryfylki.Shared
{
    /// <summary>
    /// Messages that only the server may send. The sender in a message is written by the PC it came from and can be false, so
    /// the server throws these messages away when they come from a player, instead of passing them on.
    /// </summary>
    internal static class ServerMessages
    {
        private static readonly HashSet<int> s_hashes = new HashSet<int>();

        public static void Add(string messageName) => s_hashes.Add(messageName.GetStableHashCode());

        /// <summary>Reads the start of the message in the same order as the game, and goes back so the game can read it too.</summary>
        private static bool IsServerMessage(ZPackage message)
        {
            int start = message.GetPos();
            message.ReadLong();
            message.ReadLong();
            message.ReadLong();
            message.ReadZDOID();
            int hash = message.ReadInt();
            message.SetPos(start);
            return s_hashes.Contains(hash);
        }

        [HarmonyPatch(typeof(ZRoutedRpc), "RPC_RoutedRPC")]
        internal static class RefuseFromPlayersPatch
        {
            private static bool Prefix(ZPackage pkg) => !ZNet.instance.IsServer() || !IsServerMessage(pkg);
        }
    }
}
