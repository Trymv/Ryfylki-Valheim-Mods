using RyfylkiBuildables.Common;
using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>The keys, at the bottom of the screen while climbing.</summary>
    internal static class ClimbHint
    {
        public static void Draw()
        {
            if (Climber.IsClimbing && !InventoryGui.IsVisible() && !Hud.IsPieceSelectionVisible())
            {
                string text = $"{KeyNames.Of("Forward")} / {KeyNames.Of("Backward")}: climb     {KeyNames.Of("Use")}: step off     {KeyNames.Of("Jump")}: let go";
                GuiTools.DrawText(new Rect(0f, GuiTools.DesignHeight * 0.8f, GuiTools.Width, 26f), text, 17, GuiTools.Orange);
            }
        }
    }
}
