using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.Mining
{
    /// <summary>A mine near a player.</summary>
    internal sealed class MineBuilding : MonoBehaviour, Hoverable, Interactable, TextReceiver
    {
        private const float SecondsBetweenChecks = 2f;
        private const float SecondsBetweenLooks = 5f;
        private const float EntranceDistance = 1.9f;

        private static readonly List<MineBuilding> s_all = new List<MineBuilding>();

        private ZNetView _view;
        private MineSite _site;

        /// <summary>In front of the opening, on the ground. A mine on a slope can be partly inside it.</summary>
        public Vector3 Entrance
        {
            get
            {
                Vector3 place = transform.position + transform.forward * EntranceDistance;
                bool hasGround = ZoneSystem.instance.GetGroundHeight(place, out float height);
                return new Vector3(place.x, hasGround ? Mathf.Max(place.y, height) : place.y, place.z);
            }
        }

        public static MineBuilding Find(long mineId) => s_all.FirstOrDefault(mine => mine != null && mine._site.IsValid && mine._site.Id == mineId);

        public string GetHoverText() => Localization.instance.Localize($"{MinePiece.Title}\n<size=80%>{Describe()}</size>\n[<color=yellow><b>$KEY_Use</b></color>] Give it a name");

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || user != Player.m_localPlayer || !_view.IsValid())
            {
                return false;
            }

            if (PrivateArea.CheckAccess(transform.position))
            {
                TextInput.instance.RequestText(this, "Name of the mine", MineSite.LongestName);
            }

            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        /// <summary>What the game's text window starts with.</summary>
        public string GetText() => _site.Name;

        public void SetText(string text)
        {
            if (_view.IsValid())
            {
                _site.Name = text.Trim();
            }
        }

        public string GetHoverName() => MinePiece.Title;

        public float GetHoverOffset() => 0f;

        private void Awake()
        {
            _view = GetComponent<ZNetView>();

            // The piece in the player's hand has no data.
            if (_view == null || _view.GetZDO() == null)
            {
                enabled = false;
                return;
            }

            if (_view.IsOwner())
            {
                ObjectId.GetOrMake(this);
            }

            _site = MineList.Add(_view.GetZDO());
            s_all.Add(this);
            InvokeRepeating(nameof(CheckUse), 0f, SecondsBetweenChecks);
            InvokeRepeating(nameof(LookForVein), SecondsBetweenLooks, SecondsBetweenLooks);
        }

        private void OnDestroy() => s_all.Remove(this);

        private string Describe() => _site.Vein == null ? $"{_site.Describe()}. No exposed vein here" : _site.Describe();

        /// <summary>A vein that was dug free can only be seen while it is loaded, so the mine must not wait until somebody asks.</summary>
        private void LookForVein()
        {
            if (_site.IsValid)
            {
                _site.LookForVein();
            }
        }

        /// <summary>A used mine gives nothing back.</summary>
        private void CheckUse()
        {
            if (_view.IsValid() && MineSite.IsUsed(_view.GetZDO()))
            {
                GetComponent<Piece>().m_resources = new Piece.Requirement[0];
                CancelInvoke(nameof(CheckUse));
            }
        }
    }
}
