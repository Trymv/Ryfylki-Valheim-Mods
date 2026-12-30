using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>The bows that players can make, for telling them which one a hunter needs.</summary>
    internal static class Bows
    {
        private static readonly Dictionary<float, string> s_names = new Dictionary<float, string>();
        private static ObjectDB s_items;

        /// <returns>The weakest bow with at least this damage when it is new, or null when even the best needs upgrades.</returns>
        public static string NameFor(float damage)
        {
            if (s_items != ObjectDB.instance)
            {
                s_items = ObjectDB.instance;
                s_names.Clear();
            }

            if (!s_names.TryGetValue(damage, out string name))
            {
                name = FindName(damage);
                s_names[damage] = name;
            }

            return name;
        }

        private static string FindName(float damage)
        {
            ItemDrop.ItemData bow = s_items.m_recipes
                .Where(recipe => recipe != null && recipe.m_enabled && recipe.m_item != null)
                .Select(recipe => recipe.m_item.m_itemData)
                .Where(item => item.m_shared.m_skillType == Skills.SkillType.Bows && item.m_shared.m_damages.GetTotalDamage() >= damage)
                .OrderBy(item => item.m_shared.m_damages.GetTotalDamage())
                .FirstOrDefault();
            return bow == null ? null : Localization.instance.Localize(bow.m_shared.m_name);
        }
    }
}
