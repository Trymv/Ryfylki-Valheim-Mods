using System;
using System.Collections.Generic;
using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>Click a monster to spawn it.</summary>
    internal sealed class MonstersPage : MenuPage
    {
        private const float FieldWidth = 50f;
        private const float LabelWidth = 74f;
        private const int MostStars = 99;

        private static readonly MonsterMood[] s_moods = (MonsterMood[])Enum.GetValues(typeof(MonsterMood));

        private readonly MonsterCatalog _catalog = new MonsterCatalog();
        private readonly ScrollGrid _grid = new ScrollGrid(240f, 54f);
        private readonly NumberField _amount = new NumberField(1, 1);
        private readonly NumberField _stars = new NumberField(0, 0);
        private string _search = string.Empty;
        private string _shownSearch;
        private MonsterMood _mood = MonsterMood.Normal;
        private List<CatalogMonster> _monsters = new List<CatalogMonster>();

        public MonstersPage(CreativePlugin plugin) : base(plugin)
        {
        }

        public override string Name => "Monsters";

        public override void Draw(Rect area)
        {
            DrawFields(new Rect(area.x, area.y, area.width, MenuStyle.RowHeight));
            float top = area.y + MenuStyle.RowHeight + MenuStyle.Gap;
            GUILayout.BeginArea(new Rect(area.x, top, area.width, MenuStyle.RowHeight + 4f));
            DrawMoods();
            GUILayout.EndArea();
            top += MenuStyle.RowHeight + MenuStyle.Gap;
            if (Event.current.type == EventType.Layout && _search != _shownSearch)
            {
                _shownSearch = _search;
                _monsters = _catalog.Find(_search);
                _grid.ScrollToTop();
            }

            _grid.Draw(Rect.MinMaxRect(area.x, top, area.xMax, area.yMax - 46f), _monsters.Count, DrawMonster);
            GUILayout.BeginArea(new Rect(area.x, area.yMax - 40f, area.width, 40f));
            float radius = Plugin.Options.RemoveRadius.Value;
            if (Button($"Remove all monsters and animals within {radius:0} m, except tamed ones"))
            {
                MonsterSpawner.RemoveNearby(Player.m_localPlayer, radius);
            }

            GUILayout.EndArea();
        }

        private void DrawFields(Rect row)
        {
            float numbersWidth = 2f * (FieldWidth + LabelWidth + MenuStyle.Gap);
            GUI.Label(new Rect(row.x, row.y, LabelWidth, row.height), "Search", MenuStyle.Label);
            _search = GUI.TextField(new Rect(row.x + LabelWidth, row.y, row.width - LabelWidth - numbersWidth, row.height), _search, 40, MenuStyle.Field);
            float left = row.xMax - numbersWidth + MenuStyle.Gap;
            GUI.Label(new Rect(left, row.y, LabelWidth, row.height), "Amount", MenuStyle.Label);
            _amount.Draw(new Rect(left + LabelWidth, row.y, FieldWidth, row.height));
            left += LabelWidth + FieldWidth + MenuStyle.Gap;
            GUI.Label(new Rect(left, row.y, LabelWidth, row.height), "Stars", MenuStyle.Label);
            _stars.Draw(new Rect(left + LabelWidth, row.y, FieldWidth, row.height));
        }

        private void DrawMoods()
        {
            GUILayout.BeginHorizontal();
            foreach (MonsterMood mood in s_moods)
            {
                if (Choice(mood.ToString(), mood == _mood, GUILayout.Height(28f)))
                {
                    _mood = mood;
                }
            }

            GUILayout.EndHorizontal();
        }

        private void DrawMonster(int index, Rect cell, bool isUnderMouse)
        {
            CatalogMonster monster = _monsters[index];
            MenuStyle.Fill(cell, isUnderMouse ? new Color(1f, 0.8f, 0.5f, 0.25f) : new Color(0f, 0f, 0f, 0.35f));
            MenuStyle.DrawIcon(new Rect(cell.x + 3f, cell.y + 3f, 45f, 45f), monster.Icon);
            string details = (monster.MostStars > 0 ? $"up to {monster.MostStars} stars" : "no stars") + (monster.IsBoss ? ", boss" : string.Empty);
            MenuStyle.DrawLine(new Rect(cell.x + 54f, cell.y + 2f, cell.width - 58f, 25f), monster.Name, MenuStyle.Label);
            MenuStyle.DrawLine(new Rect(cell.x + 54f, cell.y + 26f, cell.width - 58f, 22f), $"{monster.Prefab.name}, {details}", MenuStyle.Hint);
            if (isUnderMouse && Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                MonsterSpawner.Spawn(Player.m_localPlayer, monster, _amount.Read(Plugin.Options.MaximumMonsters.Value), _stars.Read(MostStars), _mood);
                Event.current.Use();
            }
        }
    }
}
