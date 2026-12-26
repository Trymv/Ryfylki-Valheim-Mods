using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    internal sealed class MonsterCatalog
    {
        private ZNetScene _source;
        private List<CatalogMonster> _monsters = new List<CatalogMonster>();

        public List<CatalogMonster> Find(string search)
        {
            if (_source != ZNetScene.instance)
            {
                _source = ZNetScene.instance;
                _monsters = _source.m_prefabs.Where(IsMonster).Select(prefab => new CatalogMonster(prefab))
                    .OrderBy(monster => monster.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            }

            string[] words = search.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return _monsters.Where(monster => words.All(word => monster.SearchText.Contains(word))).ToList();
        }

        private static bool IsMonster(GameObject prefab)
        {
            return prefab != null && prefab.GetComponent<Character>() != null && prefab.GetComponent<BaseAI>() != null && prefab.GetComponent<Player>() == null;
        }
    }
}
