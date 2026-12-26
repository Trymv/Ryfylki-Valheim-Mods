using System.Collections.Generic;
using System.Linq;
using RyfylkiCreative.InGame;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>Forsaken powers and skill levels.</summary>
    internal sealed class PlayerPage : MenuPage
    {
        private const string PowerPrefix = "GP_";
        private const float HighestSkill = 100f;

        private readonly ConfirmButton _allSkillsButton = new ConfirmButton("Set all skills to this level", "Click again. The old levels are lost");
        private float _levelForAll = HighestSkill;
        private Vector2 _scrollPosition;

        public PlayerPage(CreativePlugin plugin) : base(plugin)
        {
        }

        public override string Name => "Player";

        public override void Draw(Rect area)
        {
            Player player = Player.m_localPlayer;
            GUILayout.BeginArea(area);
            GUILayout.Label("Forsaken power", MenuStyle.Heading);
            DrawPowers(player, area.width);
            GUILayout.Label("Skills", MenuStyle.Heading);
            DrawAllSkills(player);
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            foreach (Skills.SkillDef skill in player.GetSkills().m_skills)
            {
                DrawSkill(GameAccess.Skill(player, skill.m_skill), skill);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static void DrawPowers(Player player, float width)
        {
            const int ColumnCount = 4;
            List<StatusEffect> powers = ObjectDB.instance.m_StatusEffects.Where(effect => effect != null && effect.name.StartsWith(PowerPrefix, System.StringComparison.Ordinal)).ToList();
            string current = player.GetGuardianPowerName();
            for (int i = 0; i < powers.Count; i += ColumnCount)
            {
                GUILayout.BeginHorizontal();
                foreach (StatusEffect power in powers.Skip(i).Take(ColumnCount))
                {
                    if (Choice(GameText.Translate(power.m_name), power.name == current, GUILayout.Width((width - 20f) / ColumnCount), GUILayout.Height(28f)))
                    {
                        player.SetGuardianPower(power.name);
                    }
                }

                GUILayout.EndHorizontal();
            }
        }

        private void DrawAllSkills(Player player)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(_levelForAll.ToString("0"), MenuStyle.Label, GUILayout.Width(36f));
            _levelForAll = Mathf.Round(GUILayout.HorizontalSlider(_levelForAll, 0f, HighestSkill));
            if (_allSkillsButton.Draw())
            {
                foreach (Skills.SkillDef skill in player.GetSkills().m_skills)
                {
                    SetLevel(GameAccess.Skill(player, skill.m_skill), _levelForAll);
                }
            }

            GUILayout.EndHorizontal();
        }

        private static void DrawSkill(Skills.Skill skill, Skills.SkillDef definition)
        {
            GUILayout.BeginHorizontal();
            string skillName = GameText.Translate("$skill_" + definition.m_skill.ToString().ToLowerInvariant());
            GUILayout.Label(skillName, MenuStyle.Label, GUILayout.Width(170f));
            GUILayout.Label(Mathf.Floor(skill.m_level).ToString("0"), MenuStyle.Label, GUILayout.Width(36f));
            float shownLevel = Mathf.Floor(skill.m_level);
            float chosen = Mathf.Round(GUILayout.HorizontalSlider(shownLevel, 0f, HighestSkill));
            if (!Mathf.Approximately(chosen, shownLevel))
            {
                SetLevel(skill, chosen);
            }

            GUILayout.EndHorizontal();
        }

        private static void SetLevel(Skills.Skill skill, float level)
        {
            skill.m_level = level;
            skill.m_accumulator = 0f;
        }
    }
}
