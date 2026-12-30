using RyfylkiSettlers.Common;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>Tells whether there is a vein that was dug free while a player is about to build a mine.</summary>
    internal static class MineHint
    {
        private const float SearchDistance = 60f;
        private const float DistanceForMine = 10f;
        private const float SecondsBetweenSearches = 0.5f;

        private static string s_text;
        private static float s_nextSearch;

        public static void Update(Player player)
        {
            GameObject held = GameAccess.HeldPiece(player);
            if (held == null || Utils.GetPrefabName(held) != MinePiece.Name)
            {
                s_text = null;
                return;
            }

            if (Time.time >= s_nextSearch)
            {
                s_nextSearch = Time.time + SecondsBetweenSearches;
                s_text = Describe(held.activeInHierarchy ? held.transform.position : player.transform.position);
            }
        }

        public static void Draw()
        {
            if (s_text != null)
            {
                GuiTools.DrawText(new Rect(GuiTools.Width * 0.5f - 500f, 160f, 1000f, 30f), s_text, 22, GuiTools.Orange);
            }
        }

        private static string Describe(Vector3 place)
        {
            Vein vein = Vein.NearExposed(place, SearchDistance);
            if (vein == null)
            {
                return "No exposed vein here. A mine here only gives stone until a vein is dug free";
            }

            float distance = Utils.DistanceXZ(vein.Place, place);
            return distance <= DistanceForMine ? $"{vein.Kind.Title} here" : $"{vein.Kind.Title} {distance:0} m to the {Compass.DirectionOf(place, vein.Place)}. A mine here only gives stone";
        }
    }
}
