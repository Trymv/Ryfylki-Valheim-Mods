using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>
    /// Follows the valley that starts at every inward corner of a roof, until it meets another valley or the
    /// opposite wall. This is the "motorcycle graph" known from the geometry of roofs.
    /// </summary>
    public static class ValleyTracer
    {
        private const float SameTimeTolerance = 1e-3f;
        private const float ParallelTolerance = 1e-5f;

        private sealed class Valley
        {
            public Vector2 Start;
            public Vector2 Velocity;
            public float EndTime;

            public Vector2 End => Start + (Velocity * EndTime);
        }

        private sealed class Meeting
        {
            public Valley First;
            public Valley Second;
            public float FirstTime;
            public float SecondTime;

            public float LastTime => Mathf.Max(FirstTime, SecondTime);
        }

        /// <summary>The end of the valley for each inward corner.</summary>
        public static Dictionary<int, Vector2> FindValleyEnds(RoofOutline outline)
        {
            Dictionary<int, Valley> valleys = Enumerable.Range(0, outline.Count)
                .Where(corner => RoofOutline.TurnAt(outline.Corners, corner) < 0f)
                .ToDictionary(corner => corner, corner => StartValley(outline, corner));
            foreach (Meeting meeting in FindMeetings(valleys.Values.ToList()).OrderBy(meeting => meeting.LastTime))
            {
                EndValleys(meeting);
            }

            return valleys.ToDictionary(valley => valley.Key, valley => valley.Value.End);
        }

        private static Valley StartValley(RoofOutline outline, int corner)
        {
            Valley valley = new Valley { Start = outline.StartOf(corner), Velocity = outline.InwardMoveOf(corner) };
            valley.EndTime = Enumerable.Range(0, outline.Count)
                .Where(side => side != corner && side != outline.SideBefore(corner))
                .Select(side => TimeUntilWall(valley, outline.StartOf(side), outline.EndOf(side)))
                .Min();
            return valley;
        }

        private static float TimeUntilWall(Valley valley, Vector2 start, Vector2 end)
        {
            Vector2 wall = end - start;
            float divisor = PolygonMath.Cross(valley.Velocity, wall);
            if (Mathf.Abs(divisor) < ParallelTolerance)
            {
                return float.MaxValue;
            }

            float time = PolygonMath.Cross(start - valley.Start, wall) / divisor;
            float share = PolygonMath.Cross(start - valley.Start, valley.Velocity) / divisor;
            bool isHit = time > SameTimeTolerance && share >= -SameTimeTolerance && share <= 1f + SameTimeTolerance;
            return isHit ? time : float.MaxValue;
        }

        private static List<Meeting> FindMeetings(List<Valley> valleys)
        {
            return valleys
                .SelectMany((first, i) => valleys.Skip(i + 1).Select(second => FindMeeting(first, second)))
                .Where(meeting => meeting != null && meeting.FirstTime > 0f && meeting.SecondTime > 0f)
                .ToList();
        }

        private static Meeting FindMeeting(Valley first, Valley second)
        {
            Vector2 between = second.Start - first.Start;
            float divisor = PolygonMath.Cross(first.Velocity, second.Velocity);
            if (Mathf.Abs(divisor) > ParallelTolerance)
            {
                return new Meeting
                {
                    First = first,
                    Second = second,
                    FirstTime = PolygonMath.Cross(between, second.Velocity) / divisor,
                    SecondTime = PolygonMath.Cross(between, first.Velocity) / divisor
                };
            }

            bool isHeadOn = Vector2.Dot(first.Velocity, second.Velocity) < 0f
                && Mathf.Abs(PolygonMath.Cross(first.Velocity.normalized, between)) < SameTimeTolerance;
            float time = Vector2.Dot(between, first.Velocity.normalized) / (first.Velocity.magnitude + second.Velocity.magnitude);
            return isHeadOn ? new Meeting { First = first, Second = second, FirstTime = time, SecondTime = time } : null;
        }

        /// <summary>The valley that arrives last stops at the track of the other one.</summary>
        private static void EndValleys(Meeting meeting)
        {
            bool areBothStillGoing = meeting.FirstTime <= meeting.First.EndTime + SameTimeTolerance
                && meeting.SecondTime <= meeting.Second.EndTime + SameTimeTolerance;
            if (!areBothStillGoing)
            {
                return;
            }

            if (meeting.FirstTime >= meeting.SecondTime - SameTimeTolerance)
            {
                meeting.First.EndTime = Mathf.Min(meeting.First.EndTime, meeting.FirstTime);
            }

            if (meeting.SecondTime >= meeting.FirstTime - SameTimeTolerance)
            {
                meeting.Second.EndTime = Mathf.Min(meeting.Second.EndTime, meeting.SecondTime);
            }
        }
    }
}
