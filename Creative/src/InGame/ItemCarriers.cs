using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>Finds out which monsters carry an item. Some of them have their own version of an item for players.</summary>
    internal static class ItemCarriers
    {
        /// <returns>The monsters for the ID of each item that is carried.</returns>
        public static ILookup<string, GameObject> FindAll()
        {
            return ZNetScene.instance.m_prefabs.Where(IsMonster)
                .SelectMany(monster => ItemsOf(monster.GetComponent<Humanoid>()).Distinct().Select(id => (Id: id, Monster: monster)))
                .ToLookup(carried => carried.Id, carried => carried.Monster);
        }

        public static string NameOf(GameObject monster) => GameText.TranslateName(monster.GetComponent<Character>().m_name, monster.name);

        private static bool IsMonster(GameObject prefab) => prefab != null && prefab.GetComponent<Humanoid>() != null && prefab.GetComponent<Player>() == null;

        private static IEnumerable<string> ItemsOf(Humanoid monster)
        {
            IEnumerable<GameObject> itemsInSets = OrEmpty(monster.m_randomSets).SelectMany(set => OrEmpty(set.m_items));
            IEnumerable<GameObject> itemsByChance = OrEmpty(monster.m_randomItems).Select(item => item.m_prefab);
            return new[] { monster.m_defaultItems, monster.m_randomWeapon, monster.m_randomArmor, monster.m_randomShield }.SelectMany(OrEmpty)
                .Concat(itemsInSets).Concat(itemsByChance)
                .Where(item => item != null).Select(item => item.name);
        }

        private static IEnumerable<T> OrEmpty<T>(T[] values) => values ?? Enumerable.Empty<T>();
    }
}
