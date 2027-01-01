using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Thralls;
using RyfylkiSettlers.Trade;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>The heart of a town. The computer that owns the table also moves its settlers.</summary>
    internal sealed class CommanderTable : MonoBehaviour, Hoverable, Interactable, ITown
    {
        public const string Title = "Jarl's Table";

        private const float FirstAreaSide = 20f;
        private const float SecondsBetweenChecks = 1f;
        private const float SecondsBeforeFirstCheck = 3f;
        private const string MoveMessage = "RyfylkiMoveTable";

        /// <summary>Saved in worlds: never change this name.</summary>
        public static readonly int CityKey = "ryfylki.settlers.city".GetStableHashCode();

        private ZNetView _view;
        private CityRecord _record;
        private uint _readRevision;
        private bool _isUnreadable;
        private bool _isPacked;
        private bool _isSettled;
        private float _askedAt = float.NegativeInfinity;
        private DoorKeeper _doors;
        private Absence _absence;

        public bool IsReady => _view != null && _view.IsValid() && !_isUnreadable;

        public MerchantPlanner MerchantPlanner { get; private set; }

        public bool IsOwner => _view.IsOwner();

        public ZDOID DataId => _view.GetZDO().m_uid;

        public CityObjects Objects { get; } = new CityObjects();

        /// <summary>Do not keep parts of this: it is read again when another player changes something. Call <see cref="Save"/> after each change.</summary>
        public CityRecord Record
        {
            get
            {
                if (_record == null || _view.GetZDO().DataRevision != _readRevision)
                {
                    Read();
                }

                return _record;
            }
        }

        public void Save()
        {
            _view.ClaimOwnership();
            _view.GetZDO().Set(CityKey, _record.ToBytes());
            _readRevision = _view.GetZDO().DataRevision;
        }

        public string GetHoverText()
        {
            string text = _isUnreadable
                ? $"This town was made by a newer version of {SettlersPlugin.PluginName}"
                : $"{Title}\n<size=80%>{Record.Title}</size>\n[<color=yellow><b>$KEY_Use</b></color>] Manage the town";
            return Localization.instance.Localize(text);
        }

        public string GetHoverName() => Title;

        public float GetHoverOffset() => 0f;

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || !IsReady || user != Player.m_localPlayer)
            {
                return false;
            }

            if (PrivateArea.CheckAccess(transform.position) && !IsWaitingForTown())
            {
                Objects.Refresh(Record.Area);
                CityWindow.Open(this);
            }

            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        public void MoveTo(Vector3 position, Quaternion rotation) => _view.InvokeRPC(ZNetView.Everybody, MoveMessage, position, rotation);

        public SettlerRecord Hire()
        {
            SettlerRecord settler = SettlerLooks.MakeNew(Record.Settlers.Select(other => other.Name).ToList());
            settler.TaxedDay = Tax.Today;
            StarterClothes.Dress(settler);
            Record.Settlers.Add(settler);
            Save();
            CheckBodies();
            return settler;
        }

        /// <summary>The settler wakes up in the own bed, or beside the table.</summary>
        public void Revive(long settlerId)
        {
            SettlerFate.MarkAlive(this, settlerId);
            CheckBodies();
        }

        /// <summary>A settler who came along from another place. The same as hiring, but without cost and with the old gear.</summary>
        public void Spawn(long settlerId)
        {
            SettlerRecord settler = Record.Find(settlerId);
            settler.IsPacked = false;
            settler.WorkedUntil = ZNet.instance.GetTimeSeconds();
            settler.TaxedDay = Math.Max(settler.TaxedDay, Tax.Today);
            Save();
            CheckBodies();
        }

        /// <summary>Keeps the town for the next table, and removes this one.</summary>
        public void Pack()
        {
            CheckBodies();
            CityRecord moved = CityRecord.Read(Record.ToBytes());
            moved.LeavePlace();
            if (MovedTowns.TryKeep(moved, ObjectId.GetOrMake(this), transform.position))
            {
                _isPacked = true;
                SettlersPlugin.Log.LogInfo($"{moved.Title} with {moved.Settlers.Count} settlers waits for a new table.");
                GetComponent<WearNTear>().Remove();
            }
            else
            {
                TownMove.Stop(this);
            }
        }

        /// <summary>A town that moved here.</summary>
        /// <param name="tableId">Of the old table, so that books still find the town.</param>
        /// <returns>False when this table already has an own town.</returns>
        public bool TryReceive(CityRecord town, long tableId)
        {
            if (HasTown)
            {
                return false;
            }

            town.Area = FirstArea;
            town.Settlers.ForEach(settler => settler.WorkedUntil = ZNet.instance.GetTimeSeconds());
            _record = town;
            Save();
            _view.GetZDO().Set(ObjectId.Key, tableId);
            MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, $"{town.Title} has moved here");
            return true;
        }

        /// <summary>No other town waits for this table.</summary>
        public void StayNew() => _isSettled = true;

        /// <summary>Drops the gear and what the settler carries in front of the table, and forgets the settler.</summary>
        public void Dismiss(long settlerId)
        {
            SettlerRecord settler = Record.Find(settlerId);
            DropBelongings(settler);
            Record.Settlers.Remove(settler);
            Save();
            CheckBodies();
        }

        private bool HasTown => _view.GetZDO().GetByteArray(CityKey) != null;

        private AreaRectangle FirstArea => new AreaRectangle(transform.position, FirstAreaSide, FirstAreaSide, transform.eulerAngles.y);

        /// <summary>A new table first asks whether the player who built it has moved a town.</summary>
        private bool IsWaitingForTown()
        {
            const float longestWait = 10f;
            if (_isSettled || !IsOwner || HasTown)
            {
                return false;
            }

            if (float.IsNegativeInfinity(_askedAt))
            {
                _askedAt = Time.time;
                MovedTowns.Ask(DataId, GetComponent<Piece>().GetCreator());
            }

            return !_isSettled && Time.time - _askedAt < longestWait;
        }

        private void Awake()
        {
            _view = GetComponent<ZNetView>();

            // The piece in the player's hand has no data.
            if (_view == null || _view.GetZDO() == null)
            {
                enabled = false;
                return;
            }

            _view.Register<Vector3, Quaternion>(MoveMessage, OnMoved);
            _doors = new DoorKeeper(this);
            _absence = new Absence(this);
            MerchantPlanner = new MerchantPlanner(this);
            GetComponent<WearNTear>().m_onDestroyed += OnTableDestroyed;
            Cities.Add(this);
            InvokeRepeating(nameof(Check), SecondsBeforeFirstCheck, SecondsBetweenChecks);
        }

        private void OnDestroy()
        {
            Cities.Remove(this);
            MerchantStand.Remove(this);
        }

        private void FixedUpdate()
        {
            if (IsReady && IsOwner)
            {
                _doors.Update(Time.fixedDeltaTime);
            }
        }

        private void Read()
        {
            byte[] saved = _view.GetZDO().GetByteArray(CityKey);
            _readRevision = _view.GetZDO().DataRevision;
            if (saved == null)
            {
                _record = new CityRecord { Area = FirstArea };
                return;
            }

            try
            {
                _record = CityRecord.Read(saved);
            }
            catch (Exception exception)
            {
                // An empty city must never be saved over one that could not be read.
                _isUnreadable = true;
                _record = new CityRecord();
                SettlersPlugin.Log.LogError($"The town could not be read and is left as it is: {exception}");
            }
        }

        private void Check()
        {
            if (!IsReady || IsWaitingForTown())
            {
                return;
            }

            // All computers need the doors, because monsters can belong to any of them.
            CityRecord record = Record;
            if (_isUnreadable)
            {
                return;
            }

            Objects.Refresh(record.Area);
            Companions.ForgetGone(this);
            MerchantStand.Check(this);
            GetComponent<Piece>().m_canBeRemoved = record.Settlers.Count == 0;
            if (IsOwner && ZNetScene.instance.IsAreaReady(transform.position))
            {
                Cities.Remember(ObjectId.GetOrMake(this), _view.GetZDO().m_uid);
                DefensiveMeasures.ShareLevelsOf(this);
                if (record.IsLeaving)
                {
                    if (!TownMove.TryFinish(this))
                    {
                        CheckBodies();
                    }

                    return;
                }

                ForgetOldBodies();
                FinishTrips();
                CheckBodies();
                _absence.Update();
                MerchantSchedule.Update(this, MerchantPlanner);
            }
        }

        private void ForgetOldBodies()
        {
            List<SettlerRecord> gone = Record.Settlers.Where(settler => settler.HasFallenBody && SettlerFate.SecondsToRevive(settler) <= 0d).ToList();
            if (gone.Count > 0)
            {
                gone.ForEach(settler => settler.HasFallenBody = false);
                gone.ForEach(settler => settler.Carried.Clear());
                Save();
            }
        }

        /// <summary>Settlers come back where they left, with what they found.</summary>
        private void FinishTrips()
        {
            foreach (SettlerRecord settler in Record.Settlers.Where(Trips.IsOver).ToList())
            {
                Trips.Finish(this, settler);
                Save();
                SettlerBody.Create(ObjectId.Of(this), settler, settler.TripPlace);
            }
        }

        /// <summary>Makes the bodies that are missing, and removes those that should not be there.</summary>
        private void CheckBodies()
        {
            long tableId = ObjectId.GetOrMake(this);
            List<SettlerBody> bodies = SettlerBody.All.Where(body => body.TableId == tableId).ToList();
            foreach (SettlerBody body in bodies.Where(body => !IsOutWithPlayer(body.SettlerId)))
            {
                SettlerRecord settler = Record.Find(body.SettlerId);
                bool isFirst = bodies.First(other => other.SettlerId == body.SettlerId) == body;
                body.TakeOver();
                bool isNeeded = settler != null && !settler.IsAway && !settler.IsPacked && (settler.IsAlive ? !body.IsFallen : settler.HasFallenBody);
                if (!isNeeded || !isFirst)
                {
                    body.Leave();
                }
                else
                {
                    body.Follow(settler);
                }
            }

            foreach (SettlerRecord settler in Record.Settlers.Where(settler => ShouldHaveBody(settler) && bodies.All(body => body.SettlerId != settler.Id)).ToList())
            {
                SettlerBody.Create(tableId, settler, SettlerBody.FirstPlaceOf(this, settler));
            }
        }

        /// <summary>The player's own computer looks after those thralls.</summary>
        private bool IsOutWithPlayer(long settlerId)
        {
            SettlerRecord settler = Record.Find(settlerId);
            return settler != null && Companions.IsOut(settler);
        }

        /// <summary>A thrall can die so far away that the place is not loaded.</summary>
        private static bool ShouldHaveBody(SettlerRecord settler)
        {
            return !settler.IsAway && !settler.IsPacked && !Companions.IsOut(settler) && (settler.IsAlive || (settler.HasFallenBody && ZoneSystem.instance.IsZoneLoaded(settler.DeathPlace)));
        }

        private void OnMoved(long sender, Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            if (_view.IsOwner())
            {
                _view.GetZDO().SetPosition(position);
                _view.GetZDO().SetRotation(rotation);
            }
        }

        private void OnTableDestroyed()
        {
            if (IsReady && IsOwner && !_isPacked)
            {
                Record.Settlers.ForEach(DropBelongings);
            }
        }

        private void DropBelongings(SettlerRecord settler)
        {
            Vector3 place = transform.position + Vector3.up + transform.forward;
            foreach (ItemDrop.ItemData item in GearBox.ItemsOf(settler).Concat(ToolBox.ItemsOf(settler)))
            {
                ItemDrop.DropItem(item.Clone(), item.m_stack, place, Quaternion.identity);
            }

            Goods.Drop(settler.Carried, place);
        }
    }
}
