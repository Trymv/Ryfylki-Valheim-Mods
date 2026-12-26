using System.Collections.Generic;
using System.Linq;
using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>Chooses who may use cheats. Only for the host and the admins of the server.</summary>
    internal sealed class WhiteListPage : MenuPage
    {
        private string _newId = string.Empty;
        private Vector2 _scrollPosition;

        public WhiteListPage(CreativePlugin plugin) : base(plugin)
        {
        }

        public override string Name => "White list";

        public override bool NeedsCheats => false;

        public override bool IsVisible => Plugin.World.State.CanEditList;

        public override void Draw(Rect area)
        {
            List<ListedPlayer> players = Plugin.World.State.Players;
            GUILayout.BeginArea(area);
            GUILayout.Label("These players may use cheats on this server. The host always can. Admins can change the list, but must be on it to use cheats.", MenuStyle.Hint);
            DrawNewId();
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            foreach (ListedPlayer player in players.OrderBy(player => player.Name.Length == 0))
            {
                DrawPlayer(player);
            }

            if (players.Count == 0)
            {
                GUILayout.Label("Nobody else is here, and the list is empty.", MenuStyle.Label);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawNewId()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Player ID", MenuStyle.Label, GUILayout.Width(80f));
            _newId = GUILayout.TextField(_newId, 60, MenuStyle.Field, GUILayout.Height(MenuStyle.RowHeight));
            if (GUILayout.Button("Add", MenuStyle.Button, GUILayout.Width(80f), GUILayout.Height(MenuStyle.RowHeight)) && _newId.Trim().Length > 0)
            {
                Plugin.World.Ask(WorldRequest.AllowPlayer, _newId.Trim());
                _newId = string.Empty;
            }

            GUILayout.EndHorizontal();
        }

        private void DrawPlayer(ListedPlayer player)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(player.Name.Length > 0 ? $"{player.Name}  ({player.Id})" : $"{player.Id}  (not here now)", MenuStyle.Label);
            GUIStyle style = player.IsAllowed ? MenuStyle.OnButton : MenuStyle.OffButton;
            if (GUILayout.Button(player.IsAllowed ? "Allowed" : "Not allowed", style, GUILayout.Width(120f), GUILayout.Height(MenuStyle.RowHeight)))
            {
                Plugin.World.Ask(player.IsAllowed ? WorldRequest.RemovePlayer : WorldRequest.AllowPlayer, player.Id);
            }

            GUILayout.EndHorizontal();
        }
    }
}
