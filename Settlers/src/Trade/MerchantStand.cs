using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Interface;
using UnityEngine;

namespace RyfylkiSettlers.Trade
{
    /// <summary>
    /// The merchant with the cart. Each computer makes its own from what is saved in the town, so nothing of it is saved in the
    /// world, and nothing can be hit or lost.
    /// </summary>
    internal sealed class MerchantStand : MonoBehaviour, Hoverable, Interactable
    {
        public const string Title = "Travelling merchant";

        private const float TurnSpeed = 120f;
        private const float SeenDistance = 8f;

        /// <summary>Between the cart and the side of it, in metres each second.</summary>
        private const float StepSpeed = 1.5f;

        private static readonly int s_forwardSpeed = Animator.StringToHash("forward_speed");
        private static readonly Dictionary<CommanderTable, MerchantStand> s_stands = new Dictionary<CommanderTable, MerchantStand>();

        private CommanderTable _table;
        private Transform _body;

        /// <summary>Where the person is, seen from the cart. Kept here, because nothing else may change it.</summary>
        private Vector3 _step;
        private Animator _animator;
        private Collider[] _colliders = new Collider[0];
        private int _seed;

        /// <summary>Of all merchants who stand somewhere.</summary>
        public static List<Collider> Colliders => s_stands.Values.Where(stand => stand != null && !stand.IsWalking).SelectMany(stand => stand._colliders).ToList();

        public bool IsWalking { get; private set; }

        /// <summary>First the merchant and then the cart.</summary>
        public Vector3[] PlacesOnGround => new[] { transform.TransformPoint(MerchantWalk.PullerPlace), transform.position };

        /// <summary>For each computer: shows the merchant while a visit goes on.</summary>
        public static void Check(CommanderTable table)
        {
            MerchantVisit visit = table.Record.Merchant;
            s_stands.TryGetValue(table, out MerchantStand stand);
            if (stand != null && (!IsShown(visit) || stand._seed != visit.Seed))
            {
                Destroy(stand.gameObject);
                stand = null;
            }

            if (stand == null && IsShown(visit))
            {
                Make(table, visit);
            }
        }

        /// <returns>Null when there is none.</returns>
        public static MerchantStand Of(CommanderTable table) => s_stands.TryGetValue(table, out MerchantStand stand) && stand != null ? stand : null;

        public static void Remove(CommanderTable table)
        {
            if (s_stands.TryGetValue(table, out MerchantStand stand) && stand != null)
            {
                Destroy(stand.gameObject);
            }

            s_stands.Remove(table);
        }

        public string GetHoverText() => Localization.instance.Localize($"{Title}\n[<color=yellow><b>$KEY_Use</b></color>] Trade");

        public string GetHoverName() => Title;

        public float GetHoverOffset() => 0f;

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || user != Player.m_localPlayer || _table == null || !_table.IsReady || !_table.Record.Merchant.IsHere)
            {
                return false;
            }

            CityWindow.OpenShop(_table, transform);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        private static bool IsShown(MerchantVisit visit) => visit.IsHere || visit.IsLeaving;

        private static void Make(CommanderTable table, MerchantVisit visit)
        {
            GameObject holder = new GameObject("Ryfylki merchant");
            holder.transform.SetPositionAndRotation(visit.Place, Quaternion.Euler(0f, visit.Yaw, 0f));
            MerchantStand stand = holder.AddComponent<MerchantStand>();
            stand._table = table;
            stand._seed = visit.Seed;

            // Known before the look is made, so a mistake there is not repeated every second.
            s_stands[table] = stand;
            MerchantWalk.Move(holder.transform, visit);
            MerchantModel.AddCart(holder.transform);
            stand._body = MerchantModel.AddPerson(holder.transform, visit.Seed);
            stand._animator = stand._body.GetComponentInChildren<Animator>();
            stand._colliders = holder.GetComponentsInChildren<Collider>(true);

            // Without the steps from the side of the cart to its front.
            stand._step = MerchantWalk.IsWalking(visit) ? MerchantWalk.PullerPlace : MerchantModel.PersonPlace;
            stand.PlacePerson();
            Player player = Player.m_localPlayer;
            if (player != null && visit.IsHere && MerchantSchedule.IsNew(visit) && table.Record.Area.Contains(player.transform.position, SeenDistance))
            {
                player.Message(MessageHud.MessageType.Center, "A travelling merchant comes to the town");
            }
        }

        /// <summary>On the ground, because the cart can stand on a slope.</summary>
        private void PlacePerson() => _body.position = MerchantWalk.OnGround(transform.TransformPoint(_step));

        private void Update()
        {
            if (_body == null || _table == null || !_table.IsReady)
            {
                return;
            }

            MerchantVisit visit = _table.Record.Merchant;
            bool isWalking = MerchantWalk.IsWalking(visit);

            // Somebody who leaves is no obstacle when the game looks for the way out.
            SetSolid(!isWalking && !visit.IsLeaving);
            IsWalking = isWalking;
            Vector3 lastPlace = transform.position;
            MerchantWalk.Move(transform, visit);
            float speed = Utils.DistanceXZ(transform.position, lastPlace) / Mathf.Max(Time.deltaTime, 0.001f);
            bool isStepping = StepTo(isWalking ? MerchantWalk.PullerPlace : MerchantModel.PersonPlace);
            PlacePerson();
            _animator.SetFloat(s_forwardSpeed, isStepping ? StepSpeed : Mathf.Min(speed, MerchantWalk.Speed), 0.2f, Time.deltaTime);
            if (isWalking)
            {
                TurnTo(transform.forward);
            }
            else if (!isStepping)
            {
                LookAtPlayer();
            }
        }

        private void SetSolid(bool isSolid)
        {
            foreach (Collider part in _colliders.Where(part => part != null && part.enabled != isSolid))
            {
                part.enabled = isSolid;
            }
        }

        /// <returns>False when the merchant is there.</returns>
        private bool StepTo(Vector3 place)
        {
            Vector3 step = place - _step;
            const float nearEnough = 0.02f;
            if (step.magnitude < nearEnough)
            {
                return false;
            }

            TurnTo(transform.TransformDirection(step));
            _step = Vector3.MoveTowards(_step, place, StepSpeed * Time.deltaTime);
            return true;
        }

        private void LookAtPlayer()
        {
            Player player = Player.GetClosestPlayer(_body.position, SeenDistance);
            if (player != null)
            {
                TurnTo(player.transform.position - _body.position);
            }
        }

        private void TurnTo(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                _body.rotation = Quaternion.RotateTowards(_body.rotation, Quaternion.LookRotation(direction), TurnSpeed * Time.deltaTime);
            }
        }
    }
}
