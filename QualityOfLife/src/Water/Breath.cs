using RyfylkiQualityOfLife.Common;
using UnityEngine;

namespace RyfylkiQualityOfLife.Water
{
    /// <summary>The air a diver has left, and its meter.</summary>
    internal static class Breath
    {
        private const float Regain = 10f;
        private const float DrowningHealthPart = 0.05f;
        private const float MeterWidth = 260f;

        private static float s_used;
        private static float s_nextDamage;

        public static void Update(Player player)
        {
            float most = Most(player);
            s_used = Mathf.Clamp(s_used + (Time.deltaTime * (Diving.IsUnder ? 1f : -Regain)), 0f, most);
            if (Diving.IsUnder && s_used >= most && Time.time >= s_nextDamage)
            {
                s_nextDamage = Time.time + 1f;
                Drown(player);
            }
        }

        public static void Draw()
        {
            if (!Diving.IsOn || s_used <= 0f)
            {
                return;
            }

            float most = Most(Player.m_localPlayer);
            float left = Mathf.Max(0f, most - s_used);
            Rect area = new Rect((GuiTools.Width - MeterWidth) * 0.5f, GuiTools.DesignHeight * 0.75f, MeterWidth, 20f);
            bool isLow = left < most * 0.25f;
            GuiTools.Fill(new Rect(area.x - 3f, area.y - 3f, area.width + 6f, area.height + 6f), new Color(0f, 0f, 0f, 0.6f));
            GuiTools.Fill(new Rect(area.x, area.y, area.width * left / most, area.height), isLow ? new Color(0.85f, 0.2f, 0.15f) : new Color(0.3f, 0.65f, 0.9f));
            GuiTools.DrawText(area, $"Breath {Mathf.CeilToInt(left)} s", 15, Color.white);
        }

        private static float Most(Player player)
        {
            QualityOptions options = QualityOfLifePlugin.Options;
            return Mathf.Max(1f, Mathf.Lerp(options.BreathAtStart.Value, options.BreathAtMost.Value, player.GetSkillFactor(Skills.SkillType.Swim)));
        }

        private static void Drown(Player player)
        {
            HitData hit = new HitData { m_point = player.GetCenterPoint(), m_dir = Vector3.down, m_hitType = HitData.HitType.Drowning };
            hit.m_damage.m_damage = Mathf.Ceil(player.GetMaxHealth() * DrowningHealthPart);
            player.Damage(hit);
        }
    }
}
