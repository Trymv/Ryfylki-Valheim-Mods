using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Jobs
{
    /// <summary>Guards bring missiles from their own chest to the ballistas of the town. What they carry is saved with them.</summary>
    internal sealed class BallistaFilling
    {
        private const float SecondsBetweenLooks = 15f;
        private const float SecondsToAvoid = 300f;
        private const float ChestDistance = 2f;

        private const float PlaceDistance = 0.7f;
        private const string UseAnimation = "interact";
        private const string AddMissile = "RPC_AddAmmo";

        /// <summary>Those without a way, and when to try them again.</summary>
        private readonly Dictionary<Turret, float> _unreachable = new Dictionary<Turret, float>();
        private Turret _ballista;
        private string _missile;
        private Vector3? _place;
        private float _nextLook;

        /// <returns>False when there is nothing to do.</returns>
        public bool TryFill(SettlerMind mind, float dt)
        {
            if (_ballista == null && !TryChoose(mind))
            {
                return false;
            }

            if (!CanStillFill(mind))
            {
                Forget(mind);
                return false;
            }

            mind.Body.Goal = _ballista;
            if (mind.Combat.Tower.TryStepDown(mind, dt))
            {
                return true;
            }

            if (CountCarried(mind, _missile) > 0)
            {
                BringToBallista(mind, dt);
            }
            else
            {
                FetchFromChest(mind, dt);
            }

            return true;
        }

        private static int CountCarried(SettlerMind mind, string missile) => mind.Settler.Carried.TryGetValue(missile, out int amount) ? amount : 0;

        private static int CountOwned(SettlerMind mind, string missile) => CountCarried(mind, missile) + ChestAccess.CountPrefab(OwnChest(mind), missile);

        private static Container OwnChest(SettlerMind mind) => mind.Table.Objects.FindChest(mind.Settler.ChestId);

        private static bool IsTaken(SettlerMind mind, Turret ballista) => SettlerBody.All.Any(other => other != mind.Body && other.Goal == ballista);

        private static string ChooseMissile(SettlerMind mind, Turret ballista)
        {
            IEnumerable<string> bestFirst = ballista.m_allowedAmmo
                .Select(kind => kind.m_ammo)
                .OrderByDescending(missile => missile.m_itemData.GetDamage().GetTotalDamage())
                .Select(missile => missile.name);
            return BallistaSupply.ChooseKind(ballista.GetAmmoType(), ballista.GetAmmo(), bestFirst, missile => CountOwned(mind, missile));
        }

        private bool TryChoose(SettlerMind mind)
        {
            if (Time.time < _nextLook || OwnChest(mind) == null)
            {
                return false;
            }

            _nextLook = Time.time + SecondsBetweenLooks;
            _unreachable.Where(place => place.Key == null || Time.time > place.Value).Select(place => place.Key).ToList().ForEach(ballista => _unreachable.Remove(ballista));
            _ballista = mind.Table.Objects.Ballistas
                .Where(ballista => BallistaSupply.NeedsMissiles(ballista.GetAmmo(), ballista.m_maxAmmo) && !_unreachable.ContainsKey(ballista) && !IsTaken(mind, ballista))
                .OrderBy(ballista => Vector3.Distance(ballista.transform.position, mind.transform.position))
                .FirstOrDefault(ballista => ChooseMissile(mind, ballista) != null);
            _missile = _ballista == null ? null : ChooseMissile(mind, _ballista);
            return _ballista != null;
        }

        /// <summary>A player may have filled it, or emptied the chest, in the meantime.</summary>
        private bool CanStillFill(SettlerMind mind)
        {
            bool isSameKind = _ballista.GetAmmo() <= 0 || _ballista.GetAmmoType() == _missile;
            return isSameKind && _ballista.GetAmmo() < _ballista.m_maxAmmo && CountOwned(mind, _missile) > 0;
        }

        private void Forget(SettlerMind mind)
        {
            _ballista = null;
            _place = null;
            mind.Body.Goal = null;
        }

        private void FetchFromChest(SettlerMind mind, float dt)
        {
            Container chest = OwnChest(mind);
            mind.Body.Status = "Fetching missiles for a ballista";
            if (!mind.WalkHomeTo(chest.transform.position, ChestDistance, false, dt))
            {
                return;
            }

            int amount = ChestAccess.TryUse(chest) ? BallistaSupply.AmountToBring(_ballista.GetAmmo(), _ballista.m_maxAmmo, ChestAccess.CountPrefab(chest, _missile)) : 0;
            if (amount <= 0 || !ChestAccess.TryTake(chest, _missile, amount))
            {
                // Somebody has the chest open. The guard goes back to work and tries again later.
                Forget(mind);
                return;
            }

            mind.Body.PlayAnimation(UseAnimation);
            Goods.Add(mind.Settler.Carried, _missile, amount);
            mind.Table.Save();
        }

        private void BringToBallista(SettlerMind mind, float dt)
        {
            mind.Body.Status = "Filling a ballista";
            _place = _place ?? BallistaPlace.For(mind, _ballista);
            WalkResult result = mind.WalkTo(_place.Value, PlaceDistance, false, dt, true);
            if (result == WalkResult.Stuck)
            {
                SettlersPlugin.Log.LogInfo($"{mind.Settler.Name} found no way from {mind.transform.position} to {_place.Value} beside a ballista.");
                _unreachable[_ballista] = Time.time + SecondsToAvoid;
                Forget(mind);
            }
            else if (result == WalkResult.Arrived && mind.Face(_ballista.transform.position, 30f))
            {
                mind.Body.PlayAnimation(UseAnimation);
                Load(mind);
                Forget(mind);

                // The next one may be empty too.
                _nextLook = 0f;
            }
        }

        private void Load(SettlerMind mind)
        {
            int before = _ballista.GetAmmo();
            int carried = CountCarried(mind, _missile);
            int amount = BallistaSupply.AmountToBring(before, _ballista.m_maxAmmo, carried);
            ZNetView view = _ballista.GetComponentInParent<ZNetView>();
            view.ClaimOwnership();

            // The game's own way for the first missile, with its sound. It would play that sound for each one.
            view.InvokeRPC(AddMissile, _missile);
            view.GetZDO().Set(ZDOVars.s_ammo, before + amount);
            view.GetZDO().Set(ZDOVars.s_ammoType, _missile);
            mind.Settler.Carried[_missile] = carried - amount;
            if (carried == amount)
            {
                mind.Settler.Carried.Remove(_missile);
            }

            mind.Table.Save();
        }
    }
}
