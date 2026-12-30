using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Everything that grows on cultivated ground and is picked, from the game and other mods.</summary>
    internal static class CropKinds
    {
        private static ZNetScene s_scene;
        private static List<SaplingKind> s_all = new List<SaplingKind>();
        private static HashSet<string> s_ripe = new HashSet<string>();

        public static IReadOnlyList<SaplingKind> All
        {
            get
            {
                if (s_scene != ZNetScene.instance)
                {
                    s_scene = ZNetScene.instance;
                    s_all = s_scene.m_prefabs.Where(IsCrop).Select(prefab => new SaplingKind(prefab)).ToList();
                    s_ripe = new HashSet<string>(s_all.Select(RipeNameOf));
                    SettlersPlugin.Log.LogInfo($"Crops that can be grown: {string.Join(", ", s_all.Select(kind => kind.Prefab.name))}.");
                }

                return s_all;
            }
        }

        public static SaplingKind Find(string saplingName) => All.FirstOrDefault(kind => kind.Prefab.name == saplingName);

        public static bool IsRipe(Pickable plant) => All.Count > 0 && s_ripe.Contains(Utils.GetPrefabName(plant.gameObject)) && plant.CanBePicked();

        public static string RipeNameOf(SaplingKind kind) => kind.Plant.m_grownPrefabs[0].name;

        /// <summary>Vines need a wall, so they are left out.</summary>
        private static bool IsCrop(GameObject prefab)
        {
            Plant plant = prefab == null ? null : prefab.GetComponent<Plant>();
            Piece piece = plant == null ? null : prefab.GetComponent<Piece>();
            return piece != null
                && plant.m_needCultivatedGround
                && plant.m_attachDistance <= 0f
                && piece.m_resources.Length > 0
                && piece.m_resources[0].m_resItem != null
                && plant.m_grownPrefabs.Length > 0
                && plant.m_grownPrefabs[0] != null
                && plant.m_grownPrefabs[0].GetComponent<Pickable>() != null;
        }
    }
}
