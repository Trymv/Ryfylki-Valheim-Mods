using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>What one use of the hoe or the cultivator changed.</summary>
    internal sealed class TerrainEdit
    {
        public Vector3 Centre { get; set; }

        public float Reach { get; set; }

        /// <summary>What the player paid for it.</summary>
        public MaterialBalance Cost { get; set; }

        public bool IsCheated { get; set; }

        public List<ZoneEdit> Zones { get; set; } = new List<ZoneEdit>();

        /// <summary>What was planted. Empty when the ground itself was changed.</summary>
        public List<PlantedPiece> Plants { get; set; } = new List<PlantedPiece>();

        public string PieceName { get; set; }

        public int Frame { get; } = Time.frameCount;

        public string Describe()
        {
            string name = Localization.instance.Localize(PieceName);
            return Plants.Count > 1 ? $"{Plants.Count} x {name}" : name;
        }
    }

    internal sealed class ZoneEdit
    {
        public Vector3 ZonePosition { get; set; }

        public List<TerrainPoint> Before { get; set; }

        public List<TerrainPoint> After { get; set; }
    }

    /// <summary>Remembers the last uses of the hoe and the cultivator, apart from what was built with the hammer.</summary>
    internal sealed class TerrainHistory
    {
        private readonly List<TerrainEdit> _done = new List<TerrainEdit>();
        private readonly List<TerrainEdit> _undone = new List<TerrainEdit>();
        private ZNet _world;

        /// <summary>When the player last did something that can be undone.</summary>
        public float LastChangeTime { get; private set; } = float.NegativeInfinity;

        /// <summary>Everything planted with one click is undone together.</summary>
        public void AddPlant(PlantedPiece plant, bool isCheated)
        {
            ForgetOtherWorlds();
            TerrainEdit last = _done.LastOrDefault();
            if (last != null && last.Plants.Count > 0 && last.Frame == Time.frameCount)
            {
                last.Plants.Add(plant);
                last.Cost = PlantedPiece.CostOf(last.Plants);
                return;
            }

            List<PlantedPiece> plants = new List<PlantedPiece> { plant };
            AddNew(new TerrainEdit
            {
                Centre = plant.Position,
                Plants = plants,
                Cost = PlantedPiece.CostOf(plants),
                IsCheated = isCheated,
                PieceName = plant.Prefab.m_name
            });
        }

        public void AddNew(TerrainEdit edit)
        {
            ForgetOtherWorlds();
            LastChangeTime = Time.unscaledTime;
            _undone.Clear();
            _done.Add(edit);
            int surplus = _done.Count - BuildingToolsPlugin.Instance.UndoLimit.Value;
            _done.RemoveRange(0, Mathf.Max(0, surplus));
        }

        public string Undo(Player player)
        {
            ForgetOtherWorlds();
            TerrainEdit edit = _done.LastOrDefault();
            string problem = edit == null ? "Nothing to undo with the hoe or the cultivator" : FindProblem(player, edit);
            if (problem != null)
            {
                return problem;
            }

            if (edit.Plants.Count > 0 && !RemovePlants(edit))
            {
                _done.Remove(edit);
                return $"{edit.Describe()} has grown or is gone, and cannot be undone";
            }

            MaterialBalance refund = new MaterialBalance();
            refund.Add(edit.Cost, -1);
            refund.Settle(player, edit.IsCheated);
            Restore(edit, zone => zone.Before);
            _done.Remove(edit);
            _undone.Add(edit);
            return $"Undid: {edit.Describe()}";
        }

        public string Redo(Player player)
        {
            ForgetOtherWorlds();
            TerrainEdit edit = _undone.LastOrDefault();
            string problem = edit == null ? "Nothing to redo with the hoe or the cultivator" : FindProblem(player, edit);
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
            edit.Plants.ForEach(plant => PlantRecorder.PlantAgain(player, plant, edit.IsCheated));
            _undone.Remove(edit);
            _done.Add(edit);
            return $"Did again: {edit.Describe()}";
        }

        /// <summary>Only plants that are still there are removed and paid back. Returns false when there are none.</summary>
        private static bool RemovePlants(TerrainEdit edit)
        {
            List<PlantedPiece> remaining = edit.Plants.FindAll(plant => plant.FindObject() != null);
            if (remaining.Count == 0)
            {
                return false;
            }

            remaining.ForEach(plant => plant.Remove());
            edit.Plants = remaining;
            edit.Cost = PlantedPiece.CostOf(remaining);
            return true;
        }

        /// <summary>Somebody can have put up a ward since the ground was changed.</summary>
        private static string FindProblem(Player player, TerrainEdit edit)
        {
            string problem = FindDistanceProblem(player, edit);
            if (problem != null)
            {
                return problem;
            }

            List<Vector3> places = edit.Plants.Count > 0 ? edit.Plants.ConvertAll(plant => plant.Position) : PlacesIn(edit);
            if (places.Exists(Location.IsInsideNoBuildLocation))
            {
                return "$msg_nobuildzone";
            }

            bool hasAccess = edit.Plants.Count > 0
                ? places.TrueForAll(place => PrivateArea.CheckAccess(place, 0f, false))
                : PrivateArea.CheckAccess(edit.Centre, edit.Reach, false);
            return hasAccess ? null : "$msg_privatezone";
        }

        /// <summary>The middle and eight places along the edge.</summary>
        private static List<Vector3> PlacesIn(TerrainEdit edit)
        {
            const int PlacesAlongEdge = 8;
            return Enumerable.Range(0, PlacesAlongEdge)
                .Select(i => edit.Centre + (Quaternion.Euler(0f, i * 360f / PlacesAlongEdge, 0f) * Vector3.forward * edit.Reach))
                .Append(edit.Centre)
                .ToList();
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
            if (edit.Zones.Count == 0)
            {
                return;
            }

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
