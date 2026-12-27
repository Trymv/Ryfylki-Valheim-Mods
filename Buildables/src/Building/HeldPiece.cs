using RyfylkiBuildables.Pieces;
using UnityEngine;

namespace RyfylkiBuildables.Building
{
    /// <summary>The scaffolding or ladder that the player is about to build.</summary>
    internal static class HeldPiece
    {
        public static AdjustablePiece Find(Player player)
        {
            if (player == null || !player.InPlaceMode())
            {
                return null;
            }

            GameObject held = GameAccess.HeldPiece(player);
            return held == null ? null : held.GetComponent<AdjustablePiece>();
        }

        public static bool IsScaffold(Player player)
        {
            AdjustablePiece held = Find(player);
            return held != null && held.IsScaffold;
        }

        public static bool CanUseKeys(Player player) => GameAccess.CanTakeInput(player) && !Hud.IsPieceSelectionVisible() && !Hud.InRadial();
    }
}
