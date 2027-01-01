using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Asks before the town moves, and shows how many are still on their way out.</summary>
    internal static class MovePage
    {
        private const float ButtonWidth = 230f;

        private static readonly string[] s_explanation =
        {
            $"1.  All settlers and thralls walk out of the town and disappear. This takes up to {TownMove.SecondsToLeave / 60f:0} minutes.",
            $"2.  The {CommanderTable.Title} is then removed. What it was built from lies on the ground.",
            $"3.  Build a new {CommanderTable.Title} with this character, anywhere in this world. It becomes the new town,",
            "     with the same name, level and research.",
            "4.  Press Spawn beside each settler in the new town. It is free, and they keep their job and gear.",
            string.Empty,
            "Buildings, beds and chests stay here, so take what you need out of the chests.",
            "In the new town you choose the area, beds, chests, work areas, posts and gates again.",
            "Dead settlers come along too, but must still be revived.",
        };

        public static void DrawQuestion(Player player, CommanderTable table)
        {
            Controls.DrawPanel($"Move {table.Record.Title}?", () =>
            {
                foreach (string line in s_explanation)
                {
                    Controls.DrawWideText(line, Color.white);
                }

                GUILayout.Space(12f);
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                Controls.DrawDangerButton("Yes, move the town", ButtonWidth, () => Start(player, table));
                GUILayout.Space(20f);
                Controls.DrawButton("No, stay here", ButtonWidth, CityWindow.ShowTown);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            });
        }

        public static void DrawProgress(CommanderTable table)
        {
            CityRecord record = table.Record;
            int left = record.Settlers.Count(settler => settler.IsAlive && !settler.IsPacked);
            double seconds = System.Math.Max(0d, TownMove.SecondsToLeave - (ZNet.instance.GetTimeSeconds() - record.LeavingSince));
            Controls.DrawPanel("The town is moving", () =>
            {
                Controls.DrawWideText($"{left} are still on their way out. The {CommanderTable.Title} is removed when all are gone, or in {seconds:0} seconds.", Color.white);
                Controls.DrawWideText($"Then build a new {CommanderTable.Title} where the town shall be.", WindowStyles.Beige);
                Controls.DrawButton("Stop, stay here", ButtonWidth, () => TownMove.Stop(table));
            });
        }

        private static void Start(Player player, CommanderTable table)
        {
            TownMove.Start(player, table);
            CityWindow.ShowTown();
        }
    }
}
