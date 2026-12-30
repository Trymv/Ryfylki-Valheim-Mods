using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.People
{
    /// <summary>The three places for what a settler works with.</summary>
    internal static class ToolBox
    {
        public const int Places = 3;

        private const string FishingBait = "$item_fishingbait";

        private static readonly Skills.SkillType[] s_bowSkills = { Skills.SkillType.Bows, Skills.SkillType.Crossbows };
        private static readonly Skills.SkillType[] s_toolSkills = { Skills.SkillType.Axes, Skills.SkillType.Pickaxes, Skills.SkillType.Fishing, Skills.SkillType.Farming };

        public static bool CanUse(ItemDrop.ItemData item)
        {
            ItemDrop.ItemData.SharedData shared = item.m_shared;
            bool isWeaponLike = GearBox.PlaceOf(item) == GearPlace.Weapon;
            return shared.m_itemType == ItemDrop.ItemData.ItemType.Tool || IsTorch(item) || IsBow(item) || IsFishingRod(item) || (isWeaponLike && s_toolSkills.Contains(shared.m_skillType));
        }

        public static IReadOnlyList<ItemDrop.ItemData> ItemsOf(SettlerRecord settler) => ItemBox.Look(settler.Tools, Places, 1);

        public static ItemDrop.ItemData ItemAt(SettlerRecord settler, int place) => ItemsOf(settler).FirstOrDefault(item => item.m_gridPos.x == place);

        /// <returns>The place for a new tool: the first free one, or else the first of all.</returns>
        public static int PlaceForNew(SettlerRecord settler) => Enumerable.Range(0, Places).Where(place => ItemAt(settler, place) == null).DefaultIfEmpty(0).First();

        /// <summary>Gives the settler a tool, and returns the one that was there before, or null.</summary>
        public static ItemDrop.ItemData Put(SettlerRecord settler, int place, ItemDrop.ItemData item)
        {
            Inventory tools = ItemBox.Load(settler.Tools, Places, 1);
            ItemDrop.ItemData replaced = tools.GetItemAt(place, 0);
            if (replaced != null)
            {
                tools.RemoveItem(replaced);
            }

            tools.AddItem(ItemBox.CopyOne(item), new Vector2i(place, 0));
            settler.Tools = ItemBox.Save(tools);
            return replaced;
        }

        public static void Remove(SettlerRecord settler, int place)
        {
            Inventory tools = ItemBox.Load(settler.Tools, Places, 1);
            tools.RemoveItem(tools.GetItemAt(place, 0));
            settler.Tools = ItemBox.Save(tools);
        }

        /// <returns>The pickaxe for the hardest rocks, or null.</returns>
        public static ItemDrop.ItemData FindPickaxe(SettlerRecord settler)
        {
            return ItemsOf(settler)
                .Where(item => item.m_shared.m_damages.m_pickaxe > 0f && item.m_shared.m_skillType == Skills.SkillType.Pickaxes)
                .OrderByDescending(item => item.m_shared.m_toolTier)
                .ThenByDescending(item => item.m_quality)
                .FirstOrDefault();
        }

        /// <returns>The strongest bow or crossbow, or null.</returns>
        public static ItemDrop.ItemData FindBow(SettlerRecord settler) => ItemsOf(settler).Where(IsBow).OrderByDescending(item => item.GetDamage().GetTotalDamage()).FirstOrDefault();

        public static ItemDrop.ItemData FindFishingRod(SettlerRecord settler) => ItemsOf(settler).FirstOrDefault(IsFishingRod);

        public static ItemDrop.ItemData FindCultivator(SettlerRecord settler) => ItemsOf(settler).FirstOrDefault(IsCultivator);

        /// <returns>What a guard or thrall carries when no enemy is near: a torch at night, or null.</returns>
        public static ItemDrop.ItemData TorchFor(SettlerRecord settler) => EnvMan.IsNight() && Research.IsFighter(settler.Job) ? ItemsOf(settler).FirstOrDefault(IsTorch) : null;

        private static bool IsTorch(ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch;

        private static bool IsBow(ItemDrop.ItemData item) => s_bowSkills.Contains(item.m_shared.m_skillType);

        /// <summary>The game gives the rod no skill of its own.</summary>
        private static bool IsFishingRod(ItemDrop.ItemData item) => item.m_shared.m_ammoType == FishingBait;

        private static bool IsCultivator(ItemDrop.ItemData item)
        {
            PieceTable pieces = item.m_shared.m_buildPieces;
            return pieces != null && pieces.m_pieces.Any(piece => piece != null && piece.GetComponent<Plant>() != null);
        }

        /// <returns>The axe for the hardest trees, or null.</returns>
        public static ItemDrop.ItemData FindAxe(SettlerRecord settler)
        {
            return ItemsOf(settler)
                .Where(item => item.m_shared.m_damages.m_chop > 0f && item.m_shared.m_skillType == Skills.SkillType.Axes)
                .OrderByDescending(item => item.m_shared.m_toolTier)
                .ThenByDescending(item => item.GetDamage().m_chop)
                .FirstOrDefault();
        }
    }
}
