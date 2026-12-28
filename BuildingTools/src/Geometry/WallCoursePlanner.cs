using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>One wall piece of a new row. From and To tell which part of the model is used.</summary>
    public sealed class CoursePiece
    {
        public CoursePiece(Vector2 centre, Vector2 direction, float from, float to)
        {
            Centre = centre;
            Direction = direction;
            From = from;
            To = to;
        }

        /// <summary>The middle of the used part.</summary>
        public Vector2 Centre { get; }

        public Vector2 Direction { get; }

        /// <summary>Metres from the middle of the model, negative towards its start.</summary>
        public float From { get; }

        public float To { get; }

        public float Length => To - From;

        /// <summary>What is left beside a door or another wall that stays. That can be nothing, or a part at each end.</summary>
        public IEnumerable<CoursePiece> Without(Vector2 start, Vector2 end)
        {
            const float ShortestRest = 0.08f;
            float half = Length * 0.5f;
            float first = Vector2.Dot(start - Centre, Direction);
            float second = Vector2.Dot(end - Centre, Direction);
            float blockedFrom = Mathf.Min(first, second);
            float blockedTo = Mathf.Max(first, second);
            if (blockedTo <= -half || blockedFrom >= half)
            {
                return new[] { this };
            }

            return new[] { Part(-half, blockedFrom), Part(blockedTo, half) }.Where(part => part.Length > ShortestRest);
        }

        private CoursePiece Part(float from, float to)
        {
            float modelMiddle = (From + To) * 0.5f;
            return new CoursePiece(Centre + (Direction * ((from + to) * 0.5f)), Direction, modelMiddle + from, modelMiddle + to);
        }
    }

    public sealed class CourseSettings
    {
        public float PieceLength { get; set; }

        /// <summary>Zero for thin walls, which simply meet in the corners.</summary>
        public float CornerThickness { get; set; }

        /// <summary>How far the joints are moved along the wall, in metres.</summary>
        public float Shift { get; set; }

        /// <summary>Decides which of the two walls in a corner runs through to the outside.</summary>
        public bool IsCornerSwapped { get; set; }
    }

    /// <summary>
    /// Plans a new row of wall pieces on top of a closed loop of walls. Around soft bends whole pieces turn
    /// along with the wall. Sharp corners stay sharp, so pieces are cut there when needed.
    /// </summary>
    public static class WallCoursePlanner
    {
        private const float SharpCornerDegrees = 50f;
        private const float LargestStretchShare = 0.05f;
        private const float ShortestPieceShare = 0.24f;
        private const float WholePieceTolerance = 0.01f;

        public static List<CoursePiece> Plan(IReadOnlyList<Vector2> boundary, CourseSettings settings)
        {
            List<int> sharpCorners = Enumerable.Range(0, boundary.Count)
                .Where(corner => Mathf.Abs(RoofOutline.TurnAt(boundary, corner)) > SharpCornerDegrees)
                .ToList();
            if (sharpCorners.Count == 0)
            {
                return PlanRound(boundary, settings);
            }

            List<WallPath> runs = sharpCorners
                .Select((corner, i) => PathBetween(boundary, corner, sharpCorners[(i + 1) % sharpCorners.Count]))
                .ToList();
            bool[] isCornerOfNextRun = CornerSharing.Choose(runs, settings);
            return runs
                .SelectMany((run, i) => PlanStraightRun(run, settings, isCornerOfNextRun[i], !isCornerOfNextRun[(i + 1) % runs.Count]))
                .ToList();
        }

        /// <summary>A row on one straight wall with two loose ends.</summary>
        public static List<CoursePiece> PlanOpen(WallSegment wall, CourseSettings settings)
        {
            WallPath path = new WallPath(new[] { wall.Start, wall.End });
            return CreatePieces(path, CutsBetween(0f, path.Length, settings.Shift, settings.PieceLength), settings.PieceLength);
        }

        private static List<CoursePiece> PlanRound(IReadOnlyList<Vector2> boundary, CourseSettings settings)
        {
            float length = PathBetween(boundary, 0, 0).Length;
            WallPath twoRounds = new WallPath(boundary.Concat(boundary).Append(boundary[0]).ToList());
            int wholeCount = Mathf.Max(1, Mathf.RoundToInt(length / settings.PieceLength));
            float step = length / wholeCount;
            float shift = Mathf.Repeat(settings.Shift, settings.PieceLength);
            bool hasOnlyWholePieces = Mathf.Abs(step - settings.PieceLength) <= settings.PieceLength * LargestStretchShare;
            if (!hasOnlyWholePieces)
            {
                List<float> cuts = CutsBetween(shift, shift + length, shift, settings.PieceLength);
                return CreatePieces(twoRounds, cuts, settings.PieceLength);
            }

            return Enumerable.Range(0, wholeCount)
                .Select(i => shift + (i * step))
                .Select(from => CreatePiece(
                    twoRounds, from, from + step, -settings.PieceLength * 0.5f, settings.PieceLength * 0.5f))
                .ToList();
        }

        private static WallPath PathBetween(IReadOnlyList<Vector2> boundary, int firstCorner, int lastCorner)
        {
            List<Vector2> points = new List<Vector2> { boundary[firstCorner] };
            int corner = firstCorner;
            do
            {
                corner = (corner + 1) % boundary.Count;
                points.Add(boundary[corner]);
            }
            while (corner != lastCorner);

            return new WallPath(points);
        }

        private static List<CoursePiece> PlanStraightRun(WallPath path, CourseSettings settings, bool hasFirstCorner, bool hasLastCorner)
        {
            float halfCorner = settings.CornerThickness * 0.5f;
            float from = hasFirstCorner ? -halfCorner : halfCorner;
            float to = path.Length + (hasLastCorner ? halfCorner : -halfCorner);

            // Thick walls already get new joints in every row, because the corners swap.
            float firstJoint = settings.CornerThickness > 0f ? from : FindBestJoint(path, settings.PieceLength);
            List<float> cuts = CutsBetween(from, to, firstJoint + settings.Shift, settings.PieceLength);
            return CreatePieces(path, cuts, settings.PieceLength);
        }

        /// <summary>Follows the joints of the row below, unless starting in the corner needs fewer cut pieces.</summary>
        private static float FindBestJoint(WallPath path, float pieceLength)
        {
            return CountCutPieces(path, path.FirstJoint, pieceLength) <= CountCutPieces(path, 0f, pieceLength)
                ? path.FirstJoint
                : 0f;
        }

        private static int CountCutPieces(WallPath path, float joint, float pieceLength)
        {
            List<float> cuts = CutsBetween(0f, path.Length, joint, pieceLength);
            return Enumerable.Range(1, cuts.Count - 1)
                .Count(i => cuts[i] - cuts[i - 1] < pieceLength - WholePieceTolerance);
        }

        private static List<float> CutsBetween(float from, float to, float joint, float pieceLength)
        {
            List<float> cuts = new List<float> { from };
            float next = from + Mathf.Repeat(joint - from, pieceLength);
            next = next - from < WholePieceTolerance ? next + pieceLength : next;
            while (next < to - WholePieceTolerance)
            {
                cuts.Add(next);
                next += pieceLength;
            }

            cuts.Add(to);
            AvoidShortEnds(cuts, pieceLength * ShortestPieceShare);
            return cuts;
        }

        /// <summary>Shares a very short end piece with its neighbour, so both become a bit over half a piece.</summary>
        private static void AvoidShortEnds(List<float> cuts, float shortestPiece)
        {
            if (cuts.Count > 2 && cuts[1] - cuts[0] < shortestPiece)
            {
                cuts[1] = (cuts[0] + cuts[2]) * 0.5f;
            }

            int last = cuts.Count - 1;
            if (cuts.Count > 2 && cuts[last] - cuts[last - 1] < shortestPiece)
            {
                cuts[last - 1] = (cuts[last] + cuts[last - 2]) * 0.5f;
            }
        }

        private static List<CoursePiece> CreatePieces(WallPath path, List<float> cuts, float pieceLength)
        {
            float half = pieceLength * 0.5f;
            List<CoursePiece> pieces = new List<CoursePiece>();
            for (int i = 1; i < cuts.Count; i++)
            {
                float length = cuts[i] - cuts[i - 1];
                bool isWhole = length > pieceLength - WholePieceTolerance;
                bool isLast = i == cuts.Count - 1;

                // The uncut end of the model goes to the corner, where it can be seen.
                float modelFrom = isLast && !isWhole ? half - length : -half;
                float modelTo = isWhole ? half : modelFrom + length;
                pieces.Add(CreatePiece(path, cuts[i - 1], cuts[i], modelFrom, modelTo));
            }

            return pieces;
        }

        private static CoursePiece CreatePiece(WallPath path, float from, float to, float modelFrom, float modelTo)
        {
            Vector2 direction = (path.PointAt(to) - path.PointAt(from)).normalized;
            return new CoursePiece(path.CentreOf(from, to), direction, modelFrom, modelTo);
        }
    }
}
