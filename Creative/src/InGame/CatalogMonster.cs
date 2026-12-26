using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    internal sealed class CatalogMonster
    {
        private readonly Sprite _trophy;

        public CatalogMonster(GameObject prefab)
        {
            Prefab = prefab;
            Character character = prefab.GetComponent<Character>();
            Name = GameText.TranslateName(character.m_name, prefab.name);
            IsBoss = character.IsBoss();
            SearchText = (Name + " " + prefab.name).ToLowerInvariant();
            _trophy = FindTrophyIcon(prefab);
            MostStars = prefab.GetComponentsInChildren<LevelEffects>(true).Select(effects => effects.m_levelSetups.Count).DefaultIfEmpty(0).Max();
        }

        public GameObject Prefab { get; }

        public string Name { get; }

        public bool IsBoss { get; }

        public string SearchText { get; }

        /// <summary>The trophy, or a picture of the model, which can be null until it is taken.</summary>
        public Sprite Icon => _trophy != null ? _trophy : CreativePlugin.Instance.Portraits.Find(Prefab);

        /// <summary>The most stars that the monster has a look for.</summary>
        public int MostStars { get; }

        private static Sprite FindTrophyIcon(GameObject prefab)
        {
            CharacterDrop drops = prefab.GetComponent<CharacterDrop>();
            return drops == null ? null : drops.m_drops.Where(drop => drop.m_prefab != null)
                .Select(drop => drop.m_prefab.GetComponent<ItemDrop>())
                .Where(item => item != null && item.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy)
                .Where(item => item.m_itemData.m_shared.m_icons.Length > 0)
                .Select(item => item.m_itemData.m_shared.m_icons[0]).FirstOrDefault();
        }
    }
}
