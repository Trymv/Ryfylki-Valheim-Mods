using System.Collections.Generic;

namespace RyfylkiCreative.InGame
{
    /// <summary>What the server tells each player: what they may do, and the weather and time that were chosen.</summary>
    internal sealed class WorldState
    {
        public bool IsAllowed { get; set; }

        public bool CanEditList { get; set; }

        public bool IsTimeFrozen { get; set; }

        /// <summary>The place of the sun, from 0 to 1, where 0.5 is noon.</summary>
        public float FrozenSun { get; set; }

        /// <summary>Empty for the normal weather.</summary>
        public string Weather { get; set; } = string.Empty;

        /// <summary>Only sent to those who may edit the list.</summary>
        public List<ListedPlayer> Players { get; } = new List<ListedPlayer>();

        public static WorldState Read(ZPackage package)
        {
            WorldState state = new WorldState
            {
                IsAllowed = package.ReadBool(),
                CanEditList = package.ReadBool(),
                IsTimeFrozen = package.ReadBool(),
                FrozenSun = package.ReadSingle(),
                Weather = package.ReadString()
            };
            int playerCount = package.ReadInt();
            for (int i = 0; i < playerCount; i++)
            {
                state.Players.Add(ListedPlayer.Read(package));
            }

            return state;
        }

        public ZPackage ToPackage()
        {
            ZPackage package = new ZPackage();
            package.Write(IsAllowed);
            package.Write(CanEditList);
            package.Write(IsTimeFrozen);
            package.Write(FrozenSun);
            package.Write(Weather);
            package.Write(Players.Count);
            foreach (ListedPlayer player in Players)
            {
                player.Write(package);
            }

            return package;
        }
    }
}
