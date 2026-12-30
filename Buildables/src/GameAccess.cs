using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildables
{
    /// <summary>The private parts of the game that this mod uses, in one place so an update of the game is easy to check.</summary>
    internal static class GameAccess
    {
        public delegate void HoverSearch(Player player, out GameObject hover, out Character creature);

        public static readonly Func<Player, bool> CanTakeInput = Method<Func<Player, bool>>(typeof(Player), "TakeInput");
        public static readonly Func<Player, Piece, bool> CheckCanRemovePiece = Method<Func<Player, Piece, bool>>(typeof(Player), "CheckCanRemovePiece");
        public static readonly Func<Player, float> BuildStamina = Method<Func<Player, float>>(typeof(Player), "GetBuildStamina");
        public static readonly Func<Player, ItemDrop.ItemData, float> PlaceDurability = Method<Func<Player, ItemDrop.ItemData, float>>(typeof(Player), "GetPlaceDurability");
        public static readonly Action<Player> SetupHeldPiece = Method<Action<Player>>(typeof(Player), "SetupPlacementGhost");
        public static readonly HoverSearch FindHoverObject = Method<HoverSearch>(typeof(Player), "FindHoverObject");
        public static readonly Func<Player, bool> IsHeldPieceInsidePlayer = Method<Func<Player, bool>>(typeof(Player), "CheckPlacementGhostVSPlayers");
        public static readonly Func<Humanoid, ItemDrop.ItemData> ToolInHand = Method<Func<Humanoid, ItemDrop.ItemData>>(typeof(Humanoid), "GetRightItem");
        public static readonly Action<WearNTear> ForgetSupport = Method<Action<WearNTear>>(typeof(WearNTear), "ClearCachedSupport");
        public static readonly Action<Character> UpdateEyeRotation = Method<Action<Character>>(typeof(Character), "UpdateEyeRotation");

        public static readonly AccessTools.FieldRef<Player, GameObject> HeldPiece = Field<Player, GameObject>("m_placementGhost");
        public static readonly AccessTools.FieldRef<Player, PieceTable> HeldPieces = Field<Player, PieceTable>("m_buildPieces");
        public static readonly AccessTools.FieldRef<Player, Player.PlacementStatus> PlacementStatus = Field<Player, Player.PlacementStatus>("m_placementStatus");
        public static readonly AccessTools.FieldRef<Player, GameObject> Hovering = Field<Player, GameObject>("m_hovering");
        public static readonly AccessTools.FieldRef<Player, bool> IsCrouchToggled = Field<Player, bool>("m_crouchToggled");
        public static readonly AccessTools.FieldRef<Player, bool> IsAttached = Field<Player, bool>("m_attached");
        public static readonly AccessTools.FieldRef<Character, Rigidbody> Body = Field<Character, Rigidbody>("m_body");
        public static readonly AccessTools.FieldRef<Character, CapsuleCollider> Capsule = Field<Character, CapsuleCollider>("m_collider");
        public static readonly AccessTools.FieldRef<Character, Vector3> CurrentVelocity = Field<Character, Vector3>("m_currentVel");
        public static readonly AccessTools.FieldRef<Character, float> TimeSinceGround = Field<Character, float>("m_lastGroundTouch");
        public static readonly AccessTools.FieldRef<Character, float> HighestAltitude = Field<Character, float>("m_maxAirAltitude");
        public static readonly AccessTools.FieldRef<Character, ZNetView> ViewOf = Field<Character, ZNetView>("m_nview");

        private static T Method<T>(Type type, string name)
            where T : Delegate
        {
            MethodInfo method = AccessTools.DeclaredMethod(type, name) ?? throw new MissingMethodException(type.Name, name);
            return AccessTools.MethodDelegate<T>(method);
        }

        private static AccessTools.FieldRef<TOwner, TValue> Field<TOwner, TValue>(string name) => AccessTools.FieldRefAccess<TOwner, TValue>(name);
    }
}
