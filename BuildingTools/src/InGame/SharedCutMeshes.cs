using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>What a cut model was made from. Everything that is equal gives an equal result.</summary>
    internal readonly struct CutMeshKey : IEquatable<CutMeshKey>
    {
        private readonly Mesh _source;
        private readonly Bounds _box;
        private readonly Matrix4x4 _toPlan;
        private readonly string _shape;
        private readonly bool _isSolid;

        private CutMeshKey(Mesh source, Bounds box, Matrix4x4 toPlan, string shape, bool isSolid)
        {
            _source = source;
            _box = box;
            _toPlan = toPlan;
            _shape = shape;
            _isSolid = isSolid;
        }

        /// <param name="toPlan">Holds the turn too, for pieces whose model is turned at random.</param>
        public static CutMeshKey ForModel(Mesh source, Matrix4x4 toPlan, string shape) => new CutMeshKey(source, default, toPlan, shape, false);

        public static CutMeshKey ForCollider(Collider collider, Matrix4x4 toPlan, string shape)
        {
            Mesh source = collider is MeshCollider meshCollider ? meshCollider.sharedMesh : null;
            Bounds box = source == null ? PieceGeometry.LocalBounds(collider) ?? default : default;
            return new CutMeshKey(source, box, toPlan, shape, true);
        }

        public bool Equals(CutMeshKey other)
        {
            return ReferenceEquals(_source, other._source) && _isSolid == other._isSolid && _shape == other._shape
                && _toPlan.Equals(other._toPlan) && _box.Equals(other._box);
        }

        public override bool Equals(object obj) => obj is CutMeshKey other && Equals(other);

        public override int GetHashCode() => (_shape, _toPlan, _isSolid).GetHashCode();
    }

    /// <summary>The finished models of cut pieces, shared by all pieces that are cut in the same way.</summary>
    internal sealed class SharedCutMesh
    {
        public SharedCutMesh(CutMeshKey key, List<Mesh> meshes)
        {
            Key = key;
            Meshes = meshes;
            VertexCount = meshes.Sum(mesh => mesh.vertexCount);
        }

        public CutMeshKey Key { get; }

        public List<Mesh> Meshes { get; }

        public int VertexCount { get; }

        public int UserCount { get; set; }

        /// <summary>The place among those that nobody uses now. Null while it is in use.</summary>
        public LinkedListNode<SharedCutMesh> UnusedPlace { get; set; }
    }

    /// <summary>
    /// Cutting a model takes up to a tenth of a second, and the game creates a whole base again each time the player
    /// comes back to it. So finished models are shared, and kept for a while after the last piece is gone.
    /// </summary>
    internal static class SharedCutMeshes
    {
        // About 70 MB of memory.
        private const int MostUnusedVertices = 500000;

        private static readonly Dictionary<CutMeshKey, SharedCutMesh> Known = new Dictionary<CutMeshKey, SharedCutMesh>();
        private static readonly LinkedList<SharedCutMesh> Unused = new LinkedList<SharedCutMesh>();
        private static int _unusedVertexCount;

        /// <summary>Must be given back with Release.</summary>
        public static SharedCutMesh Get(CutMeshKey key, Func<List<Mesh>> cut)
        {
            bool isKnown = Known.TryGetValue(key, out SharedCutMesh shared);
            if (!isKnown)
            {
                shared = new SharedCutMesh(key, cut());
                Known.Add(key, shared);
            }

            CutTimer.Count(isKnown);
            StopWaiting(shared);
            shared.UserCount++;
            return shared;
        }

        public static void Release(SharedCutMesh shared)
        {
            shared.UserCount--;
            if (shared.UserCount == 0)
            {
                shared.UnusedPlace = Unused.AddLast(shared);
                _unusedVertexCount += shared.VertexCount;
                RemoveOldest();
            }
        }

        private static void StopWaiting(SharedCutMesh shared)
        {
            if (shared.UnusedPlace != null)
            {
                Unused.Remove(shared.UnusedPlace);
                shared.UnusedPlace = null;
                _unusedVertexCount -= shared.VertexCount;
            }
        }

        private static void RemoveOldest()
        {
            while (_unusedVertexCount > MostUnusedVertices)
            {
                SharedCutMesh oldest = Unused.First.Value;
                StopWaiting(oldest);
                Known.Remove(oldest.Key);
                oldest.Meshes.ForEach(Object.Destroy);
            }
        }
    }

    /// <summary>Writes to the log how long the cut pieces took, once no more have come for a while.</summary>
    internal static class CutTimer
    {
        private const float QuietSeconds = 5f;

        private static int _pieceCount;
        private static int _newCount;
        private static int _reusedCount;
        private static double _milliseconds;
        private static float _lastTime;

        public static void Count(bool isReused)
        {
            _reusedCount += isReused ? 1 : 0;
            _newCount += isReused ? 0 : 1;
        }

        public static void AddPiece(double milliseconds)
        {
            _pieceCount++;
            _milliseconds += milliseconds;
            _lastTime = Time.unscaledTime;
        }

        public static void Report()
        {
            if (_pieceCount == 0 || Time.unscaledTime - _lastTime < QuietSeconds)
            {
                return;
            }

            if (BuildingToolsPlugin.Instance.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"Cut pieces: {_pieceCount} in {_milliseconds:0} ms, {_newCount} models cut, {_reusedCount} used again");
            }

            _pieceCount = 0;
            _newCount = 0;
            _reusedCount = 0;
            _milliseconds = 0;
        }
    }
}
