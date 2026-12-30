using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Plans walls between the level top of the walls and a sloping roof that rests on them.</summary>
    internal static class GableFiller
    {
        private const float LargestBendDegrees = 3f;
        private const float DeepestRoofBelowWallTop = 0.6f;
        private const float HighestRestingRoof = 0.4f;
        private const float SmallestCoveredShare = 0.9f;
        private const float LargestDistanceToExistingWall = 0.3f;

        /// <summary>Returns null when no roof rests on these walls, so a normal row can be built.</summary>
        public static BuildPlan Plan(BuildingSite site, WallShape wall, WalledRoom room, FloorFrame frame)
        {
            List<RoofSurface> roofs = site.Pieces.Select(RoofSurface.Of)
                .Where(roof => roof != null && roof.Outlines.Any(outline => outline.Max(corner => corner.y) > frame.Origin.y - DeepestRoofBelowWallTop))
                .ToList();
            List<GableRun> runs = roofs.Count == 0
                ? new List<GableRun>()
                : FindRuns(room.Boundary).ConvertAll(run => new GableRun(run, wall, roofs, frame));
            if (runs.Count == 0 || !IsRoofResting(runs))
            {
                return null;
            }

            for (int i = 0; i < runs.Count; i++)
            {
                runs[i].FitCorners(runs[(i + runs.Count - 1) % runs.Count]);
            }

            if (Mathf.Abs(wall.End.z - wall.Start.z) > 0.01f)
            {
                return BuildPlan.Refused("This wall piece cannot be cut to fit under a roof. Choose another wall.");
            }

            List<PlannedPiece> pieces = new List<PlannedPiece>();
            List<PreviewFace> faces = new List<PreviewFace>();
            foreach (GableRun run in runs)
            {
                List<PlannedTile> tiles = run.PlanTiles(site);
                pieces.AddRange(tiles.Select(run.ToPiece));
                faces.AddRange(PreviewFaces.ForTiles(tiles, run.ToPreview));
            }

            if (pieces.Count == 0)
            {
                return BuildPlan.Refused("The roof already rests on the walls everywhere.");
            }

            return pieces.Count > BuildingToolsPlugin.Instance.MaximumPieceCount.Value
                ? BuildPlan.Refused(BuildPlan.TooLargeMessage())
                : BuildPlan.Ready(pieces, faces, "Fills the gap under the roof");
        }

        /// <summary>A roof high above belongs to walls that are not built yet, and a lean-to only touches one side.</summary>
        private static bool IsRoofResting(List<GableRun> runs)
        {
            float totalLength = runs.Sum(run => run.Length);
            return runs.Sum(run => run.CoveredShare * run.Length) >= totalLength * SmallestCoveredShare
                && runs.Min(run => run.LowestRoof) < HighestRestingRoof;
        }

        /// <summary>Joins the walls of the room to straight sides.</summary>
        private static List<WallSegment> FindRuns(IReadOnlyList<Vector2> boundary)
        {
            List<Vector2> corners = Enumerable.Range(0, boundary.Count)
                .Where(corner => Mathf.Abs(RoofOutline.TurnAt(boundary, corner)) > LargestBendDegrees)
                .Select(corner => boundary[corner])
                .ToList();
            return corners.Select((corner, i) => new WallSegment(corner, corners[(i + 1) % corners.Count])).ToList();
        }

        /// <summary>One straight side of the room, planned as seen from the front: x along the wall and y upwards.</summary>
        private sealed class GableRun
        {
            private readonly WallShape _wall;
            private readonly FloorFrame _frame;
            private readonly List<RoofStretch> _roof;
            private readonly Vector2 _start;
            private readonly Vector2 _direction;
            private readonly float _halfCorner;
            private float _from;
            private float _to;

            public GableRun(WallSegment side, WallShape wall, List<RoofSurface> roofs, FloorFrame frame)
            {
                _wall = wall;
                _frame = frame;
                _start = side.Start;
                _direction = (side.End - side.Start).normalized;
                Length = Vector2.Distance(side.Start, side.End);
                _halfCorner = WallRowLayout.SettingsFor(wall, 0f, 0).CornerThickness * 0.5f;
                _roof = FindRoofAbove(roofs);
                CoveredShare = GableProfile.CoveredShare(_roof, 0f, Length);
                LowestRoof = _roof.Count == 0 ? float.MaxValue : _roof.Min(stretch => Mathf.Min(stretch.Start.y, stretch.End.y));
            }

            public float Length { get; }

            public float CoveredShare { get; }

            public float LowestRoof { get; }

            /// <summary>The whole model of a wall piece, seen from the front.</summary>
            private Rect TileRect => Rect.MinMaxRect(
                Mathf.Min(_wall.Start.x, _wall.End.x), _wall.Bottom, Mathf.Max(_wall.Start.x, _wall.End.x), _wall.Top);

            /// <summary>Puts the first tile at the corner and on top of the wall.</summary>
            private Vector2 TileShift => TileRect.min - new Vector2(_from, 0f);

            private bool IsOpenAtEnd => GableProfile.FindOpenAreas(_roof, Length - 0.05f, Length).Count > 0;

            /// <summary>
            /// Thick walls reach the outer edge of the corner. When the wall before does that already, this one rests against it.
            /// </summary>
            public void FitCorners(GableRun previous)
            {
                _from = previous.IsOpenAtEnd ? _halfCorner : -_halfCorner;
                _to = Length + _halfCorner;
            }

            public List<PlannedTile> PlanTiles(BuildingSite site)
            {
                List<ConvexPolygon> areas = GableProfile.FindOpenAreas(_roof, _from, _to).ConvertAll(area => area.Moved(TileShift));
                return new FloorPlanner(TileRect, BuildingToolsPlugin.Instance.MaximumPieceCount.Value)
                    .CoverAreas(areas, FindExistingWalls(site));
            }

            public PlannedPiece ToPiece(PlannedTile tile)
            {
                // The tiles are planned as for a model that runs from left to right.
                bool isTurned = _wall.End.x < _wall.Start.x;
                float modelMiddle = TileRect.center.x;
                Vector3 direction = new Vector3(_direction.x, 0f, _direction.y) * (isTurned ? -1f : 1f);
                Quaternion rotation = Quaternion.Euler(0f, Vector3.SignedAngle(Vector3.right, direction, Vector3.up), 0f);
                Vector2 place = tile.Position + (isTurned && tile.IsWhole ? Vector2.right * (modelMiddle * 2f) : Vector2.zero);
                Vector3 position = ToWorld(place) - (rotation * (Vector3.forward * _wall.Start.z));
                IEnumerable<TilePart> parts = tile.PartsRelativeToPosition().Select(part => isTurned ? part.TurnedAround(modelMiddle) : part);
                return new PlannedPiece(position, rotation, tile.IsWhole ? null : parts, CutView.Front);
            }

            public Vector3 ToPreview(Vector2 point) => ToWorld(point);

            private Vector3 ToWorld(Vector2 tilePoint)
            {
                Vector2 point = tilePoint - TileShift;
                return _frame.ToWorld(_start + (_direction * point.x), point.y);
            }

            private Vector2 ToFront(Vector3 worldPoint)
            {
                float along = Vector2.Dot(_frame.ToPlan(worldPoint) - _start, _direction);
                return new Vector2(along, worldPoint.y - _frame.Origin.y);
            }

            private List<RoofStretch> FindRoofAbove(List<RoofSurface> roofs)
            {
                Vector2 across = new Vector2(-_direction.y, _direction.x);
                return roofs
                    .SelectMany(roof => roof.Outlines)
                    .SelectMany(outline => Enumerable.Range(-1, 3).Select(line =>
                        StretchAbove(outline, line, _start + (across * (line * _wall.Thickness * 0.5f)))))
                    .Where(stretch => stretch.HasValue)
                    .Select(stretch => stretch.Value)
                    .Where(stretch => Mathf.Max(stretch.Start.y, stretch.End.y) > -DeepestRoofBelowWallTop)
                    .ToList();
            }

            /// <summary>The part of a roof piece that lies above one line along the wall.</summary>
            private RoofStretch? StretchAbove(List<Vector3> outline, int line, Vector2 lineStart)
            {
                const float ShortestStretch = 0.005f;
                const float OnLineTolerance = 0.01f;
                List<Vector2> crossings = new List<Vector2>();
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector3 corner = outline[i];
                    Vector3 next = outline[(i + 1) % outline.Count];
                    float distance = PolygonMath.Cross(_direction, _frame.ToPlan(corner) - lineStart);
                    float nextDistance = PolygonMath.Cross(_direction, _frame.ToPlan(next) - lineStart);
                    // The edge of a roof without overhang lies exactly on this line, and must still count as above it.
                    if (distance > OnLineTolerance != nextDistance > OnLineTolerance)
                    {
                        crossings.Add(ToFront(Vector3.Lerp(corner, next, (distance - OnLineTolerance) / (distance - nextDistance))));
                    }
                }

                return crossings.Count == 2 && Mathf.Abs(crossings[0].x - crossings[1].x) > ShortestStretch
                    ? new RoofStretch(line, crossings[0], crossings[1])
                    : (RoofStretch?)null;
            }

            private List<ConvexPolygon> FindExistingWalls(BuildingSite site)
            {
                return site.Walls
                    .Where(wall => wall.Top > _frame.Origin.y + 0.05f && IsOnThisSide(wall))
                    .SelectMany(wall => wall.Outlines)
                    .Select(outline => PolygonMath.ConvexHull(outline.Select(corner => ToFront(corner) + TileShift)))
                    .Where(hull => hull.Count >= 3)
                    .Select(hull => new ConvexPolygon(hull, hull.ConvertAll(_ => EdgeKind.Internal)))
                    .ToList();
            }

            private bool IsOnThisSide(StandingWall wall)
            {
                Vector2 end = _start + (_direction * Length);
                return PolygonMath.DistanceToSegment(_start, end, _frame.ToPlan(wall.Start)) < LargestDistanceToExistingWall + _halfCorner
                    && PolygonMath.DistanceToSegment(_start, end, _frame.ToPlan(wall.End)) < LargestDistanceToExistingWall + _halfCorner;
            }
        }
    }
}
