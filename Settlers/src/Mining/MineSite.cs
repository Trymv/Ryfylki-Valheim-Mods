using System.Collections.Generic;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>A mine in the world, near or far away.</summary>
    internal sealed class MineSite
    {
        public const int LongestName = 20;

        /// <summary>How far beside the middle of a vein a mine can stand.</summary>
        private const float VeinDistance = 10f;
        private const float SecondsBetweenSearches = 3f;

        /// <summary>Saved in worlds: never change this name.</summary>
        private static readonly int s_usedKey = "ryfylki.settlers.mineused".GetStableHashCode();

        /// <summary>Saved in worlds: never change this name.</summary>
        private static readonly int s_nameKey = "ryfylki.settlers.minename".GetStableHashCode();

        private readonly ZDO _data;
        private readonly ZDOID _id;
        private Vein _vein;
        private float _nextSearch;

        public MineSite(ZDO data)
        {
            _data = data;
            _id = data.m_uid;
        }

        public long Id => _data.GetLong(ObjectId.Key);

        /// <summary>What the player calls it. Empty at first.</summary>
        public string Name
        {
            get => _data.GetString(s_nameKey);
            set
            {
                _data.SetOwner(ZDOMan.GetSessionID());
                _data.Set(s_nameKey, value);
            }
        }

        /// <summary>The player who built it.</summary>
        public long BuilderId => _data.GetLong(ZDOVars.s_creator);

        public Vector3 Place => _data.GetPosition();

        /// <summary>The game uses the same objects again for other things.</summary>
        public bool IsValid => _data.IsValid() && _data.m_uid == _id && _data.GetPrefab() == MinePiece.Hash;

        /// <summary>Null on plain ground, and when the vein below was not dug free yet.</summary>
        public Vein Vein
        {
            get
            {
                LookForVein();
                return _vein;
            }
        }

        /// <summary>What another computer needs to know this mine and work in it.</summary>
        public IEnumerable<ZDOID> DataIds => Vein == null ? new[] { _id } : new[] { _id, Vein.DataId };

        public static bool IsUsed(ZDO data) => data.GetBool(s_usedKey);

        public bool IsSame(ZDO data) => _id == data.m_uid;

        /// <summary>At most every few seconds.</summary>
        public void LookForVein()
        {
            if (Time.time >= _nextSearch)
            {
                _nextSearch = Time.time + SecondsBetweenSearches;
                _vein = Vein.NearExposed(Place, VeinDistance);
            }
        }

        /// <summary>Works for some seconds, and adds what was found.</summary>
        /// <param name="pickaxe">A better one breaks more plain stone. A vein always takes the same time. Can be null.</param>
        public void Dig(Dictionary<string, int> carried, float seconds, ItemDrop.ItemData pickaxe)
        {
            MarkUsed();
            Vein vein = Vein;
            if (vein == null)
            {
                float factor = pickaxe == null ? 1f : MineMath.StoneFactor(pickaxe.m_shared.m_toolTier, pickaxe.m_quality);
                Goods.Add(carried, "Stone", WorkMath.WholeAmount(MineMath.StonesEachSecond(SettlersPlugin.Options.StonesFromMine.Value) * factor * seconds, Random.value));
                return;
            }

            SettlerOptions options = SettlersPlugin.Options;
            int finds = WorkMath.WholeAmount(MineMath.FindsEachSecond(vein.Parts, options.VeinTimes.Value, options.VeinDays.Value) * seconds, Random.value);
            bool isLeft = true;
            for (int i = 0; i < finds && isLeft; i++)
            {
                isLeft = vein.Dig(carried);
            }

            if (!isLeft)
            {
                _nextSearch = 0f;
            }
        }

        public string Describe()
        {
            Vein vein = Vein;
            string content = vein == null ? "Only stone" : $"{vein.Kind.Title}, {vein.ShareLeft() * 100f:0}% left";
            return Name.Length == 0 ? content : $"{Name}: {content}";
        }

        private void MarkUsed()
        {
            if (!IsUsed(_data))
            {
                _data.SetOwner(ZDOMan.GetSessionID());
                _data.Set(s_usedKey, true);
            }
        }
    }
}
