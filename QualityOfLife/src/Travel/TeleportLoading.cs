using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// In a portal the game makes up to 100 objects in every picture, however long that takes. Near a large base that can stop
    /// the picture for almost a second. Here the game stops making objects when the time for this picture is used up.
    /// </summary>
    internal static class TeleportLoading
    {
        private const float SecondsBeforeHurry = 8f;
        private const float SecondsBeforeNormal = 20f;
        private const float SecondsAfterArrival = 10f;
        private const float WantedFrame = 33f;
        private const float WantedFrameInHurry = 45f;
        private const float WantedFrameAfterArrival = 14f;
        private const float LeastMilliseconds = 6f;
        private const float LeastMillisecondsInHurry = 20f;
        private const float LeastMillisecondsAfterArrival = 3f;
        private const int LeastObjects = 15;
        private const int MostObjects = 100;
        private const int FirstObjects = 40;

        private static readonly Func<ZNetScene, ZDO, GameObject> s_createObject = AccessTools.MethodDelegate<Func<ZNetScene, ZDO, GameObject>>(AccessTools.Method(typeof(ZNetScene), "CreateObject"));
        private static readonly List<ZDO> s_waiting = new List<ZDO>();

        /// <summary>Milliseconds used in this frame and the one before, by even and odd frame number.</summary>
        private static readonly MadeInFrame[] s_making = new MadeInFrame[2];
        private static bool s_isTeleporting;
        private static bool s_hasUnknownObject;
        private static float s_start;
        private static float s_arrival = float.MinValue;
        private static float s_otherWork;
        private static int s_mostObjects;

        private static float Seconds => Time.unscaledTime - s_start;

        /// <summary>Things further away are often still missing when the player arrives.</summary>
        private static bool HasJustArrived => !s_isTeleporting && Time.unscaledTime - s_arrival < SecondsAfterArrival;

        private static bool IsSpread => ((s_isTeleporting && Seconds < SecondsBeforeNormal) || HasJustArrived) && Player.m_localPlayer != null && QualityOfLifePlugin.Options.SmoothPortals.Value;

        /// <summary>Called in every frame, also to write in the log how it went.</summary>
        public static void Update(Player player)
        {
            if (player.IsTeleporting() != s_isTeleporting)
            {
                s_isTeleporting = !s_isTeleporting;
                if (s_isTeleporting)
                {
                    s_start = Time.unscaledTime;
                    s_otherWork = 0f;
                    s_mostObjects = FirstObjects;
                    s_hasUnknownObject = false;
                    TeleportReport.Start();
                }
                else
                {
                    s_arrival = Time.unscaledTime;
                    TeleportReport.Write(Seconds);
                }
            }

            if (s_isTeleporting)
            {
                TeleportReport.EndFrame(Seconds);
            }

            if (s_isTeleporting || HasJustArrived)
            {
                MeasureOtherWork(Time.unscaledDeltaTime * 1000f);
            }
        }

        /// <summary>When the player leaves the world or dies in the middle of a teleport.</summary>
        public static void Stop()
        {
            s_isTeleporting = false;
            s_hasUnknownObject = false;
            s_arrival = float.MinValue;
        }

        /// <summary>What the last frame needed besides making objects. New objects also need some of that time, so many of them make it longer.</summary>
        private static void MeasureOtherWork(float frame)
        {
            MadeInFrame made = s_making[(Time.frameCount - 1) % 2];
            s_otherWork = Mathf.Max(0f, frame - (made.Frame == Time.frameCount - 1 ? made.Milliseconds : 0f));
            s_mostObjects = s_otherWork > WantedFrame ? Mathf.Max(LeastObjects, s_mostObjects / 2) : Mathf.Min(MostObjects, s_mostObjects + 5);
        }

        /// <summary>The time that is left for making objects in this frame.</summary>
        private static float FindMilliseconds()
        {
            if (HasJustArrived)
            {
                return Mathf.Max(LeastMillisecondsAfterArrival, WantedFrameAfterArrival - s_otherWork);
            }

            // After 8 seconds the player only waits for this, so then it may take more of the time.
            return Seconds > SecondsBeforeHurry
                ? Mathf.Max(LeastMillisecondsInHurry, WantedFrameInHurry - s_otherWork)
                : Mathf.Max(LeastMilliseconds, WantedFrame - s_otherWork);
        }

        /// <summary>The same order as in the game: first what is close, the nearest first, then what is seen from far away.</summary>
        private static void CreateSome(ZNetScene scene, List<ZDO> near, List<ZDO> distant)
        {
            float milliseconds = FindMilliseconds();
            s_waiting.Clear();
            if (ZoneSystem.instance.IsActiveAreaLoaded())
            {
                Vector3 middle = ZNet.instance.GetReferencePosition();
                s_waiting.AddRange(near.Where(data => IsWaiting(data))
                    .OrderByDescending(data => data.Type).ThenBy(data => Utils.DistanceSqr(middle, data.GetPosition())));
            }

            s_waiting.AddRange(distant.Where(IsWaiting));
            Stopwatch clock = Stopwatch.StartNew();
            int created = 0;
            while (created < s_waiting.Count && created < s_mostObjects && !s_hasUnknownObject && (created == 0 || clock.Elapsed.TotalMilliseconds < milliseconds))
            {
                Create(scene, s_waiting[created]);
                created++;
            }

            s_making[Time.frameCount % 2] = new MadeInFrame { Frame = Time.frameCount, Milliseconds = (float)clock.Elapsed.TotalMilliseconds };
            s_waiting.Clear();
        }

        private static bool IsWaiting(ZDO data) => !data.Created && ZoneSystem.instance.IsZoneReadyForType(data.GetSector(), data.Type) && !IsUnknownOnServer(data);

        /// <summary>Things from mods that only the server has can never be made here, and only the server may remove them.</summary>
        private static bool IsUnknownOnServer(ZDO data) => !ZNet.instance.IsServer() && !ZNetScene.instance.IsPrefabZDOValid(data);

        private static void Create(ZNetScene scene, ZDO data)
        {
            // Making a building can make others wait, so this is asked again right before.
            if (!IsWaiting(data))
            {
                return;
            }

            Stopwatch clock = Stopwatch.StartNew();
            GameObject made = s_createObject(scene, data);

            // The game removes objects of mods that are gone. It does that itself in the next frame.
            s_hasUnknownObject = made == null;
            if (made != null && s_isTeleporting)
            {
                TeleportReport.AddObject(made.name, clock.Elapsed.TotalMilliseconds);
            }
        }

        private struct MadeInFrame
        {
            public int Frame;
            public float Milliseconds;
        }

        [HarmonyPatch(typeof(ZNetScene), "CreateObjects")]
        internal static class CreatePatch
        {
            private static bool Prefix(ZNetScene __instance, List<ZDO> currentNearObjects, List<ZDO> currentDistantObjects)
            {
                if (!IsSpread || s_hasUnknownObject)
                {
                    s_hasUnknownObject = false;
                    return true;
                }

                CreateSome(__instance, currentNearObjects, currentDistantObjects);
                return false;
            }
        }

        [HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
        internal static class RemovePatch
        {
            private static void Prefix(out Stopwatch __state) => __state = s_isTeleporting ? Stopwatch.StartNew() : null;

            private static void Postfix(Stopwatch __state) => TeleportReport.AddRemoving(__state);
        }

        [HarmonyPatch(typeof(ZoneSystem), "Update")]
        internal static class GroundPatch
        {
            private static void Prefix(out Stopwatch __state) => __state = s_isTeleporting ? Stopwatch.StartNew() : null;

            private static void Postfix(Stopwatch __state) => TeleportReport.AddGround(__state);
        }
    }
}
