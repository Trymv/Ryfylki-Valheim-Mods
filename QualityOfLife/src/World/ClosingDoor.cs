using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>
    /// Closes one door, gate or drawbridge that a player built, some time after it was opened. It can also be told to stay
    /// open, and knows the other half of a double door.
    /// </summary>
    internal sealed class ClosingDoor : MonoBehaviour
    {
        private const float SecondsBetweenChecks = 0.5f;
        private const float PersonDistance = 1.6f;
        private const float RoomAroundPeople = 1f;
        private const float DefaultWidth = 2f;
        private const float SmallestWidth = 0.5f;
        private const float LargestHeightDifference = 0.3f;
        private const float LargestDepthDifference = 0.5f;
        private const float OppositeDirections = -0.95f;
        private const int Closed = 0;
        private const int RaisedBridge = 1;
        private static readonly int s_keepOpenData = "ryfylki.keepOpen".GetStableHashCode();
        private static readonly List<ClosingDoor> s_loaded = new List<ClosingDoor>();

        private Door _door;
        private Piece _piece;
        private float _width = DefaultWidth;
        private Vector3 _middle;
        private float _openSeconds;
        private int _lastClosedState = RaisedBridge;

        public ZDO Data => GameAccess.SavedData(this);

        /// <summary>Drawbridges are saved the other way round: zero is down, which is open.</summary>
        public bool IsOpen => Data != null && Data.GetInt(ZDOVars.s_state) != Closed != _door.m_invertedOpenClosedText;

        public bool IsKeptOpen
        {
            get => Data != null && Data.GetBool(s_keepOpenData);
            set => Data?.Set(s_keepOpenData, value);
        }

        public bool IsBuiltByPlayer => _piece != null && _piece.IsPlacedByPlayer();

        public bool CanBeUsed => Data != null && GameAccess.CanUseDoor(_door);

        public Door Door => _door;

        /// <summary>The other half of a double door: the same kind, right beside this one and turned the other way.</summary>
        public ClosingDoor FindOtherHalf() => s_loaded.Find(other => other != this && other.Data != null && other.IsBuiltByPlayer && IsOtherHalf(other));

        private bool IsOtherHalf(ClosingDoor other)
        {
            Vector3 offset = transform.InverseTransformPoint(other.transform.TransformPoint(other._middle)) - _middle;
            float distance = Mathf.Abs(offset.x);
            return other.Data.GetPrefab() == Data.GetPrefab()
                && distance > _width * 0.5f && distance < _width * 1.25f
                && Mathf.Abs(offset.y) < LargestHeightDifference && Mathf.Abs(offset.z) < LargestDepthDifference
                && Vector3.Dot(other.transform.forward, transform.forward) < OppositeDirections;
        }

        private void Awake()
        {
            _door = GetComponent<Door>();
            _piece = GetComponentInParent<Piece>();
            Measure();
            s_loaded.Add(this);
        }

        private void Start() => InvokeRepeating(nameof(Check), SecondsBetweenChecks, SecondsBetweenChecks);

        private void OnDestroy() => s_loaded.Remove(this);

        /// <summary>Some doors have their position at the hinge and others in the middle, so the corners are used.</summary>
        private void Measure()
        {
            List<Transform> corners = new List<Transform>();
            if (_piece != null)
            {
                _piece.GetSnapPoints(corners);
            }

            List<float> places = corners.Select(corner => transform.InverseTransformPoint(corner.position).x).ToList();
            if (places.Count > 0 && places.Max() - places.Min() > SmallestWidth)
            {
                _width = places.Max() - places.Min();
                _middle = new Vector3((places.Max() + places.Min()) * 0.5f, 0f, 0f);
            }
        }

        private void Check()
        {
            if (!GameAccess.IsOwner(this) || !IsBuiltByPlayer)
            {
                return;
            }

            if (!IsOpen)
            {
                Rest();
                return;
            }

            _openSeconds += SecondsBetweenChecks;
            QualityOptions options = QualityOfLifePlugin.Options;
            bool isTime = options.ClosingDoors.Value && _openSeconds >= options.DoorDelay.Value && !IsKeptOpen;
            if (isTime && CanBeUsed && !IsSomebodyInTheWay())
            {
                Data.Set(ZDOVars.s_state, _door.m_invertedOpenClosedText ? _lastClosedState : Closed);
            }
        }

        private void Rest()
        {
            _openSeconds = 0f;
            _lastClosedState = _door.m_invertedOpenClosedText ? Data.GetInt(ZDOVars.s_state) : _lastClosedState;
            if (IsKeptOpen)
            {
                IsKeptOpen = false;
            }
        }

        private bool IsSomebodyInTheWay()
        {
            if (Character.IsCharacterInRange(transform.position, PersonDistance))
            {
                return true;
            }

            // Gates and drawbridges reach much further than the middle of the piece.
            List<Bounds> parts = GetComponentsInChildren<Collider>().Where(part => !part.isTrigger).Select(part => part.bounds).ToList();
            parts = parts.ConvertAll(part => new Bounds(part.center, part.size + (Vector3.one * RoomAroundPeople)));
            return Character.GetAllCharacters().Exists(character => parts.Exists(part => part.Contains(character.transform.position)));
        }

        [HarmonyPatch(typeof(Door), "Awake")]
        internal static class AddPatch
        {
            private static void Postfix(Door __instance)
            {
                bool canClose = __instance.m_keyItem == null && !__instance.m_canNotBeClosed;
                if (canClose && GameAccess.SavedData(__instance) != null)
                {
                    __instance.gameObject.AddComponent<ClosingDoor>();
                }
            }
        }
    }
}
