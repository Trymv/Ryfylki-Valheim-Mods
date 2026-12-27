using HarmonyLib;

namespace RyfylkiCreative.InGame
{
    /// <summary>
    /// Finds out who really sent a message to the server. The sender in the message, and also the ID of a player, are written by
    /// the PC of that player and can be false. The connection it came through, and the account behind it, cannot.
    /// </summary>
    internal static class MessageOrigin
    {
        /// <summary>Null while the game does not handle a message from another PC.</summary>
        internal static ZRpc Connection { get; set; }

        /// <summary>False when the message came from this PC itself, so from the host.</summary>
        public static bool IsOtherPlayer => Connection != null;

        /// <summary>Null when the player has just left.</summary>
        public static ZNetPeer FindPlayer() => ZNet.instance.GetPeers().Find(peer => peer.m_rpc == Connection);
    }

    /// <summary>Remembers the connection, and stops players who pretend to answer for the server.</summary>
    [HarmonyPatch(typeof(ZRoutedRpc), "RPC_RoutedRPC")]
    internal static class RememberMessageOriginPatch
    {
        private static bool Prefix(ZRpc rpc, ZPackage pkg)
        {
            MessageOrigin.Connection = rpc;
            return !ZNet.instance.IsServer() || ReadMessageHash(pkg) != WorldControl.StateMessageHash;
        }

        /// <summary>A finalizer also runs after an error. Otherwise the next message of the host would look like one from this player.</summary>
        private static void Finalizer() => MessageOrigin.Connection = null;

        /// <summary>Reads the start of the message in the same order as the game, and goes back so the game can read it too.</summary>
        private static int ReadMessageHash(ZPackage message)
        {
            int start = message.GetPos();
            message.ReadLong();
            message.ReadLong();
            message.ReadLong();
            message.ReadZDOID();
            int hash = message.ReadInt();
            message.SetPos(start);
            return hash;
        }
    }
}
