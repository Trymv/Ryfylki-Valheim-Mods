using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Picks ripe crops in the work area and plants new ones on cultivated ground. The crops decide how fast it goes.</summary>
    internal sealed class FarmerJob : ShiftJob
    {
        /// <summary>Places that are looked at in each search, because measuring takes time.</summary>
        private const int PlacesInSearch = 250;
        private const float SpaceBetween = 0.1f;
        private const float WaterLevel = 30f;
        private const int MostCarried = 60;
        private const float SecondsToAvoid = 60f;
        private const float SecondsForWork = 1.2f;

        /// <summary>To walk to a crop, harvest it and plant the next, when nobody sees it.</summary>
        private const float SecondsForCrop = 5f;

        private static readonly int s_blockingLayers = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid");
        private static readonly Collider[] s_found = new Collider[16];

        private readonly Dictionary<Pickable, float> _avoidedUntil = new Dictionary<Pickable, float>();
        private int _nextPlace;

        protected override bool TakesBreaks => false;

        public override string JobProblem(CommanderTable table, SettlerRecord settler)
        {
            string problem = JobList.ChestProblem(table, settler);
            if (problem != null)
            {
                return problem;
            }

            if (settler.WorkArea.IsEmpty)
            {
                return "Needs a work area";
            }

            if (ToolBox.FindCultivator(settler) == null)
            {
                return "Needs a cultivator in a tool slot";
            }

            return ShareSources.HasChosen(settler, SettlerJob.Farmer) ? null : "Choose what to grow";
        }

        public override void WorkAway(CommanderTable table, SettlerRecord settler, float workSeconds, WorkTime time)
        {
            Container chest = table.Objects.FindChest(settler.ChestId);
            SteadyHarvest.Take(StandIn(settler.WorkArea, SharedWork.ShareByPlace(table, SettlerJob.Farmer)), time.Seconds, workSeconds, _ => SecondsForCrop, kind =>
            {
                Goods.AddTimes(settler.Carried, Research.YieldOf(table, SettlerJob.Farmer), found => Goods.AddPicked(found, kind.Plant.m_grownPrefabs[0].GetComponent<Pickable>()));
                return TreePlanter.TryTakeSeeds(settler, chest, kind);
            });
        }

        protected override bool MustDeliver(SettlerMind mind) => mind.Settler.Carried.Values.Sum() >= MostCarried;

        protected override Errand FindErrand(SettlerMind mind) => FindHarvest(mind) ?? FindPlanting(mind);

        private Errand FindHarvest(SettlerMind mind)
        {
            Pickable crop = Forest.FindIn<Pickable>(mind.Settler.WorkArea)
                .Where(plant => CropKinds.IsRipe(plant) && !IsAvoided(plant) && SettlerBody.All.All(other => other == mind.Body || other.Goal != plant))
                .OrderBy(plant => Vector3.Distance(plant.transform.position, mind.transform.position))
                .FirstOrDefault();
            return crop == null ? null : new Errand
            {
                Goal = crop,
                Place = crop.transform.position,
                Focus = crop.transform.position,
                WalkStatus = "Going to a ripe crop",
                WorkStatus = "Harvesting",
                SecondsForEach = SecondsForWork,
                OnDone = () => Harvest(mind, crop),
                OnStuck = () => _avoidedUntil[crop] = Time.time + SecondsToAvoid,
            };
        }

        private bool IsAvoided(Pickable crop) => _avoidedUntil.TryGetValue(crop, out float until) && Time.time < until;

        private static void Harvest(SettlerMind mind, Pickable crop)
        {
            if (!crop.CanBePicked())
            {
                return;
            }

            Goods.AddTimes(mind.Settler.Carried, Research.YieldOf(mind.Table, SettlerJob.Farmer), found => Goods.AddPicked(found, crop));
            crop.m_pickEffector.Create(crop.transform.position, Quaternion.identity);
            ZNetView view = crop.GetComponent<ZNetView>();
            view.ClaimOwnership();
            if (crop.m_respawnTimeMinutes > 0f)
            {
                view.InvokeRPC(ZNetView.Everybody, "RPC_SetPicked", true);
            }
            else
            {
                // It is destroyed at the end of the frame, and must not block the new crop until then.
                crop.gameObject.SetActive(false);
                ZNetScene.instance.Destroy(crop.gameObject);
            }

            mind.Table.Save();
        }

        private Errand FindPlanting(SettlerMind mind)
        {
            Container chest = mind.Table.Objects.FindChest(mind.Settler.ChestId);
            SaplingKind kind = ChooseCrop(mind.Settler, chest);
            if (kind == null)
            {
                IdleReason = "Waiting for crops or seeds";
                return null;
            }

            if (!TryFindPlace(mind.Settler.WorkArea, kind, out Vector3 place))
            {
                IdleReason = "Waiting for crops to grow";
                return null;
            }

            return new Errand
            {
                Place = place,
                Focus = place,
                WalkStatus = "Going to plant",
                WorkStatus = $"Planting {kind.Title}",
                Tool = ToolBox.FindCultivator(mind.Settler),
                SecondsForEach = SecondsForWork,
                OnDone = () => Plant(mind, chest, kind, place),
            };
        }

        private static void Plant(SettlerMind mind, Container chest, SaplingKind kind, Vector3 place)
        {
            if (CanGrowAt(kind, place) && TreePlanter.TryTakeSeeds(mind.Settler, chest, kind))
            {
                GameObject planted = Object.Instantiate(kind.Prefab, place, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                planted.GetComponent<Piece>().m_placeEffect.Create(place, Quaternion.identity);
                mind.Table.Save();
            }
        }

        private static SaplingKind ChooseCrop(SettlerRecord settler, Container chest)
        {
            Heightmap.Biome biome = Heightmap.FindBiome(settler.WorkArea.Center);
            List<string> available = CropKinds.All
                .Where(kind => (kind.Plant.m_biome & biome) != 0 && TreePlanter.HasSeeds(settler, chest, kind))
                .Select(kind => kind.Prefab.name)
                .ToList();
            return CropKinds.Find(SharedChoice.Next(settler.SharesOf(SettlerJob.Farmer).Amounts, CountCrops(settler.WorkArea), available));
        }

        /// <summary>How many crops of each kind stand on the field, ripe ones too.</summary>
        /// <param name="shareAt">Which part of a crop counts.</param>
        private static Dictionary<SaplingKind, float> StandIn(AreaRectangle area, System.Func<Vector3, float> shareAt)
        {
            Dictionary<string, float> small = SumByName(Forest.FindIn<Plant>(area), shareAt);
            Dictionary<string, float> ripe = SumByName(Forest.FindIn<Pickable>(area).Where(CropKinds.IsRipe), shareAt);
            return CropKinds.All
                .Select(kind => (Kind: kind, Count: SumOf(small, kind.Prefab.name) + SumOf(ripe, CropKinds.RipeNameOf(kind))))
                .Where(crop => crop.Count > 0f)
                .ToDictionary(crop => crop.Kind, crop => crop.Count);
        }

        private static Dictionary<string, float> SumByName(IEnumerable<Component> plants, System.Func<Vector3, float> shareAt)
        {
            return plants.GroupBy(plant => Utils.GetPrefabName(plant.gameObject)).ToDictionary(group => group.Key, group => group.Sum(plant => shareAt(plant.transform.position)));
        }

        private static float SumOf(Dictionary<string, float> sums, string name) => sums.TryGetValue(name, out float sum) ? sum : 0f;

        private static Dictionary<string, int> CountCrops(AreaRectangle area)
        {
            return Forest.FindIn<Plant>(area)
                .Select(plant => Utils.GetPrefabName(plant.gameObject))
                .GroupBy(name => name)
                .ToDictionary(group => group.Key, group => group.Count());
        }

        /// <summary>Goes along the rows of the field. The next search goes on where this one ends.</summary>
        private bool TryFindPlace(AreaRectangle area, SaplingKind kind, out Vector3 place)
        {
            float step = kind.Plant.m_growRadius * 2f + SpaceBetween;
            int columns = Mathf.Max(1, Mathf.FloorToInt(area.Width / step));
            int rows = Mathf.Max(1, Mathf.FloorToInt(area.Length / step));
            place = Vector3.zero;
            bool isFound = false;
            for (int checkedPlaces = 0; checkedPlaces < Mathf.Min(PlacesInSearch, columns * rows) && !isFound; checkedPlaces++)
            {
                _nextPlace = (_nextPlace + 1) % (columns * rows);
                Vector3 point = area.PointAt((_nextPlace % columns + 0.5f) / columns, (_nextPlace / columns + 0.5f) / rows);
                isFound = IsCultivated(point) && TreePlanter.TryFindGround(point, out place) && CanGrowAt(kind, place);
            }

            return isFound;
        }

        private static bool IsCultivated(Vector3 point)
        {
            Heightmap ground = Heightmap.FindHeightmap(point);
            return ground != null && ground.IsCultivated(point);
        }

        private static bool CanGrowAt(SaplingKind kind, Vector3 place)
        {
            bool isGroundRight = (Heightmap.FindBiome(place) & kind.Plant.m_biome) != 0 && place.y > WaterLevel && IsCultivated(place);
            return isGroundRight && Physics.OverlapSphereNonAlloc(place, kind.Plant.m_growRadius, s_found, s_blockingLayers) == 0;
        }
    }
}
