using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>One vein in the world. It can also be far away, as only its saved data is used.</summary>
    internal sealed class Vein
    {
        /// <summary>Saved in worlds: never change this name.</summary>
        private static readonly int s_findsKey = "ryfylki.settlers.finds".GetStableHashCode();

        /// <summary>Saved in worlds: never change this name.</summary>
        private static readonly int s_exposedKey = "ryfylki.settlers.exposed".GetStableHashCode();

        /// <summary>Miners get less ore than a player out of the same rock, but as much stone.</summary>
        private const float OreShare = 0.5f;
        private const string Stone = "Stone";

        private static readonly List<ZDO> s_found = new List<ZDO>();

        private readonly ZDO _data;
        private readonly ZDOID _id;

        private Vein(ZDO data, VeinKind kind)
        {
            _data = data;
            _id = data.m_uid;
            Kind = kind;
            Rock = kind.Rock;
        }

        public VeinKind Kind { get; }

        public MineRock5 Rock { get; }

        public Vector3 Place => _data.GetPosition();

        public ZDOID DataId => _id;

        public int Parts => Mathf.Max(1, Rock.GetComponentsInChildren<Collider>(true).Length);

        /// <summary>
        /// Whether somebody dug it free. This is only seen while the vein is loaded, and remembered from then on, also when the
        /// ground is put back.
        /// </summary>
        private bool IsExposed
        {
            get
            {
                bool wasBrokenOpen = Kind.WholeHash != 0 && !IsWhole;
                if (!Kind.IsBuried || wasBrokenOpen || _data.GetBool(s_exposedKey))
                {
                    return true;
                }

                ZNetView view = ZNetScene.instance.FindInstance(_data);
                if (view == null || !VeinExposure.IsVisible(view.gameObject))
                {
                    return false;
                }

                _data.SetOwner(ZDOMan.GetSessionID());
                _data.Set(s_exposedKey, true);
                return true;
            }
        }

        /// <summary>The game uses the same objects again for other things.</summary>
        private bool IsValid => _data.IsValid() && _data.m_uid == _id;

        private bool IsWhole => _data.GetPrefab() == Kind.WholeHash;

        /// <returns>The nearest vein that was dug free, measured on the map, or null.</returns>
        public static Vein NearExposed(Vector3 place, float distance)
        {
            s_found.Clear();
            Vector2s middle = ZoneSystem.GetZone(place);
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    ZDOMan.instance.FindSectorObjects(new Vector2s(middle.x + x, middle.y + y), new SimulationDistance(0, 0), s_found);
                }
            }

            // A rock that was broken a moment ago is still there beside its parts.
            return s_found
                .Where(data => data.IsValid() && Utils.DistanceXZ(data.GetPosition(), place) <= distance)
                .Select(data => (Data: data, Kind: VeinKinds.Of(data)))
                .Where(found => found.Kind != null && found.Kind.Rock != null)
                .OrderBy(found => found.Data.GetPrefab() == found.Kind.WholeHash ? 1 : 0)
                .ThenBy(found => Utils.DistanceXZ(found.Data.GetPosition(), place))
                .Select(found => new Vein(found.Data, found.Kind))
                .FirstOrDefault(vein => vein.ReadHealth().PartsLeft > 0 && vein.IsExposed);
        }

        /// <returns>False for everything else that the wishbone finds, such as mud piles.</returns>
        public static bool IsDugFree(Beacon beacon)
        {
            ZNetView view = beacon.GetComponentInParent<ZNetView>();
            ZDO data = view == null ? null : view.GetZDO();
            VeinKind kind = data == null ? null : VeinKinds.Of(data);
            return kind != null && kind.Rock != null && new Vein(data, kind).IsExposed;
        }

        /// <returns>From 1 for a new vein to 0.</returns>
        public float ShareLeft()
        {
            float finds = SettlersPlugin.Options.VeinTimes.Value;
            return IsValid ? Mathf.Clamp01((ReadHealth().PartsLeft - _data.GetInt(s_findsKey) / finds) / Parts) : 0f;
        }

        /// <summary>Gives what a player gets for one part of the vein, and uses the vein up a little.</summary>
        /// <returns>False when the vein is used up.</returns>
        public bool Dig(Dictionary<string, int> carried)
        {
            if (!IsValid || ReadHealth().PartsLeft == 0)
            {
                return false;
            }

            Dictionary<string, int> found = new Dictionary<string, int>();
            Goods.AddDrops(found, Rock.m_dropItems);
            found.ToList().ForEach(goods => Goods.Add(carried, goods.Key, goods.Key == Stone ? goods.Value : WorkMath.WholeAmount(goods.Value * OreShare, Random.value)));
            if (!_data.IsOwner())
            {
                _data.SetOwner(ZDOMan.GetSessionID());
            }

            int finds = _data.GetInt(s_findsKey) + 1;
            bool isPartUsedUp = finds >= SettlersPlugin.Options.VeinTimes.Value;
            _data.Set(s_findsKey, isPartUsedUp ? 0 : finds);
            return !isPartUsedUp || BreakPart();
        }

        private RockHealth ReadHealth() => RockHealth.Read(IsWhole ? string.Empty : _data.GetString(ZDOVars.s_health), Parts, Rock.m_health);

        /// <returns>False when it was the last one.</returns>
        private bool BreakPart()
        {
            if (IsWhole && !TryBreakOpen())
            {
                return false;
            }

            RockHealth health = ReadHealth();
            health.BreakOne(Random.value);
            _data.Set(ZDOVars.s_health, health.ToText());
            if (health.PartsLeft > 0)
            {
                return true;
            }

            ZNetView view = ZNetScene.instance.FindInstance(_data);
            if (view != null)
            {
                ZNetScene.instance.Destroy(view.gameObject);
            }
            else
            {
                ZDOMan.instance.DestroyZDO(_data);
            }

            return false;
        }

        /// <summary>Turns a whole rock of the game into the one that is made of parts.</summary>
        /// <returns>False when the game did that itself, with new data. The next search finds it.</returns>
        private bool TryBreakOpen()
        {
            ZNetView view = ZNetScene.instance.FindInstance(_data);
            if (view != null)
            {
                view.GetComponent<Destructible>().DestroyNow();
                return false;
            }

            _data.SetPrefab(Kind.Hash);
            return true;
        }
    }
}
