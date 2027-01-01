using System.Linq;

namespace RyfylkiSettlers.City
{
    /// <summary>Research that counts for all towns and players. It is saved as keys of the world, which every computer knows.</summary>
    internal sealed class WorldResearch
    {
        private readonly string _key;
        private readonly int _highest;

        /// <param name="key">Saved in worlds: never change it. The rank follows it.</param>
        public WorldResearch(string key, int highest)
        {
            _key = key;
            _highest = highest;
        }

        /// <summary>From 0.</summary>
        public int Rank => ZoneSystem.instance == null ? 0 : Enumerable.Range(1, _highest).TakeWhile(rank => ZoneSystem.instance.GetGlobalKey(_key + rank)).Count();

        /// <summary>Never lowers it.</summary>
        public void RaiseTo(int rank) => Enumerable.Range(1, _highest).Where(step => step <= rank && !ZoneSystem.instance.GetGlobalKey(_key + step)).ToList().ForEach(step => ZoneSystem.instance.SetGlobalKey(_key + step));

        public void Remove() => Enumerable.Range(1, _highest).Select(rank => _key + rank).Where(ZoneSystem.instance.GetGlobalKey).ToList().ForEach(ZoneSystem.instance.RemoveGlobalKey);
    }
}
