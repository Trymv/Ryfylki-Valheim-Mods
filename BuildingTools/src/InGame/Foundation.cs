using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans walls downwards, so no gap is left between a building and uneven ground.</summary>
    internal static class Foundation
    {
        private const int MostRows = 40;
        private const float SmallestGap = 0.05f;
        private const float SameHeightTolerance = 0.15f;

        public static BuildPlan Plan(FillRequest request)
        {
            BuildingSite site = new BuildingSite(request.Position);
            StandingWall targetWall = site.TargetWall(request);
            if (targetWall == null)
            {
                return BuildPlan.Refused("Look at a wall to close the gap below it.");
            }

            StandingWall lowest = site.LowestOfStack(targetWall);
            FloorFrame frame = new FloorFrame(new Vector3(lowest.Middle.x, lowest.Bottom, lowest.Middle.z), Quaternion.identity);
            List<StandingWall> row = site.Walls.Where(other => Mathf.Abs(other.Bottom - lowest.Bottom) <= SameHeightTolerance).ToList();
            WalledRoom room = RoomSearch.Find(request, row, frame, lowest);
            List<WallSegment> lines = room != null ? WallFacing.SidesOf(room.Boundary) : ConnectedRuns(row, lowest, frame);
            WallShape wall = WallFacing.AlongLines(request, lines, frame, targetWall);
            FoundationRows rows = new FoundationRows(site, wall, frame, request.ScrollSteps);
            List<CoursePiece> CreateRow(CourseSettings settings) => room != null
                ? WallCoursePlanner.Plan(room.Boundary, settings)
                : lines.SelectMany(run => WallCoursePlanner.PlanOpen(run, settings)).ToList();
            rows.PlanBelow(CreateRow);
            return rows.ToPlan("There is no gap below these walls.");
        }

        public static List<WallSegment> ConnectedRuns(List<StandingWall> walls, StandingWall first, FloorFrame frame)
        {
            float joinDistance = BuildingToolsPlugin.Instance.WallJoinDistance.Value;
            List<WallSegment> segments = walls.ConvertAll(wall => wall.ToSegment(frame));
            List<int> connected = WallRuns.FindConnected(segments, walls.IndexOf(first), joinDistance);
            return WallRuns.FacingOut(WallRuns.Join(connected.Select(i => segments[i]), joinDistance));
        }

        /// <summary>Rows of walls below a height, only where the ground is lower.</summary>
        internal sealed class FoundationRows
        {
            private readonly BuildingSite _site;
            private readonly WallShape _wall;
            private readonly FloorFrame _frame;
            private readonly int _scrollSteps;
            private readonly List<PlannedPiece> _pieces = new List<PlannedPiece>();
            private readonly List<PreviewFace> _faces = new List<PreviewFace>();
            private readonly Dictionary<Vector2Int, float> _groundHeights = new Dictionary<Vector2Int, float>();

            public FoundationRows(BuildingSite site, WallShape wall, FloorFrame frame, int scrollSteps)
            {
                _site = site;
                _wall = wall;
                _frame = frame;
                _scrollSteps = scrollSteps;
            }

            public IReadOnlyList<PlannedPiece> Pieces => _pieces;

            public IReadOnlyList<PreviewFace> Faces => _faces;

            public void PlanBelow(System.Func<CourseSettings, List<CoursePiece>> createRow)
            {
                bool isGapLeft = true;
                for (int row = 1; row <= MostRows && isGapLeft; row++)
                {
                    float bottom = _frame.Origin.y - (row * _wall.Height);
                    FloorFrame rowFrame = _frame.AtHeight(bottom);
                    List<CoursePiece> needed = createRow(WallRowLayout.SettingsFor(_wall, bottom, _scrollSteps))
                        .FindAll(piece => LowestGroundBelow(piece) < bottom + _wall.Height - SmallestGap);
                    isGapLeft = needed.Count > 0;
                    AddMissing(needed, rowFrame);
                }
            }

            public BuildPlan ToPlan(string nothingToDo)
            {
                if (_pieces.Count == 0)
                {
                    return BuildPlan.Refused(nothingToDo);
                }

                return _pieces.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value
                    ? BuildPlan.Refused(BuildPlan.TooLargeMessage())
                    : BuildPlan.Ready(_pieces, _faces);
            }

            private void AddMissing(List<CoursePiece> row, FloorFrame rowFrame)
            {
                foreach (CoursePiece piece in row.Where(piece =>
                    !_site.IsWallAt(rowFrame.ToWorld(piece.Centre), WallRowLayout.ToWorldDirection(piece), _wall.Height)))
                {
                    _pieces.Add(WallRowLayout.ToPiece(piece, _wall, rowFrame));
                    _faces.AddRange(WallRowLayout.FacesOf(piece, _wall, rowFrame));
                }
            }

            private float LowestGroundBelow(CoursePiece piece)
            {
                Vector2 along = piece.Direction * (piece.Length * 0.45f);
                Vector2 across = new Vector2(-piece.Direction.y, piece.Direction.x) * (_wall.Thickness * 0.4f);
                return new[] { -1f, 0f, 1f }
                    .SelectMany(share => new[] { piece.Centre + (along * share) - across, piece.Centre + (along * share) + across })
                    .Min(GroundHeightAt);
            }

            private float GroundHeightAt(Vector2 point)
            {
                const float CellsPerMetre = 5f;
                Vector2Int cell = Vector2Int.RoundToInt(point * CellsPerMetre);
                if (!_groundHeights.TryGetValue(cell, out float height))
                {
                    height = Aim.SolidHeightBelow(_frame.ToWorld(point));
                    _groundHeights.Add(cell, height);
                }

                return height;
            }
        }
    }
}
