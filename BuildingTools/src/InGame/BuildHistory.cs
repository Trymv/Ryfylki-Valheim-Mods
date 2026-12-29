using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>One build of many pieces, which can be undone and done again.</summary>
    internal sealed class BuildJob
    {
        public IReadOnlyList<PlannedPiece> Pieces { get; set; }

        public List<ReplacedPiece> ReplacedPieces { get; set; }

        /// <summary>What the player got back for the replaced pieces.</summary>
        public MaterialBalance Recovered { get; set; }

        /// <summary>Set when the job only moved a piece. Then nothing was built, replaced or paid.</summary>
        public MovedPiece Move { get; set; }

        public bool IsCheated { get; set; }

        public List<ZDOID> BuiltPieceIds { get; set; } = new List<ZDOID>();
    }

    /// <summary>Remembers the last builds. They are forgotten when the player leaves the world.</summary>
    internal sealed class BuildHistory
    {
        private readonly List<BuildJob> _done = new List<BuildJob>();
        private readonly List<BuildJob> _undone = new List<BuildJob>();
        private ZNet _world;

        public BuildJob LastDone
        {
            get
            {
                ForgetOtherWorlds();
                return _done.LastOrDefault();
            }
        }

        public BuildJob LastUndone
        {
            get
            {
                ForgetOtherWorlds();
                return _undone.LastOrDefault();
            }
        }

        public void AddNew(BuildJob job)
        {
            ForgetOtherWorlds();
            _undone.Clear();
            AddDone(job);
        }

        /// <summary>A single piece that something else has destroyed would only make undo do nothing.</summary>
        public void ForgetLastWhile(Func<BuildJob, bool> isGone)
        {
            while (LastDone != null && isGone(LastDone))
            {
                _done.RemoveAt(_done.Count - 1);
            }
        }

        public void MoveToDone(BuildJob job)
        {
            _undone.Remove(job);
            AddDone(job);
        }

        public void MoveToUndone(BuildJob job)
        {
            _done.Remove(job);
            _undone.Add(job);
        }

        /// <summary>
        /// A piece that is built again gets a new id. Other jobs may have built or replaced the same piece.
        /// </summary>
        public void RenamePieces(IReadOnlyList<ZDOID> oldIds, IReadOnlyList<ZDOID> newIds)
        {
            Dictionary<ZDOID, ZDOID> newIdByOldId = oldIds
                .Zip(newIds, (oldId, newId) => (oldId, newId))
                .GroupBy(pair => pair.oldId)
                .ToDictionary(pairs => pairs.Key, pairs => pairs.First().newId);
            ZDOID NewIdOf(ZDOID id) => newIdByOldId.TryGetValue(id, out ZDOID newId) ? newId : id;
            foreach (BuildJob job in _done.Concat(_undone))
            {
                job.BuiltPieceIds = job.BuiltPieceIds.ConvertAll(NewIdOf);
                job.ReplacedPieces.ForEach(replaced => replaced.Id = NewIdOf(replaced.Id));
                if (job.Move != null)
                {
                    job.Move.Id = NewIdOf(job.Move.Id);
                }
            }
        }

        private void AddDone(BuildJob job)
        {
            _done.Add(job);
            int surplus = _done.Count - BuildingToolsPlugin.Instance.UndoLimit.Value;
            if (surplus > 0)
            {
                _done.RemoveRange(0, surplus);
            }
        }

        private void ForgetOtherWorlds()
        {
            if (_world != ZNet.instance)
            {
                _world = ZNet.instance;
                _done.Clear();
                _undone.Clear();
            }
        }
    }
}
