using System.Collections.Generic;
using RyfylkiSettlers.City;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Brings what a settler carries to the chest.</summary>
    internal static class Delivery
    {
        private const float ChestDistance = 2f;
        private const string PutInAnimation = "interact";

        /// <returns>True when it is done, also when there is no room for everything.</returns>
        public static bool BringHome(SettlerMind mind, float dt)
        {
            Container chest = mind.Table.Objects.FindChest(mind.Settler.ChestId);
            Dictionary<string, int> goods = mind.Settler.Carried;
            if (chest == null || goods.Count == 0)
            {
                return true;
            }

            mind.LeaveHome();
            mind.Body.HoldTool(null);
            mind.Body.Status = "Bringing goods to the chest";
            if (!mind.WalkHomeTo(chest.transform.position, ChestDistance, false, dt) || !ChestAccess.TryUse(chest))
            {
                return false;
            }

            mind.Body.PlayAnimation(PutInAnimation);
            ChestAccess.PutIn(chest, goods);
            mind.Table.Save();
            return true;
        }
    }
}
