using System;
using HarmonyLib;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Selects the kind of piece that the player looks at, with one key. It is also the key for walking, which must not
    /// change then.
    /// </summary>
    internal sealed class PiecePicker
    {
        private const string WalkButton = "ToggleWalk";

        // The same as Shift + middle click in the game: it also takes over the rotation, and tells when the piece cannot be built.
        private static readonly Func<Player, bool> CopyPiece =
            AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "CopyPiece"));

        private readonly BuildingToolsPlugin _plugin;
        private readonly BuildRunner _runner;

        public PiecePicker(BuildingToolsPlugin plugin, BuildRunner runner)
        {
            _plugin = plugin;
            _runner = runner;
        }

        public void HandleKeys()
        {
            if (IsPicking())
            {
                CopyPiece(Player.m_localPlayer);
            }
        }

        public bool IsTakenFromGame(string buttonName) => buttonName == WalkButton && IsPicking();

        private bool IsPicking()
        {
            Player player = Player.m_localPlayer;
            return player != null
                && _plugin.HasPiecePicker.Value
                && ZInput.GetKeyDown(_plugin.PickPieceKey.Value, false)
                && HoePieces.IsHoldingHammer(player)
                && player.GetHoveringPiece() != null
                && !IsToolInUse()
                && !Hud.IsPieceSelectionVisible()
                && !Hud.InRadial()
                && FillController.CanTakeInput(player);
        }

        /// <summary>Another piece in hand would end what the player is drawing, copying or pasting.</summary>
        private bool IsToolInUse() => _runner.IsBuilding || _plugin.Filling.IsActive || _plugin.Hammer.IsUsingEscape || _plugin.Precise.IsForPlacedPiece;
    }
}
