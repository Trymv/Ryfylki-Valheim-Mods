using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Foresters without other work take care of small trees, which then grow faster.</summary>
    internal static class Saplings
    {
        /// <summary>So a single sapling does not grow up in a few minutes.</summary>
        private const float SecondsBetweenVisits = 60f;

        private static readonly Dictionary<Plant, float> s_visits = new Dictionary<Plant, float>();

        /// <returns>The nearest small tree that nobody took care of a moment ago, or null.</returns>
        public static Plant Find(SettlerRecord settler, SettlerBody body)
        {
            foreach (Plant gone in s_visits.Keys.Where(plant => plant == null).ToList())
            {
                s_visits.Remove(gone);
            }

            return Forest.FindIn<Plant>(settler.WorkArea)
                .Where(plant => IsTree(plant) && !IsVisited(plant) && SettlerBody.All.All(other => other == body || other.Goal != plant))
                .OrderBy(plant => Vector3.Distance(plant.transform.position, body.transform.position))
                .FirstOrDefault();
        }

        /// <summary>Also for one that could not be reached, so another one gets its turn.</summary>
        public static void RememberVisit(Plant plant) => s_visits[plant] = Time.time;

        /// <summary>The game only saves when a plant was planted, so that moment is moved back.</summary>
        public static void HelpGrow(Plant plant)
        {
            ZNetView view = plant.GetComponent<ZNetView>();
            if (!view.IsValid())
            {
                return;
            }

            view.ClaimOwnership();
            long planted = view.GetZDO().GetLong(ZDOVars.s_plantTime, ZNet.instance.GetTime().Ticks);
            view.GetZDO().Set(ZDOVars.s_plantTime, planted - TimeSpan.FromSeconds(SettlersPlugin.Options.SaplingCare.Value).Ticks);
        }

        private static bool IsVisited(Plant plant) => s_visits.TryGetValue(plant, out float time) && Time.time - time < SecondsBetweenVisits;

        private static bool IsTree(Plant plant)
        {
            string name = Utils.GetPrefabName(plant.gameObject);
            return TreeKinds.Saplings.Any(kind => kind.Prefab.name == name);
        }
    }
}
