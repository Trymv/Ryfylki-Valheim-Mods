using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>What one use of the hoe changed.</summary>
    internal sealed class TerrainEdit
    {
        public Vector3 Centre { get; set; }

        public float Reach { get; set; }

        /// <summary>What the player paid for it.</summary>
        public MaterialBalance Cost { get; set; }

        public bool IsCheated { get; set; }

        public List<ZoneEdit> Zones { get; set; }
    }

    internal sealed class ZoneEdit
    {
        public Vector3 ZonePosition { get; set; }

        public List<TerrainPoint> Before { get; set; }

        public List<TerrainPoint> After { get; set; }
    }

    /// <summary>Remembers the last uses of the hoe, apart from what was built with the hammer.</summary>
    internal sealed class TerrainHistory
    {
        private readonly List<TerrainEdit> _done = new List<TerrainEdit>();
        private readonly List<TerrainEdit> _undone = new List<TerrainEdit>();
        private ZNet _world;

        public void AddNew(TerrainEdit edit)
        {
            ForgetOtherWorlds();
            _undone.Clear();
            _done.Add(edit);
            int surplus = _done.Count - BuildingToolsPlugin.Instance.UndoLimit.Value;
            _done.RemoveRange(0, Mathf.Max(0, surplus));
        }

        public string Undo(Player player)
        {
            ForgetOtherWorlds();
            TerrainEdit edit = _done.LastOrDefault();
            string problem = edit == null ? "Nothing to undo with the hoe" : FindDistanceProblem(player, edit);
            if (problem != null)
            {
                return problem;
            }

            MaterialBalance refund = new MaterialBalance();
            refund.Add(edit.Cost, -1);
            refund.Settle(player, edit.IsCheated);
            Restore(edit, zone => zone.Before);
            _done.Remove(edit);
            _undone.Add(edit);
            return "Undid the last use of the hoe";
        }

        public string Redo(Player player)
        {
            ForgetOtherWorlds();
            TerrainEdit edit = _undone.LastOrDefault();
            string problem = edit == null ? "Nothing to redo with the hoe" : FindDistanceProblem(player, edit);
            if (problem == null && !edit.Cost.CanAfford(player))
            {
                problem = $"Not enough materials: {edit.Cost.Describe(player)}";
            }

            if (problem != null)
            {
                return problem;
            }

            edit.Cost.Settle(player, edit.IsCheated);
            Restore(edit, zone => zone.After);
            _undone.Remove(edit);
            _done.Add(edit);
            return "Did it again with the hoe";
        }

        private static string FindDistanceProblem(Player player, TerrainEdit edit)
        {
            bool isClose = Vector3.Distance(player.transform.position, edit.Centre) <= BuildingToolsPlugin.Instance.UndoDistance.Value;
            bool isLoaded = edit.Zones.TrueForAll(zone => FindZone(zone) != null);
            return isClose && isLoaded ? null : BuildRunner.TooFarAway;
        }

        private static TerrainZone FindZone(ZoneEdit edit)
        {
            return TerrainZone.FindForReading(edit.ZonePosition, 0f).Find(zone => zone.Position == edit.ZonePosition);
        }

        private static void Restore(TerrainEdit edit, System.Func<ZoneEdit, List<TerrainPoint>> pointsOf)
        {
            foreach (ZoneEdit zoneEdit in edit.Zones)
            {
                TerrainZone.FindForChanging(zoneEdit.ZonePosition, 0f)
                    .Find(zone => zone.Position == zoneEdit.ZonePosition)?
                    .Restore(pointsOf(zoneEdit));
            }

            ClutterSystem.instance?.ResetGrass(edit.Centre, edit.Reach);
        }

        private void ForgetOtherWorlds()
        {
            if (_world != ZNet.instance)
            {
                _world = ZNet.instance;
                _done.Clear();
                _undone.Clear();
            }
        }
    }
}
