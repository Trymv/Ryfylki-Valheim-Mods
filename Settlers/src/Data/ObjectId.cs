using UnityEngine;

namespace RyfylkiSettlers.Data
{
    /// <summary>
    /// An own number on beds and chests that settlers use. The game gives its objects new ids each time a world is loaded,
    /// so those cannot be saved.
    /// </summary>
    internal static class ObjectId
    {
        /// <summary>Saved in worlds: never change this name.</summary>
        public static readonly int Key = "ryfylki.settlers.id".GetStableHashCode();

        public static long Of(Component part)
        {
            ZNetView view = part == null ? null : part.GetComponentInParent<ZNetView>();
            return view != null && view.IsValid() ? view.GetZDO().GetLong(Key) : 0L;
        }

        public static long GetOrMake(Component part)
        {
            long known = Of(part);
            if (known != 0L)
            {
                return known;
            }

            ZNetView view = part.GetComponentInParent<ZNetView>();
            view.ClaimOwnership();
            long made = MakeNew();
            view.GetZDO().Set(Key, made);
            return made;
        }

        public static long MakeNew()
        {
            long made = System.BitConverter.ToInt64(System.Guid.NewGuid().ToByteArray(), 0);
            return made == 0L ? 1L : made;
        }
    }
}
