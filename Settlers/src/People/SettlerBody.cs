using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.Raids;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// A settler that walks around. It is not saved with the world: the commander table makes it again from the
    /// <see cref="SettlerRecord"/>. A dead settler stays on the ground for some minutes, so that a player can revive them.
    /// </summary>
    internal sealed class SettlerBody : Humanoid, Interactable
    {
        private const string LyingAnimation = "attach_bed";
        private const string WakeUpAnimation = "wakeup";
        private const string DrawAnimation = "drawpercent";
        private const float SecondsOfClaim = 1f;
        private const string WalkAnimation = "forward_speed";
        private const string PoseNumber = "statef";
        private const string PoseKind = "statei";
        private const string BoltKind = "$ammo_bolts";

        /// <summary>Settlers never block, so a shield gives some armour in its place.</summary>
        private const float ShieldArmorShare = 0.3f;
        private const float NameUpdateSeconds = 1f;

        /// <summary>The share of the full health after being revived on the spot.</summary>
        private const float HealthAfterRevival = 0.5f;

        private const string KneelAnimation = "emote_kneel";
        private const string EndOfPose = "emote_stop";

        private static readonly int s_settlerKey = "ryfylki.settlers.settler".GetStableHashCode();
        private static readonly int s_tableKey = "ryfylki.settlers.table".GetStableHashCode();
        private static readonly int s_nameKey = "ryfylki.settlers.name".GetStableHashCode();
        private static readonly int s_statusKey = "ryfylki.settlers.status".GetStableHashCode();
        private static readonly int s_fallenKey = "ryfylki.settlers.fallen".GetStableHashCode();
        private static readonly int s_damageKey = "ryfylki.settlers.damage".GetStableHashCode();
        private static readonly int s_signKey = "ryfylki.settlers.sign".GetStableHashCode();

        private readonly HashSet<Component> _passable = new HashSet<Component>();
        private SettlerRecord _settler;

        /// <summary>How much of the armour helps, from research.</summary>
        private float _armourShare = WorkMath.ArmourShare(0);
        private Character _shotTarget;
        private byte[] _wornGear;
        private bool _isDressed;
        private ItemDrop.ItemData _tool;
        private Transform _restPlace;
        private Ship _boat;
        private string _restAnimation;
        private Component _furniture;
        private Vector3 _placeBeforeRest;
        private SettlerBody _talkPartner;
        private float _talkTime;
        private bool _isKneeling;
        private Vector3 _claimedPlace;
        private float _claimedAt = float.NegativeInfinity;
        private Vector3 _glideStart;
        private Vector3 _glideEnd;
        private float _glideHeight;
        private float _glideBegan;
        private float _glideSeconds;

        public static List<SettlerBody> All { get; } = new List<SettlerBody>();

        /// <summary>In a bed or on a chair.</summary>
        public bool IsResting => _restPlace != null;

        public bool IsAsleep => IsResting && _restAnimation == LyingAnimation;

        /// <summary>Dead, but not yet gone.</summary>
        public bool IsFallen => m_nview.IsValid() && m_nview.GetZDO().GetBool(s_fallenKey);

        public bool IsHeldInPlace => IsResting || IsFallen || IsGliding;

        /// <summary>On a ladder, or stepping up on something.</summary>
        public bool IsGliding => _glideSeconds > 0f;

        /// <summary>The tree or crop this settler is working on, so that others choose another one.</summary>
        public Component Goal { get; set; }

        /// <summary>For the damage, in addition to the setting for all settlers. Shared, because the computer that moves the monster needs it.</summary>
        public float DamageFactor
        {
            get => m_nview.IsValid() ? m_nview.GetZDO().GetFloat(s_damageKey, 1f) : 1f;
            private set
            {
                if (!Mathf.Approximately(DamageFactor, value))
                {
                    m_nview.GetZDO().Set(s_damageKey, value);
                }
            }
        }

        public bool HasWeapon => _settler != null && GearBox.ItemAt(_settler, GearPlace.Weapon) != null;

        public long SettlerId => m_nview.IsValid() ? m_nview.GetZDO().GetLong(s_settlerKey) : 0L;

        public long TableId => m_nview.IsValid() ? m_nview.GetZDO().GetLong(s_tableKey) : 0L;

        /// <summary>What the settler is doing, for everybody to read.</summary>
        public string Status
        {
            get => m_nview.IsValid() ? m_nview.GetZDO().GetString(s_statusKey) : string.Empty;
            set
            {
                if (Status != value)
                {
                    m_nview.GetZDO().Set(s_statusKey, value);
                }
            }
        }

        /// <summary>What the settler holds up during a strike, for everybody to see.</summary>
        public StrikeReason Sign
        {
            get => m_nview.IsValid() ? (StrikeReason)m_nview.GetZDO().GetInt(s_signKey) : StrikeReason.None;
            private set
            {
                if (Sign != value)
                {
                    m_nview.GetZDO().Set(s_signKey, (int)value);
                }
            }
        }

        public static SettlerBody Of(long settlerId) => All.Find(body => body.SettlerId == settlerId);

        public static SettlerBody Create(long tableId, SettlerRecord settler, Vector3 place)
        {
            GameObject made = Instantiate(ZNetScene.instance.GetPrefab(SettlerPrefab.Name), place + Vector3.up * 0.5f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            SettlerBody body = made.GetComponent<SettlerBody>();
            ZDO data = body.m_nview.GetZDO();
            data.Set(s_settlerKey, settler.Id);
            data.Set(s_tableKey, tableId);
            body.Follow(settler);
            body.SetHealth(body.GetMaxHealth());
            if (!settler.IsAlive)
            {
                body.Fall();
            }

            return body;
        }

        /// <summary>The opposite of dying, on the same spot.</summary>
        public void Rise()
        {
            TakeOver();
            GameAccess.IsDead(this) = false;
            m_nview.GetZDO().Set(s_fallenKey, false);
            m_zanim.SetBool(LyingAnimation, false);
            SetHealth(GetMaxHealth() * HealthAfterRevival);
        }

        public void TakeOver()
        {
            if (!m_nview.IsOwner())
            {
                m_nview.ClaimOwnership();
            }
        }

        public void Leave() => ZNetScene.instance.Destroy(gameObject);

        /// <summary>Makes the body look like the record.</summary>
        public void Follow(SettlerRecord settler)
        {
            _settler = settler;
            ITown town = Cities.FindTown(TableId);
            _armourShare = WorkMath.ArmourShare(town?.Record.ArmourLevel ?? 0);
            DamageFactor = (town == null ? 1f : Research.DamageOf(town)) * (settler.Job == SettlerJob.Thrall ? SettlersPlugin.Options.ThrallDamage.Value : 1f);
            m_name = settler.Name;
            m_nview.GetZDO().Set(s_nameKey, settler.Name);
            m_visEquipment.SetModel(settler.IsFemale ? 1 : 0);
            m_visEquipment.SetSkinColor(settler.SkinColor);
            m_visEquipment.SetHairColor(settler.HairColor);
            if (!_isDressed || !AreEqual(_wornGear, settler.Gear))
            {
                Dress();
                SetupVisEquipment(m_visEquipment, false);
            }

            UpdateMaxHealth();
            UpdateSpeed();
        }

        /// <summary>Holds a copy of a tool, or nothing. Weapons come back when the tool is put away.</summary>
        public void HoldTool(ItemDrop.ItemData tool)
        {
            if (_tool?.m_dropPrefab == tool?.m_dropPrefab)
            {
                return;
            }

            if (_tool != null)
            {
                UnequipItem(_tool, false);
                GetInventory().RemoveItem(_tool);
            }

            _tool = tool?.Clone();
            if (_tool != null)
            {
                _tool.m_stack = 1;
                _tool.m_equipped = false;
                GetInventory().AddItem(_tool);
                EquipItem(_tool, false);
            }
            else
            {
                EquipGear();
            }
        }

        /// <summary>With the weapons on the back. Call this again and again during the strike.</summary>
        public void HoldSign(StrikeReason reason)
        {
            HoldTool(null);

            // A player can give new gear at any time, which comes into the hands first.
            if (LeftItem != null || RightItem != null)
            {
                HideHandItems(false, false);
            }

            Sign = reason;
            PoseArms(ItemDrop.ItemData.AnimationState.Torch);
        }

        public void PutSignDown()
        {
            if (Sign != StrikeReason.None)
            {
                Sign = StrikeReason.None;
                PoseArms(ItemDrop.ItemData.AnimationState.Unarmed);
                EquipGear();
            }
        }

        /// <summary>The arms draw the string of a bow back. Crossbows have no such movement.</summary>
        public void ShowDrawing(bool isDrawing)
        {
            string state = GetCurrentWeapon()?.m_shared.m_attack.m_drawAnimationState;
            if (!string.IsNullOrEmpty(state))
            {
                m_zanim.SetBool(state, isDrawing);
                m_zanim.SetFloat(DrawAnimation, isDrawing ? 1f : 0f);
            }
        }

        /// <summary>With the bow in the hands, fully drawn.</summary>
        public bool TryShootAt(Character target)
        {
            const float longEnough = 1000f;
            FillQuiver(GetCurrentWeapon());
            _shotTarget = target;
            m_attackDrawTime = longEnough;
            bool isShooting = StartAttack(target, false);
            m_attackDrawTime = 0f;
            return isShooting;
        }

        /// <summary>Also called by the game when the arrow leaves the bow, a moment after the attack started.</summary>
        public override Vector3 GetAimDir(Vector3 fromPoint)
        {
            ItemDrop.ItemData bow = GetCurrentWeapon();
            Attack attack = bow?.m_shared.m_attack;
            if (_shotTarget == null || attack == null || attack.m_attackType != Attack.AttackType.Projectile)
            {
                return base.GetAimDir(fromPoint);
            }

            // The game adds the speed of the arrow to that of the bow.
            const float gravityOfArrows = 5f;
            float speed = attack.m_projectileVel + ArrowFor(bow).GetComponent<ItemDrop>().m_itemData.m_shared.m_attack.m_projectileVel;
            Vector3 middle = _shotTarget.GetCenterPoint();
            float seconds = Vector3.Distance(fromPoint, middle) / Mathf.Max(1f, speed);
            return Aim.Direction(fromPoint, middle + _shotTarget.GetVelocity() * seconds, speed, gravityOfArrows);
        }

        /// <summary>Crossbows. The time to reload is part of the pause between two shots.</summary>
        public override bool IsWeaponLoaded() => true;

        /// <summary>Call this again and again during the talk.</summary>
        public void TalkTo(SettlerBody other)
        {
            _talkPartner = other;
            _talkTime = Time.time;
        }

        public bool IsTalkingTo(SettlerBody other)
        {
            const float secondsToRemember = 1f;
            return _talkPartner == other && Time.time - _talkTime < secondsToRemember;
        }

        public void PlayAnimation(string trigger) => m_zanim.SetTrigger(trigger);

        /// <summary>Stays on the knees until <see cref="StandUp"/>.</summary>
        public void Kneel()
        {
            _isKneeling = true;
            PlayAnimation(KneelAnimation);
        }

        public void StandUp()
        {
            if (_isKneeling)
            {
                _isKneeling = false;
                PlayAnimation(EndOfPose);
            }
        }

        public void LieDown(Bed bed) => Rest(bed, bed.m_spawnPoint, LyingAnimation);

        public void SitDown(Chair chair) => Rest(chair, chair.m_attachPoint, chair.m_attachAnimation);

        /// <summary>Moves with the boat until <see cref="GetUp"/>.</summary>
        public void SitInBoat(Chair seat, Ship boat)
        {
            if (!IsResting)
            {
                SitDown(seat);
                _boat = boat;

                // Otherwise the settler pushes the boat around.
                SetCollision(boat, false);
            }
        }

        public bool IsSittingOn(Chair chair) => IsResting && _furniture == chair;

        /// <summary>From a bed or a chair.</summary>
        public void GetUp()
        {
            if (ReferenceEquals(_restPlace, null))
            {
                return;
            }

            m_zanim.SetBool(_restAnimation, false);
            SetCollision(_furniture, true);
            Component furniture = _furniture;
            bool isInBoat = !ReferenceEquals(_boat, null);
            Vector3 place = isInBoat ? FindPlaceOnDeck() : FindPlaceBeside(furniture);
            SetCollision(_boat, true);
            _restPlace = null;
            _furniture = null;
            _boat = null;
            PutAt(place);
        }

        /// <summary>As the game does it for players. The shore can be far away by now, and the boat can be gone.</summary>
        private Vector3 FindPlaceOnDeck() => _furniture is Chair seat && seat != null && _restPlace != null ? _restPlace.TransformPoint(seat.m_detachOffset) : transform.position;

        /// <summary>Where the settler came from, unless that is on top of the bed or between other things.</summary>
        private Vector3 FindPlaceBeside(Component furniture)
        {
            bool canStand = furniture == null || (FreePlace.IsFree(_placeBeforeRest, furniture) && FreePlace.HasExit(_placeBeforeRest));
            return !canStand && FreePlace.TryFind(furniture.transform.position, furniture, out Vector3 place) ? place : _placeBeforeRest;
        }

        /// <summary>Whether the settler only stands around, or steps aside to do so.</summary>
        public bool HasClaim => Time.time - _claimedAt < SecondsOfClaim;

        /// <summary>Nobody else shall choose this place to stand around. Must be repeated.</summary>
        public void ClaimPlace(Vector3 place)
        {
            _claimedPlace = place;
            _claimedAt = Time.time;
        }

        public bool IsClaiming(Vector3 place, float distance) => HasClaim && Vector3.Distance(_claimedPlace, place) < distance;

        /// <summary>Moves straight to a place near by, where walking and jumping would not end exactly.</summary>
        /// <param name="height">How far the way bends upwards in the middle, in metres. 0 for a ladder.</param>
        /// <param name="speed">In metres each second.</param>
        public void Glide(Vector3 place, float height, float speed)
        {
            const float shortest = 0.1f;
            _glideStart = transform.position;
            _glideEnd = place;
            _glideHeight = height;
            _glideBegan = Time.time;
            _glideSeconds = Mathf.Max(shortest, Vector3.Distance(_glideStart, _glideEnd) / speed);
        }

        private void MoveOnGlide()
        {
            const float stepsOfWalking = 1.5f;
            float share = Mathf.Clamp01((Time.time - _glideBegan) / _glideSeconds);
            Vector3 way = _glideEnd - _glideStart;
            way.y = 0f;
            Vector3 place = Vector3.Lerp(_glideStart, _glideEnd, share) + Vector3.up * _glideHeight * 4f * share * (1f - share);
            if (way.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(way);
                SetLookDir(way.normalized);
            }

            bool isThere = share >= 1f;
            m_zanim.SetFloat(WalkAnimation, isThere ? 0f : stepsOfWalking);
            _glideSeconds = isThere ? 0f : _glideSeconds;
            PutAt(place);
        }

        /// <summary>Called instead of the normal movement while the settler rests or lies on the ground.</summary>
        public void StayInPlace()
        {
            m_body.angularVelocity = Vector3.zero;
            if (IsGliding && !IsFallen)
            {
                MoveOnGlide();
                return;
            }

            if (!IsResting)
            {
                // Somebody who dies in the air still has to fall down.
                m_body.useGravity = true;
                m_body.linearVelocity = new Vector3(0f, Mathf.Min(0f, m_body.linearVelocity.y), 0f);
                return;
            }

            transform.SetPositionAndRotation(_restPlace.position, _restPlace.rotation);
            m_body.position = _restPlace.position;
            Rigidbody carrier = _boat == null ? null : _boat.GetComponent<Rigidbody>();
            m_body.linearVelocity = carrier == null ? Vector3.zero : carrier.GetPointVelocity(_restPlace.position);
        }

        /// <summary>
        /// An open door can swing into a settler, so they do not collide with doors at all. Neither with torches, which often stand
        /// close to a door.
        /// </summary>
        public void WalkThrough(Component piece)
        {
            if (_passable.Add(piece))
            {
                foreach (Collider part in piece.GetComponentsInChildren<Collider>(true))
                {
                    Physics.IgnoreCollision(m_collider, part, true);
                }
            }
        }

        public void PutAt(Vector3 place)
        {
            transform.position = place;
            m_body.position = place;
            m_body.linearVelocity = Vector3.zero;
        }

        public override bool IsAttached() => IsResting || base.IsAttached();

        public override float GetBodyArmor()
        {
            float worn = new[] { m_helmetItem, m_chestItem, m_legItem, m_shoulderItem }.Where(item => item != null).Sum(item => item.GetArmor());
            bool hasShield = m_leftItem != null && m_leftItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield;
            return (worn + (hasShield ? m_leftItem.GetBaseBlockPower() * ShieldArmorShare : 0f)) * _armourShare;
        }

        /// <summary>Also true on the computers of other players, who only see the body lying there.</summary>
        public override bool IsDead() => base.IsDead() || IsFallen;

        public override string GetHoverText()
        {
            string text = IsFallen
                ? $"{m_name}\n<color=red>Dead</color>, {Revival.TimeLeftText(this)}\n[<color=yellow><b>$KEY_Use</b></color>] Hold to revive"
                : $"{m_name}\n<size=80%>{Status}</size>\n[<color=yellow><b>$KEY_Use</b></color>] Gear and orders";
            return Localization.instance.Localize(text);
        }

        public override string GetHoverName() => m_name;

        /// <param name="hold">False for the first moment that the key is down, and true after that.</param>
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            ITown town = Cities.FindTown(TableId);
            if (user != Player.m_localPlayer || town == null)
            {
                return false;
            }

            if (IsFallen)
            {
                Revival.HoldKey(this, !hold);
                return !hold;
            }

            if (!hold && PrivateArea.CheckAccess(transform.position))
            {
                CityWindow.OpenGear(town, SettlerId);
            }

            return false;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        /// <summary>The normal version removes the body.</summary>
        public override void OnDeath()
        {
            if (!m_nview.IsValid() || !m_nview.IsOwner())
            {
                return;
            }

            ITown town = Cities.FindTown(TableId);
            if (town == null)
            {
                Leave();
                return;
            }

            SettlerFate.RecordDeath(town, SettlerId, transform.position);
            Fall();
        }

        protected override void Awake()
        {
            base.Awake();
            All.Add(this);

            // The player's model starts lying down, as after waking up.
            GetComponentInChildren<Animator>().SetBool(WakeUpAnimation, false);
            InvokeRepeating(nameof(ReadName), 0f, NameUpdateSeconds);
            InvokeRepeating(nameof(IgnoreOthers), 0f, NameUpdateSeconds);
            InvokeRepeating(nameof(LeaveWhenTooLate), NameUpdateSeconds, NameUpdateSeconds);
        }

        /// <summary>The normal version gives monsters their weapons.</summary>
        protected override void Start()
        {
        }

        protected override void OnDestroy()
        {
            All.Remove(this);
            base.OnDestroy();
        }

        protected override void SetupVisEquipment(VisEquipment visEq, bool isRagdoll)
        {
            base.SetupVisEquipment(visEq, isRagdoll);
            if (_settler != null)
            {
                visEq.SetHairItem(HashOf(_settler.Hair));
                visEq.SetBeardItem(HashOf(_settler.Beard));
            }
        }

        /// <summary>For a settler that was not in the world before.</summary>
        public static Vector3 FirstPlaceOf(CommanderTable table, SettlerRecord settler)
        {
            if (!settler.IsAlive)
            {
                return settler.DeathPlace;
            }

            Bed bed = table.Objects.FindBed(settler.BedId);
            return bed != null ? bed.m_spawnPoint.position : PlaceBeside(table);
        }

        /// <summary>On free floor in the same room, as the table can stand against a wall. In the worst case on the table, from where everybody climbs down.</summary>
        private static Vector3 PlaceBeside(CommanderTable table)
        {
            Vector3 middle = table.transform.position;
            Vector3? room = ElbowRoom.FindRoom(null, middle);
            if (room.HasValue)
            {
                return room.Value;
            }

            return FreePlace.TryFind(middle, table, out Vector3 place) ? place : middle + Vector3.up;
        }

        private static int HashOf(string prefabName) => string.IsNullOrEmpty(prefabName) ? 0 : prefabName.GetStableHashCode();

        private static bool AreEqual(byte[] first, byte[] second) => first == null || second == null ? first == second : first.SequenceEqual(second);

        private void Fall()
        {
            GetUp();
            _glideSeconds = 0f;
            Goal = null;
            Sign = StrikeReason.None;
            m_nview.GetZDO().Set(s_fallenKey, true);
            SetHealth(0f);
            m_zanim.SetBool(LyingAnimation, true);
            Status = "Dead";
        }

        private void Rest(Component furniture, Transform place, string animation)
        {
            if (!IsResting)
            {
                _placeBeforeRest = transform.position;
                _restPlace = place;
                _restAnimation = animation;
                _furniture = furniture;
                SetCollision(furniture, false);
                m_zanim.SetBool(animation, true);
            }
        }

        private void ReadName()
        {
            if (m_nview.IsValid())
            {
                m_name = m_nview.GetZDO().GetString(s_nameKey, "Settler");
            }
        }

        /// <summary>The table does this for those who died near the town.</summary>
        private void LeaveWhenTooLate()
        {
            bool isFar = IsFallen && m_nview.IsOwner() && Cities.Find(TableId) == null;
            SettlerRecord settler = isFar ? Cities.FindTown(TableId)?.Record.Find(SettlerId) : null;
            if (isFar && (settler == null || SettlerFate.SecondsToRevive(settler) <= 0d))
            {
                Leave();
            }
        }

        private static bool IsFighter(SettlerRecord settler) => settler.Job == SettlerJob.Guard || settler.Job == SettlerJob.Thrall;

        private void Dress()
        {
            _isDressed = true;
            _wornGear = _settler.Gear;
            _tool = null;

            // Otherwise a weapon that was taken away stays on the back during a strike.
            ShowHandItems(false, false);
            UnequipAllItems();
            GetInventory().RemoveAll();
            GearBox.ItemsOf(_settler).ToList().ForEach(item => GetInventory().AddItem(item.Clone()));
            EquipGear();
        }

        /// <summary>The game only does this for things that are held.</summary>
        private void PoseArms(ItemDrop.ItemData.AnimationState state)
        {
            m_zanim.SetFloat(PoseNumber, (float)state);
            m_zanim.SetInt(PoseKind, (int)state);
        }

        private void EquipGear()
        {
            foreach (ItemDrop.ItemData item in GetInventory().GetAllItems().ToList())
            {
                item.m_equipped = false;
                EquipItem(item, false);
            }
        }

        /// <summary>Settlers need no arrows of the player. The simplest ones are added here and are never saved.</summary>
        private void FillQuiver(ItemDrop.ItemData bow)
        {
            const int arrows = 20;
            if (GetInventory().GetAmmoItem(bow.m_shared.m_ammoType) == null)
            {
                GetInventory().AddItem(ArrowFor(bow), arrows);
            }
        }

        private static GameObject ArrowFor(ItemDrop.ItemData bow) => ObjectDB.instance.GetItemPrefab(bow.m_shared.m_ammoType == BoltKind ? "BoltBone" : "ArrowWood");

        private void UpdateMaxHealth()
        {
            SettlerOptions options = SettlersPlugin.Options;
            float forFighters = IsFighter(_settler) ? options.GuardHealth.Value : 0f;
            float wanted = Mathf.Round(options.Health.Value + forFighters + CallToArms.MoreHealthOf(this));
            if (!Mathf.Approximately(wanted, GetMaxHealth()))
            {
                float healthShare = GetHealthPercentage();
                SetMaxHealth(wanted);
                SetHealth(wanted * healthShare);
            }
        }

        /// <summary>Thralls are faster than others, so they can keep up with a player.</summary>
        private void UpdateSpeed()
        {
            const float ofThralls = 1.25f;
            SettlerBody normal = ZNetScene.instance.GetPrefab(SettlerPrefab.Name).GetComponent<SettlerBody>();
            float factor = _settler.Job == SettlerJob.Thrall ? ofThralls : 1f;
            m_speed = normal.m_speed * factor;
            m_runSpeed = normal.m_runSpeed * factor;
        }

        private void OnCollisionEnter(Collision collision) => Avoidance.IgnoreAfterTouch(this, collision.collider);

        private void IgnoreOthers() => Avoidance.IgnoreOthers(this);

        private void SetCollision(Component furniture, bool isSolid)
        {
            if (furniture != null)
            {
                furniture.GetComponentsInChildren<Collider>().ToList().ForEach(part => Physics.IgnoreCollision(m_collider, part, !isSolid));
            }
        }
    }
}
