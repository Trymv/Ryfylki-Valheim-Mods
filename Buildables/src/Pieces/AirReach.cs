using RyfylkiBuildables.Geometry;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>
    /// How many pieces hold in a row in the air right now. A higher number in the settings counts at once. A lower one waits until the
    /// world is loaded again, so that a wrong pull on a slider does not bring down what already stands.
    /// </summary>
    internal static class AirReach
    {
        private static ZNet s_world;

        public static int ScaffoldsInRow { get; private set; }

        public static int PlatformsInRow { get; private set; }

        /// <summary>Must be called in every frame, also on a server without a player.</summary>
        public static void Update()
        {
            bool isNewWorld = !ReferenceEquals(s_world, ZNet.instance);
            s_world = ZNet.instance;

            // The numbers of another server arrive a little after joining, and may be lower than the player's own.
            bool isOnOtherServer = s_world != null && !s_world.IsServer();
            bool canBeLower = isNewWorld || s_world == null || isOnOtherServer;
            int scaffolds = RowLimit.Next(ScaffoldsInRow, BuildablesPlugin.Options.ScaffoldsInAir.Value, canBeLower);
            int platforms = RowLimit.Next(PlatformsInRow, BuildablesPlugin.Options.PlatformsInAir.Value, canBeLower);
            bool isRaised = scaffolds > ScaffoldsInRow || platforms > PlatformsInRow;
            ScaffoldsInRow = scaffolds;
            PlatformsInRow = platforms;
            if (isRaised && s_world != null)
            {
                RecalculateStandingPieces();
            }
        }

        /// <summary>The game remembers the support of a piece until something beside it changes.</summary>
        private static void RecalculateStandingPieces()
        {
            foreach (WearNTear piece in WearNTear.GetAllInstances())
            {
                if (piece.GetComponent<AirSupport>() != null)
                {
                    GameAccess.ForgetSupport(piece);
                }
            }
        }
    }
}
