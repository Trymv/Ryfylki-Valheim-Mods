using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Adds poles under a planned roof, only where it would fall down without them. The first kind of pole that is
    /// strong enough is used: stone roofs need more than a log can carry.
    /// </summary>
    internal sealed class RoofSupports
    {
        private const int RoofLayer = 0;
        private const int PoleLayer = 1;
        private const float DepthBelowRoof = 0.05f;
        private const float LargestDepthBelowRoof = 0.3f;
        private const float SmallestDistanceToWall = 0.6f;
        private const float SmallestImprovement = 0.3f;
        private const float LargestReachOfPole = 6f;
        private const float SpotSize = 0.5f;
        private const int MostPoles = 60;
        private const int CandidatesPerPole = 14;

        // For each kind of pole. The preview stops for this long when a new large roof is planned.
        private const long MostMilliseconds = 700;
        private const float SecondsBetweenUpdates = 3f;

        // A pole gives away some of its strength, so it must be able to carry a good deal more than the roof needs.
        private const float StrengthMargin = 1.5f;

        private static List<Vector3> _lastPositions;
        private static string _lastCircumstances;
        private static string _lastPieceName;
        private static float _lastTime = float.NegativeInfinity;
        private static Findings _lastFindings;

        private static readonly string[] PoleNames = { "wood_pole2", "wood_pole_log", "woodiron_pole" };

        private readonly Player _player;
        private readonly SupportMaterial _material;
        private readonly IReadOnlyList<PlannedPiece> _roof;
        private readonly IReadOnlyList<Vector2> _boundary;
        private readonly FloorFrame _frame;
        private readonly SupportScene _scene;
        private readonly List<SupportScene.SolidPiece> _solids;
        private readonly SupportNetwork _network;

        private RoofSupports(SupportScene scene, Player player, Piece heldPiece, BuildPlan roof, IReadOnlyList<Vector2> boundary, FloorFrame frame)
        {
            _scene = scene;
            _player = player;
            _material = SupportReader.MaterialOf(heldPiece).Value;
            _boundary = boundary;
            _frame = frame;
            _roof = roof.Pieces;
            _solids = _roof.Select(planned => _scene.Add(planned, planned.Piece ?? heldPiece, RoofLayer)).ToList();
            _network = _scene.CreateNetwork(_solids, RoofLayer);
        }

        /// <summary>Returns the roof with the poles it needs, or with a warning when it cannot stay up.</summary>
        public static BuildPlan AddTo(BuildPlan roof, FillRequest request, BuildingSite site, IReadOnlyList<Vector2> boundary, FloorFrame frame)
        {
            Piece heldPiece = PieceShapeCatalog.PrefabOf(request.HeldPiece.gameObject);
            if (heldPiece == null || !SupportReader.MaterialOf(heldPiece).HasValue)
            {
                return roof;
            }

            // The preview asks several times per second, mostly for the same roof.
            string circumstances = DescribeCircumstances(request.Player, heldPiece, site);
            bool isOutdated = circumstances != _lastCircumstances && Time.unscaledTime > _lastTime + SecondsBetweenUpdates;
            if (isOutdated || heldPiece.name != _lastPieceName || !IsSameRoof(roof))
            {
                _lastFindings = FindFor(request.Player, heldPiece, roof, boundary, frame);
                _lastPositions = roof.Pieces.Select(planned => planned.Position).ToList();
                _lastCircumstances = circumstances;
                _lastPieceName = heldPiece.name;
                _lastTime = Time.unscaledTime;
            }

            return Combine(roof, _lastFindings);
        }

        /// <summary>The positions follow from where the player aims, so rounding makes them a tiny bit different every time.</summary>
        private static bool IsSameRoof(BuildPlan roof)
        {
            const float Tolerance = 0.02f;
            return _lastPositions != null && _lastPositions.Count == roof.Pieces.Count
                && !roof.Pieces.Where((planned, i) => Vector3.Distance(planned.Position, _lastPositions[i]) > Tolerance).Any();
        }

        /// <summary>
        /// Everything else that decides which poles are needed and possible. The support of new walls takes a while to
        /// settle, because they start with full support.
        /// </summary>
        private static string DescribeCircumstances(Player player, Piece heldPiece, BuildingSite site)
        {
            int strength = Mathf.RoundToInt(site.Pieces.Where(BuildingSite.IsStanding).Sum(SupportReader.StrengthOf) * 2f);
            string stations = string.Concat(KnownPoles(player).Select(pole => BuildRunner.HasStation(player, pole) ? '1' : '0'));
            int weight = Mathf.RoundToInt(player.GetInventory().GetTotalWeight());
            return $"{heldPiece.name} {site.Pieces.Count} {strength} {stations} {weight} {player.NoCostCheat()} {BuildingToolsPlugin.Instance.HasAutomaticSupports.Value}";
        }

        /// <summary>The roof itself is still fine to build when the poles cannot be worked out.</summary>
        private static Findings FindFor(Player player, Piece heldPiece, BuildPlan roof, IReadOnlyList<Vector2> boundary, FloorFrame frame)
        {
            try
            {
                using (SupportScene scene = new SupportScene())
                {
                    return new RoofSupports(scene, player, heldPiece, roof, boundary, frame).Find();
                }
            }
            catch (Exception exception)
            {
                BuildingToolsPlugin.Log.LogError($"Could not find out where the roof needs poles: {exception}");
                return new Findings();
            }
        }

        private Findings Find()
        {
            float[] support = _network.Solve();
            int fallingCount = CountFalling(support);
            if (fallingCount == 0 || !BuildingToolsPlugin.Instance.HasAutomaticSupports.Value)
            {
                Log($"{_roof.Count} roof pieces, {fallingCount} would fall without poles");
                return new Findings { FallingCount = fallingCount };
            }

            List<PoleSet> attempts = new List<PoleSet>();
            foreach (Piece pole in KnownPoles(_player)
                .Where(pole => SupportReader.MaterialOf(pole)?.Max >= SupportNetwork.NeededBy(_material) * StrengthMargin)
                .TakeWhile(_ => !attempts.Exists(attempt => attempt.FallingCount == 0 && attempt.IsBuildable)))
            {
                PoleSet attempt = PlacePoles(pole, support, fallingCount);
                attempt.IsBuildable = attempt.FallingCount < fallingCount && CanBuild(pole, attempt.Pieces.Count);
                attempts.Add(attempt);
            }

            List<PoleSet> byResult = attempts.OrderBy(attempt => attempt.FallingCount).ToList();
            PoleSet best = byResult.Find(attempt => attempt.IsBuildable);
            PoleSet missing = byResult.Find(attempt => attempt.FallingCount < (best?.FallingCount ?? fallingCount));
            return new Findings
            {
                FallingCount = best?.FallingCount ?? fallingCount,
                Poles = best,
                Advice = missing == null
                    ? "Stronger poles or more walls are needed."
                    : $"{missing.Pieces.Count} x {missing.PoleName} would help, but the materials or the crafting station are not here."
            };
        }

        private static BuildPlan Combine(BuildPlan roof, Findings findings)
        {
            bool hasRoomForPoles = findings.Poles != null
                && findings.Poles.Pieces.Count + roof.Pieces.Count <= BuildingToolsPlugin.Instance.MaximumPieceCount.Value;
            BuildPlan plan = hasRoomForPoles
                ? BuildPlan.Ready(findings.Poles.Pieces.Concat(roof.Pieces).ToList(), findings.Poles.Faces.Concat(roof.Faces).ToList())
                    .WithNote($"{findings.Poles.Pieces.Count} of the pieces are poles that keep the roof up")
                : roof;
            if (findings.Poles != null && !hasRoomForPoles)
            {
                return roof.WithNote("Warning: this roof needs poles, but with them it has more pieces than the settings allow. Parts of it will fall.");
            }

            return findings.FallingCount == 0
                ? plan
                : plan.WithNote($"Warning: about {findings.FallingCount} pieces are too far from a wall and will fall. {findings.Advice}");
        }

        private static void Log(string text)
        {
            if (BuildingToolsPlugin.Instance.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo("Roof supports: " + text);
            }
        }

        /// <summary>The station and the materials for the poles alone. The roof is checked with everything else later.</summary>
        private bool CanBuild(Piece pole, int count)
        {
            MaterialBalance cost = new MaterialBalance();
            cost.AddPieces(pole, MaterialBalance.IsFree(_player, pole) ? 0 : count);
            return BuildRunner.HasStation(_player, pole) && cost.CanAfford(_player);
        }

        private static IEnumerable<Piece> KnownPoles(Player player)
        {
            return PoleNames
                .Select(poleName => ZNetScene.instance.GetPrefab(poleName)?.GetComponent<Piece>())
                .Where(pole => pole != null && PieceShapeCatalog.ShapeOf(pole.gameObject).Pole != null)
                .Where(pole => player.NoCostCheat() || player.HaveRequirements(pole, Player.RequirementMode.IsKnown));
        }

        private PoleSet PlacePoles(Piece pole, float[] supportAtStart, int fallingAtStart)
        {
            Stopwatch clock = Stopwatch.StartNew();
            PoleSet poles = new PoleSet { FallingCount = fallingAtStart, PoleName = Localization.instance.Localize(pole.m_name) };
            Dictionary<Vector2Int, Column> columns = new Dictionary<Vector2Int, Column>();
            Attempt best = new Attempt { Support = supportAtStart, Shortage = ShortageOf(supportAtStart) };
            bool isHelping = true;
            while (isHelping && clock.ElapsedMilliseconds < MostMilliseconds && best.Shortage > 0f && poles.ColumnCount < MostPoles)
            {
                Attempt next = FindBestPole(pole, poles, best, columns);
                isHelping = next.Column != null;
                if (isHelping)
                {
                    best = next;
                    poles.Add(next.Column, CountFalling(next.Support));
                }
            }

            Log($"{_roof.Count} roof pieces, {fallingAtStart} would fall without poles, {poles.FallingCount} with {poles.ColumnCount} x {pole.name} ({clock.ElapsedMilliseconds} ms)");
            return poles;
        }

        /// <summary>The attempt has no column when no pole helps enough.</summary>
        private Attempt FindBestPole(Piece pole, PoleSet poles, Attempt before, Dictionary<Vector2Int, Column> columns)
        {
            Attempt best = new Attempt { Support = before.Support, Shortage = before.Shortage - SmallestImprovement };
            foreach (Vector3 spot in FindSpots(before.Support))
            {
                Vector2Int key = SpotNumber(spot);
                if (!columns.TryGetValue(key, out Column column))
                {
                    column = CreateColumn(pole, spot);
                    columns.Add(key, column);
                }

                if (column != null)
                {
                    float[] support = _network.SolveWith(before.Support, poles.ContactsWith(column), column.Contacts.Keys);
                    float shortage = ShortageOf(support);
                    best = shortage < best.Shortage ? new Attempt { Column = column, Support = support, Shortage = shortage } : best;
                }
            }

            return best;
        }

        /// <summary>
        /// Below the middle and below the corners of the weak pieces, because a pole at a corner carries up to four of
        /// them. Trying all of them would take too long for large roofs, so a few spread over the weak area must do.
        /// </summary>
        private List<Vector3> FindSpots(float[] support)
        {
            List<Vector3> spots = Enumerable.Range(0, _roof.Count)
                .Where(i => !_network.IsStable(i, support[i]) && _roof[i].Outlines != null && _roof[i].Outlines.Count > 0)
                .SelectMany(i => _roof[i].Outlines[0].Append(MiddleOf(_roof[i].Outlines[0])))
                .GroupBy(SpotNumber)
                .Select(sameSpot => sameSpot.First())
                .Where(IsFreeSpot)
                .ToList();
            float step = Mathf.Max(1f, spots.Count / (float)CandidatesPerPole);
            return Enumerable.Range(0, Mathf.Min(spots.Count, CandidatesPerPole)).Select(i => spots[Mathf.FloorToInt((i + 0.5f) * step)]).ToList();
        }

        private static Vector3 MiddleOf(IReadOnlyList<Vector3> outline) => outline.Aggregate(Vector3.zero, (sum, corner) => sum + corner) / outline.Count;

        private static Vector2Int SpotNumber(Vector3 spot) => new Vector2Int(Mathf.RoundToInt(spot.x / SpotSize), Mathf.RoundToInt(spot.z / SpotSize));

        private int CountFalling(float[] support) => support.Where((value, i) => !_network.IsStable(i, value)).Count();

        private float ShortageOf(float[] support) => support.Select((value, i) => _network.ShortageOf(i, value)).Sum();

        private bool IsFreeSpot(Vector3 position)
        {
            Vector2 spot = _frame.ToPlan(position);
            return PolygonMath.Contains(_boundary, spot) && Enumerable.Range(0, _boundary.Count).All(i =>
                PolygonMath.DistanceToSegment(_boundary[i], _boundary[(i + 1) % _boundary.Count], spot) > SmallestDistanceToWall);
        }

        /// <summary>Null when there is no space for poles here, or when they do not reach the roof.</summary>
        private Column CreateColumn(Piece pole, Vector3 surface)
        {
            PoleShape shape = PieceShapeCatalog.ShapeOf(pole.gameObject).Pole;
            BuildPlan plan = PoleExtender.PlanColumn(shape, surface + (Vector3.down * DepthAt(surface, shape)), Quaternion.identity);
            if (plan.Pieces.Count == 0)
            {
                return null;
            }

            List<SupportScene.SolidPiece> solids = plan.Pieces.Select(planned =>
            {
                planned.Piece = pole;
                return _scene.Add(planned, pole, PoleLayer);
            }).ToList();
            float[] support = _scene.CreateNetwork(solids, PoleLayer).Solve();
            Dictionary<int, List<SupportContact>> contacts = new Dictionary<int, List<SupportContact>>();
            foreach (int piece in Enumerable.Range(0, _solids.Count).Where(i => IsNear(_solids[i], surface)))
            {
                List<SupportContact> found = _scene.FindPlannedContacts(_solids[piece], PoleLayer)
                    .Select(contact => SupportContact.WithStanding(support[solids.IndexOf(contact.Other)], contact.Towards, contact.Distance))
                    .ToList();
                if (found.Count > 0)
                {
                    contacts.Add(piece, found);
                }
            }

            _scene.Remove(solids);
            return contacts.Count == 0 ? null : new Column(plan, contacts);
        }

        private static bool IsNear(SupportScene.SolidPiece solid, Vector3 surface)
        {
            Vector3 offset = solid.Planned.Position - surface;
            return Mathf.Abs(offset.x) < LargestReachOfPole && Mathf.Abs(offset.z) < LargestReachOfPole;
        }

        /// <summary>The steeper the roof, the lower the pole must end, or its corners stick out through the roof.</summary>
        private float DepthAt(Vector3 surface, PoleShape pole)
        {
            float steepest = _roof.Where(planned => planned.Outlines != null && planned.Outlines.Count > 0 && Vector3.Distance(planned.Position, surface) < LargestReachOfPole * 0.5f)
                .Select(planned => SlopeOf(planned.Outlines[0]))
                .DefaultIfEmpty(0f)
                .Max();
            return Mathf.Min(LargestDepthBelowRoof, DepthBelowRoof + (steepest * pole.Width * 0.5f));
        }

        private static float SlopeOf(IReadOnlyList<Vector3> outline)
        {
            Vector3 normal = Vector3.zero;
            for (int i = 1; i < outline.Count - 1; i++)
            {
                normal += Vector3.Cross(outline[i] - outline[0], outline[i + 1] - outline[0]);
            }

            return new Vector2(normal.x, normal.z).magnitude / Mathf.Max(0.0001f, Mathf.Abs(normal.y));
        }

        private sealed class Attempt
        {
            public Column Column { get; set; }

            public float[] Support { get; set; }

            public float Shortage { get; set; }
        }

        private sealed class Column
        {
            public Column(BuildPlan plan, Dictionary<int, List<SupportContact>> contacts)
            {
                Plan = plan;
                Contacts = contacts;
            }

            public BuildPlan Plan { get; }

            /// <summary>What the roof pieces get from this column, by the number of the roof piece.</summary>
            public Dictionary<int, List<SupportContact>> Contacts { get; }
        }

        private sealed class Findings
        {
            public int FallingCount { get; set; }

            /// <summary>Null when no poles are needed, or none can be built.</summary>
            public PoleSet Poles { get; set; }

            public string Advice { get; set; }
        }

        private sealed class PoleSet
        {
            private readonly List<Column> _columns = new List<Column>();

            public int ColumnCount => _columns.Count;

            public List<PlannedPiece> Pieces { get; } = new List<PlannedPiece>();

            public List<PreviewFace> Faces { get; } = new List<PreviewFace>();

            public int FallingCount { get; set; }

            public string PoleName { get; set; }

            public bool IsBuildable { get; set; }

            public void Add(Column column, int fallingCount)
            {
                _columns.Add(column);

                // From the ground up, so every pole has support from the start.
                Pieces.AddRange(column.Plan.Pieces.Reverse());
                Faces.AddRange(column.Plan.Faces);
                FallingCount = fallingCount;
            }

            /// <summary>The contacts of all columns so far and of one more.</summary>
            public Dictionary<int, List<SupportContact>> ContactsWith(Column extra)
            {
                return _columns.Append(extra).SelectMany(column => column.Contacts)
                    .GroupBy(contacts => contacts.Key)
                    .ToDictionary(piece => piece.Key, piece => piece.SelectMany(contacts => contacts.Value).ToList());
            }
        }
    }
}
