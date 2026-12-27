using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>Writes in the log how smooth a portal was, and what the game did in the slowest frames.</summary>
    internal static class TeleportReport
    {
        private const int FramesToShow = 3;
        private const int ObjectsToShow = 4;

        private static readonly List<FrameWork> s_slowest = new List<FrameWork>();
        private static readonly Dictionary<string, double> s_objects = new Dictionary<string, double>();
        private static FrameWork s_current = new FrameWork();
        private static FrameWork s_last = new FrameWork();
        private static int s_frames;
        private static int s_made;
        private static int s_collections;

        public static void Start()
        {
            s_slowest.Clear();
            s_objects.Clear();
            s_current = new FrameWork();
            s_last = new FrameWork();
            s_frames = 0;
            s_made = 0;
            s_collections = GC.CollectionCount(0);
        }

        /// <summary>Unity tells the length of a frame in the next one.</summary>
        public static void EndFrame(float seconds)
        {
            s_frames++;
            FrameWork ended = WorkOf(Time.frameCount - 1);
            int collections = GC.CollectionCount(0);
            ended.HasCleaning = collections > s_collections;
            s_collections = collections;
            ended.Seconds = seconds;
            ended.Length = Time.unscaledDeltaTime * 1000f;
            s_slowest.Add(ended);
            s_slowest.Sort((first, second) => second.Length.CompareTo(first.Length));
            if (s_slowest.Count > FramesToShow)
            {
                s_slowest.RemoveAt(FramesToShow);
            }
        }

        public static void AddObject(string name, double milliseconds)
        {
            FrameWork work = WorkOf(Time.frameCount);
            work.Objects++;
            work.Making += milliseconds;
            s_made++;
            s_objects.TryGetValue(name, out double before);
            s_objects[name] = before + milliseconds;
        }

        public static void AddRemoving(Stopwatch clock) => WorkOf(Time.frameCount).Removing += clock == null ? 0d : clock.Elapsed.TotalMilliseconds;

        public static void AddGround(Stopwatch clock) => WorkOf(Time.frameCount).Ground += clock == null ? 0d : clock.Elapsed.TotalMilliseconds;

        public static void Write(float seconds)
        {
            string frames = string.Join("; ", s_slowest.Select(frame => frame.ToString()));
            string objects = string.Join(", ", s_objects.OrderByDescending(item => item.Value).Take(ObjectsToShow).Select(item => $"{item.Key} {item.Value:0} ms"));
            QualityOfLifePlugin.Log.LogInfo($"Portal: {seconds:0.0} s, {s_frames / Mathf.Max(0.1f, seconds):0} frames in a second, {s_made} objects. Slowest frames: {frames}. Most work: {objects}.");
        }

        private static FrameWork WorkOf(int frame)
        {
            if (s_current.Frame == frame)
            {
                return s_current;
            }

            if (s_last.Frame == frame)
            {
                return s_last;
            }

            FrameWork work = new FrameWork { Frame = frame };
            if (frame > s_current.Frame)
            {
                s_last = s_current;
                s_current = work;
            }

            return work;
        }

        private sealed class FrameWork
        {
            public int Frame { get; set; }

            public bool HasCleaning { get; set; }

            public float Seconds { get; set; }

            public float Length { get; set; }

            public int Objects { get; set; }

            public double Making { get; set; }

            public double Removing { get; set; }

            public double Ground { get; set; }

            public override string ToString() => $"{Length:0} ms at {Seconds:0.0} s ({Objects} objects in {Making:0} ms, removing {Removing:0} ms, ground {Ground:0} ms, memory cleaned: {HasCleaning})";
        }
    }
}
