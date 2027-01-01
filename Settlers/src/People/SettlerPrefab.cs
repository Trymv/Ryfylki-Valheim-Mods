using System;
using System.Linq;
using System.Reflection;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiSettlers.People
{
    /// <summary>Makes the settler from the player's own model, so that all armour, weapons and animations fit.</summary>
    internal static class SettlerPrefab
    {
        public const string Name = "ryfylki_settler";

        /// <summary>From no health to full health.</summary>
        private const float RegenerationSeconds = 300f;

        /// <summary>The share of the full health that a settler loses in a short time before they stagger.</summary>
        private const float StaggerShare = 0.35f;

        /// <summary>Parts that only a real player can have, in an order that they can be removed in.</summary>
        private static readonly Type[] s_playerParts = { typeof(PlayerController), typeof(Talker), typeof(Skills), typeof(Player) };

        public static void Add()
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(Name, FindPlayer());
            Player player = prefab.GetComponent<Player>();
            SettlerBody body = prefab.AddComponent<SettlerBody>();
            CopyFields(player, body, typeof(Humanoid));
            CopyFields(player, body, typeof(Character));
            foreach (Component part in s_playerParts.SelectMany(type => prefab.GetComponents(type)))
            {
                Object.DestroyImmediate(part);
            }

            body.m_name = "Settler";
            body.m_aiSkipTarget = false;
            body.m_faction = Character.Faction.Players;
            body.m_regenAllHPTime = RegenerationSeconds;
            body.m_staggerDamageFactor = StaggerShare;
            body.m_defaultItems = new GameObject[0];
            body.m_randomWeapon = new GameObject[0];
            body.m_randomArmor = new GameObject[0];
            body.m_randomShield = new GameObject[0];
            body.m_randomSets = new Humanoid.ItemSet[0];
            body.m_randomItems = new Humanoid.RandomItem[0];
            prefab.AddComponent<SettlerMind>();
            prefab.AddComponent<StrikeSign>();
            prefab.GetComponent<ZNetView>().m_persistent = false;
            PrefabManager.Instance.AddPrefab(prefab);
        }

        /// <summary>The main menu knows the player before the world does. A server has no main menu.</summary>
        private static GameObject FindPlayer()
        {
            GameObject fromMenu = FejdStartup.instance == null ? null : FejdStartup.instance.m_playerPrefab;
            GameObject found = fromMenu != null ? fromMenu : PrefabManager.Instance.GetPrefab("Player");
            return found != null ? found : throw new MissingReferenceException("The game has no Player");
        }

        private static void CopyFields(Component source, Component target, Type type)
        {
            const BindingFlags ownPublicFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
            foreach (FieldInfo field in type.GetFields(ownPublicFields).Where(field => !field.IsInitOnly))
            {
                field.SetValue(target, field.GetValue(source));
            }
        }
    }
}
