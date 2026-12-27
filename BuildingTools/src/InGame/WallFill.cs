using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans how high the ground can be filled beside walls, without coming out on the other side of them.</summary>
    internal static class WallFill
    {
        private const double PreviewSecondsPerFrame = 0.002;

        // The preview is made again now and then, in case something was built or broken.
        private const float SecondsBetweenPreviews = 3f;
        private const float SecondsUntilOld = 5f;
        private const float SecondsToHoldStill = 0.1f;
        private const float LargestDistance = 0.1f;
        private const float LargestHeightDifference = 0.05f;

        private static FillJob _running;
        private static FillJob _finished;
        private static BrushShape _aimedShape;
        private static float _aimedHeight;
        private static float _aimTime;

        /// <summary>The new heights of the points that should change, by their place in whole metres.</summary>
        public static IReadOnlyDictionary<(int X, int Y), float> Plan(BrushShape shape, float targetHeight)
        {
            if (!IsFor(_finished, shape, targetHeight) || AgeOf(_finished) > SecondsUntilOld)
            {
                _finished = IsFor(_running, shape, targetHeight) ? _running : new FillJob(shape, targetHeight);
                _finished.FinishNow();
                _running = null;
            }

            return _finished.Result;
        }

        /// <summary>Null until the plan for this place is ready. Call WorkOnPreview in every frame to get there.</summary>
        public static IReadOnlyDictionary<(int X, int Y), float> FindPreview(BrushShape shape, float targetHeight)
        {
            return IsFor(_finished, shape, targetHeight) ? _finished.Result : null;
        }

        /// <summary>
        /// Looking for walls takes long beside a large house, so each frame only does a little of it, and nothing while
        /// the player looks around.
        /// </summary>
        public static void WorkOnPreview(BrushShape shape, float targetHeight)
        {
            bool isStill = _aimedShape.IsAlmost(shape, LargestDistance) && Mathf.Abs(_aimedHeight - targetHeight) < LargestHeightDifference;
            if (!isStill)
            {
                _aimedShape = shape;
                _aimedHeight = targetHeight;
                _aimTime = Time.unscaledTime;
                _running = null;
                return;
            }

            bool isNeeded = !IsFor(_finished, shape, targetHeight) || AgeOf(_finished) > SecondsBetweenPreviews;
            if (_running == null && isNeeded && Time.unscaledTime - _aimTime > SecondsToHoldStill)
            {
                _running = new FillJob(shape, targetHeight);
            }

            if (_running != null && _running.Work(PreviewSecondsPerFrame))
            {
                _finished = _running;
                _running = null;
            }
        }

        /// <summary>Call this when the ground has changed.</summary>
        public static void Forget()
        {
            _running = null;
            _finished = null;
        }

        public static (int X, int Y) KeyOf(Vector2 point) => (Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.y));

        private static bool IsFor(FillJob job, BrushShape shape, float targetHeight)
        {
            return job != null && Mathf.Abs(job.TargetHeight - targetHeight) < LargestHeightDifference && job.Shape.IsAlmost(shape, LargestDistance);
        }

        private static float AgeOf(FillJob job) => Time.unscaledTime - job.StartTime;
    }

    /// <summary>One plan. The game can only be asked about walls between frames, but the calculation runs beside it.</summary>
    internal sealed class FillJob
    {
        private readonly Dictionary<(int X, int Y), float> _before = new Dictionary<(int X, int Y), float>();
        private readonly Dictionary<(int X, int Y), float> _wanted = new Dictionary<(int X, int Y), float>();
        private readonly IEnumerator _search;
        private Task<Dictionary<(int X, int Y), float>> _calculation;

        public FillJob(BrushShape shape, float targetHeight)
        {
            Shape = shape;
            TargetHeight = targetHeight;
            StartTime = Time.unscaledTime;
            ReadGround();
            _search = Search();
        }

        public BrushShape Shape { get; }

        public float TargetHeight { get; }

        public float StartTime { get; }

        /// <summary>Empty until the job is finished, and when nothing can be filled.</summary>
        public IReadOnlyDictionary<(int X, int Y), float> Result { get; private set; } = new Dictionary<(int X, int Y), float>();

        /// <summary>Returns true when the plan is ready.</summary>
        public bool Work(double seconds)
        {
            Stopwatch time = Stopwatch.StartNew();
            while (_calculation == null && time.Elapsed.TotalSeconds < seconds)
            {
                TakeStep();
            }

            bool isReady = _calculation != null && _calculation.IsCompleted;
            if (isReady)
            {
                TakeResult();
            }

            return isReady;
        }

        /// <summary>For a click, which cannot wait.</summary>
        public void FinishNow()
        {
            while (_calculation == null)
            {
                TakeStep();
            }

            ((IAsyncResult)_calculation).AsyncWaitHandle.WaitOne();
            TakeResult();
        }

        private void TakeStep()
        {
            // After an error the search is over without a calculation, and waiting for one would never end.
            if (!_search.MoveNext() && _calculation == null)
            {
                _calculation = Task.FromResult(new Dictionary<(int X, int Y), float>());
            }
        }

        private void TakeResult()
        {
            if (_calculation.IsFaulted)
            {
                BuildingToolsPlugin.Log.LogError($"Fill could not be planned: {_calculation.Exception}");
                return;
            }

            Result = _calculation.Result;
        }

        private void ReadGround()
        {
            float reach = Shape.Reach + FillSurvey.Margin + 1f;
            foreach (TerrainZone zone in TerrainZone.FindForReading(new Vector3(Shape.Centre.x, TargetHeight, Shape.Centre.y), reach))
            {
                foreach ((int x, int y) in TerrainEditor.PointsAround(zone, Shape.Centre, reach))
                {
                    _before[WallFill.KeyOf(zone.PointAt(x, y))] = zone.HeightAt(x, y);
                }

                foreach ((int x, int y) in TerrainEditor.PointsWithin(zone, Shape, Shape.Radius))
                {
                    _wanted[WallFill.KeyOf(zone.PointAt(x, y))] = TargetHeight + Shape.RiseAt(zone.PointAt(x, y));
                }
            }
        }

        /// <summary>Ends by starting the calculation.</summary>
        private IEnumerator Search()
        {
            FillSurvey survey = new FillSurvey(Shape, TargetHeight, _before);
            List<SupportBox> boxes = survey.FindSupportBoxes();
            yield return null;
            foreach (object step in survey.FindSpotsInSteps())
            {
                yield return step;
            }

            (int X, int Y)? start = survey.FindStart();
            if (!start.HasValue)
            {
                _calculation = Task.FromResult(new Dictionary<(int X, int Y), float>());
                yield break;
            }

            FillBoundary boundary = new FillBoundary(survey.Spots, survey.IsClearBetween);
            foreach (object step in boundary.SpreadInSteps(start.Value))
            {
                yield return step;
            }

            _calculation = Task.Run(() => GroundSupport.PlanFill(_before, _wanted, boundary.FindArea(survey.SpotsPerMetre), survey.FirstSpot, boxes));
        }
    }

    /// <summary>Looks for walls and floors at small spots all over the area that will be filled.</summary>
    internal sealed class FillSurvey
    {
        /// <summary>How far outside the shape walls are looked for, in metres.</summary>
        public const float Margin = 1.5f;

        // Small spots let the ground come closer to thin walls, but take too long for a large shape.
        private const int SpotsPerMetreWhenSmall = 8;
        private const int SpotsPerMetreWhenLarge = 4;

        // With large spots nothing is dug below floors, because the slope there could show in the corner of a room.
        private const float LargestSmallReach = 4.5f;

        // Of the distance between two spots. A little more than half, so that no wall is so thin that it is missed.
        private const float NearShare = 0.52f;
        private const float SupportDistance = 0.15f;
        private const float AlmostNothing = 0.01f;
        private const float LowestColumn = 0.3f;
        private const float FloorCover = 0.03f;
        private const float LongestStartDistance = 1f;
        private const float TallestBuilding = 100f;

        // Crops have their own layer, so they do not stop the earth.
        private static readonly int BuildingLayer = LayerMask.GetMask("piece");

        private readonly BrushShape _shape;
        private readonly float _targetHeight;
        private readonly IReadOnlyDictionary<(int X, int Y), float> _ground;
        private readonly Collider[] _colliders;
        private readonly List<Bounds> _buildings;
        private readonly int _spotsPerSide;
        private readonly float _spotSize;
        private readonly float _nearDistance;

        public FillSurvey(BrushShape shape, float targetHeight, IReadOnlyDictionary<(int X, int Y), float> ground)
        {
            _shape = shape;
            _targetHeight = targetHeight;
            _ground = ground;
            SpotsPerMetre = shape.Reach > LargestSmallReach ? SpotsPerMetreWhenLarge : SpotsPerMetreWhenSmall;
            _spotSize = 1f / SpotsPerMetre;
            _nearDistance = _spotSize * NearShare;
            float reach = shape.Reach + Margin;
            FirstSpot = (Mathf.FloorToInt((shape.Centre.x - reach) / _spotSize), Mathf.FloorToInt((shape.Centre.y - reach) / _spotSize));
            _spotsPerSide = Mathf.CeilToInt(reach * 2f / _spotSize) + 1;
            _colliders = FindColliders(reach);
            _buildings = FindBuildings();
            Spots = new FillSpot[_spotsPerSide, _spotsPerSide];
        }

        public int SpotsPerMetre { get; }

        public (int X, int Y) FirstSpot { get; }

        public FillSpot[,] Spots { get; }

        /// <summary>The free spot closest to where the player aims. Null when there is none on this side of the walls.</summary>
        public (int X, int Y)? FindStart()
        {
            int reach = Mathf.CeilToInt(LongestStartDistance / _spotSize);
            int middleX = Mathf.RoundToInt(_shape.Centre.x / _spotSize) - FirstSpot.X;
            int middleY = Mathf.RoundToInt(_shape.Centre.y / _spotSize) - FirstSpot.Y;
            Column aim = ColumnAt(_shape.Centre);
            return (from x in Enumerable.Range(middleX - reach, (reach * 2) + 1)
                    from y in Enumerable.Range(middleY - reach, (reach * 2) + 1)
                    where Exists(x, y) && Spots[x, y].Kind == FillSpotKind.Open
                    orderby (PlaceOf(x, y) - _shape.Centre).sqrMagnitude
                    select ((int X, int Y)?)(x, y))
                .FirstOrDefault(spot => IsClear(aim, ColumnAt(PlaceOf(spot.Value.X, spot.Value.Y))));
        }

        public bool IsClearBetween((int X, int Y) from, (int X, int Y) to)
        {
            return IsClear(ColumnAt(PlaceOf(from.X, from.Y)), ColumnAt(PlaceOf(to.X, to.Y)));
        }

        private static bool IsClear(Column from, Column to)
        {
            return Array.TrueForAll(new[] { 0.05f, 0.5f, 0.95f }, share =>
                !Physics.Linecast(from.PointAt(share), to.PointAt(share), BuildingLayer, QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(to.PointAt(share), from.PointAt(share), BuildingLayer, QueryTriggerInteraction.Ignore));
        }

        /// <summary>The same boxes as in WearNTear.SetupColliders, where the game looks for what carries a piece.</summary>
        public List<SupportBox> FindSupportBoxes()
        {
            return _colliders.Where(collider => collider.GetComponentInParent<WearNTear>() != null).Select(SupportBoxOf).ToList();
        }

        private static SupportBox SupportBoxOf(Collider collider)
        {
            Vector3 extra = Vector3.one * SupportDistance;
            if (collider is BoxCollider box)
            {
                Transform transform = box.transform;
                Vector3 size = Vector3.Scale(transform.lossyScale, box.size);
                Vector3 halfSize = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) / 2f;
                return new SupportBox(transform.TransformPoint(box.center), new[] { transform.right, transform.up, transform.forward }, halfSize + extra);
            }

            return new SupportBox(collider.bounds.center, new[] { Vector3.right, Vector3.up, Vector3.forward }, collider.bounds.extents + extra);
        }

        private Collider[] FindColliders(float reach)
        {
            return Physics.OverlapBox(
                new Vector3(_shape.Centre.x, _targetHeight, _shape.Centre.y), new Vector3(reach, TallestBuilding, reach), Quaternion.identity, BuildingLayer, QueryTriggerInteraction.Ignore);
        }

        private List<Bounds> FindBuildings()
        {
            return _colliders.Select(collider =>
            {
                Bounds bounds = collider.bounds;
                bounds.Expand(_nearDistance * 2f);
                return bounds;
            }).ToList();
        }

        /// <summary>Fills in Spots, one row per step.</summary>
        public IEnumerable<object> FindSpotsInSteps()
        {
            for (int x = 0; x < _spotsPerSide; x++)
            {
                for (int y = 0; y < _spotsPerSide; y++)
                {
                    Spots[x, y] = FindSpot(PlaceOf(x, y));
                }

                yield return null;
            }
        }

        private FillSpot FindSpot(Vector2 place)
        {
            // Asking about every spot takes too long for a large shape, and most of them are far from any building.
            if (!_buildings.Exists(bounds => IsAboveOrBelow(place, bounds)))
            {
                return new FillSpot(FillSpotKind.Open);
            }

            Column column = ColumnAt(place);
            if (!column.IsTouching(_nearDistance))
            {
                return new FillSpot(FillSpotKind.Open);
            }

            return column.IsTouching(AlmostNothing)
                ? UnderBuilding(column)
                : new FillSpot(FillSpotKind.BesideBuilding);
        }

        private static bool IsAboveOrBelow(Vector2 place, Bounds bounds)
        {
            return place.x >= bounds.min.x && place.x <= bounds.max.x && place.y >= bounds.min.z && place.y <= bounds.max.z;
        }

        /// <summary>A wall that reaches above the new ground hides it. A floor below that height does not.</summary>
        private FillSpot UnderBuilding(Column column)
        {
            Vector3 top = column.PointAt(1f);
            Vector3 bottom = column.PointAt(0f);
            float length = top.y - bottom.y;
            bool isHidden = !Physics.Raycast(top, Vector3.down, out RaycastHit floorTop, length, BuildingLayer, QueryTriggerInteraction.Ignore);
            if (isHidden)
            {
                return new FillSpot(FillSpotKind.InsideBuilding);
            }

            bool hasUnderside = Physics.Raycast(bottom, Vector3.up, out RaycastHit underside, length, BuildingLayer, QueryTriggerInteraction.Ignore);
            float floorTopCovered = floorTop.point.y - FloorCover;
            float ceiling = hasUnderside ? Mathf.Min(underside.point.y + FloorCover, floorTopCovered) : floorTopCovered;
            return new FillSpot(FillSpotKind.InsideBuilding, ceiling, SpotsPerMetre == SpotsPerMetreWhenSmall && CanStandWithoutGround(floorTop.collider));
        }

        /// <summary>Wood and iron can be held by the pieces beside them. Stone falls when it loses the ground.</summary>
        private static bool CanStandWithoutGround(Collider collider)
        {
            WearNTear wear = collider.GetComponentInParent<WearNTear>();
            return wear != null && (wear.m_materialType == WearNTear.MaterialType.Wood
                || wear.m_materialType == WearNTear.MaterialType.HardWood
                || wear.m_materialType == WearNTear.MaterialType.Iron);
        }

        private bool Exists(int x, int y) => x >= 0 && y >= 0 && x < _spotsPerSide && y < _spotsPerSide;

        private Vector2 PlaceOf(int x, int y) => new Vector2((FirstSpot.X + x) * _spotSize, (FirstSpot.Y + y) * _spotSize);

        private Column ColumnAt(Vector2 place)
        {
            int spotX = Mathf.RoundToInt(place.x / _spotSize);
            int spotY = Mathf.RoundToInt(place.y / _spotSize);
            float target = _targetHeight + _shape.RiseAt(place);
            bool isKnown = GroundFill.PointsAround(spotX, spotY, SpotsPerMetre).TrueForAll(_ground.ContainsKey);
            float ground = isKnown ? GroundFill.HeightAt(_ground, spotX, spotY, SpotsPerMetre) : target;
            return new Column(place, ground, Mathf.Max(target, ground + LowestColumn));
        }

        /// <summary>The space between the ground and the new height at one spot.</summary>
        private readonly struct Column
        {
            private readonly Vector2 _place;
            private readonly float _bottom;
            private readonly float _top;

            public Column(Vector2 place, float bottom, float top)
            {
                _place = place;
                _bottom = bottom;
                _top = top;
            }

            public Vector3 PointAt(float share) => new Vector3(_place.x, Mathf.Lerp(_bottom, _top, share), _place.y);

            public bool IsTouching(float distance)
            {
                Vector3 halfSize = new Vector3(distance, (_top - _bottom) / 2f, distance);
                return Physics.CheckBox(PointAt(0.5f), halfSize, Quaternion.identity, BuildingLayer, QueryTriggerInteraction.Ignore);
            }
        }
    }
}
