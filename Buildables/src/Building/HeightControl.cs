using RyfylkiBuildables.Pieces;

namespace RyfylkiBuildables.Building
{
    /// <summary>Shift + scroll changes the height of the scaffolding or ladder in hand.</summary>
    internal static class HeightControl
    {
        public static bool IsActive { get; private set; }

        public static void Update(Player player)
        {
            AdjustablePiece held = HeldPiece.Find(player);
            IsActive = held != null && !ScaffoldMenu.IsOpen && !BuildingTools.IsRotating && ZInput.GetButton("AltPlace") && HeldPiece.CanUseKeys(player);
            int step = IsActive ? ScrollWheel.ReadStep() : 0;
            if (step != 0)
            {
                Change(player, held.Kind, step);
            }
        }

        public static void Stop() => IsActive = false;

        private static void Change(Player player, AdjustableKind kind, int step)
        {
            if (PieceHeights.Change(kind, step))
            {
                PieceRegistry.UpdateCost(kind);
                GameAccess.SetupHeldPiece(player);
            }

            float height = PieceHeights.Chosen(kind);
            player.Message(MessageHud.MessageType.Center, $"Height {height:0.0} m, {PieceHeights.CostOf(kind, height)} wood");
        }
    }
}
