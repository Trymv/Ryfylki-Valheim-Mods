using System.Collections.Generic;
using System.Linq;
using MagicaCloth2;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>
    /// Shows what an armour stand holds: weapons in the hands or on the back, wooden arms, and the pose. Every PC does this for itself
    /// from the saved data of the stand.
    /// </summary>
    internal sealed class StandLook : MonoBehaviour
    {
        private const float SettleStep = 0.2f;
        private const int SettleSteps = 10;
        private const float BowedHead = 18f;

        /// <summary>The game needs a moment to change to one of its own poses, and to make a new cape.</summary>
        private const float SecondsBeforeCapeFalls = 0.6f;
        private static readonly int s_onBackKey = "RyfylkiWeaponsOnBack".GetStableHashCode();

        private ArmorStand _stand;
        private RuntimeAnimatorController _standAnimations;
        private StandArms _arms;
        private StandHands _hands;
        private bool _hasTriedArms;
        private bool _hasArms;
        private bool _isStarted;
        private AnimatorCullingMode _standCulling;
        private string _shownStance;

        /// <summary>Null for a stand that this mod leaves alone.</summary>
        public StandStorage Storage { get; private set; }

        public int Pose { get; private set; }

        public bool HasBody { get; private set; }

        /// <summary>Where it cannot be chosen it is as in the game: in the hands of a body, and on the back of the simple stand.</summary>
        public bool IsOnBack => CanChooseCarrying ? (Data?.GetInt(s_onBackKey) ?? 1) != 0 : !HasBody;

        public bool CanChooseCarrying => (HasBody || Pose != StandPose.Default) && QualityOfLifePlugin.Options.StandWindow.Value;

        /// <summary>Both hands are on the handle, so a shield goes on the back.</summary>
        private bool IsOffHandOnBack => IsOnBack || (Pose == StandPose.Planted && Storage.HashIn(PlaceKind.MainHand) != 0);

        private ZDO Data
        {
            get
            {
                ZNetView view = GameAccess.ViewOfStand(_stand);
                return view != null && view.IsValid() ? view.GetZDO() : null;
            }
        }

        public static StandLook Of(ArmorStand stand)
        {
            StandLook look = stand.GetComponent<StandLook>();
            if (look == null)
            {
                look = stand.gameObject.AddComponent<StandLook>();
                look._stand = stand;
                look.HasBody = StandStorage.HasBody(stand);
                look.Storage = StandStorage.Of(stand);
                look._standAnimations = stand.m_poseAnimator.runtimeAnimatorController;
                look._standCulling = stand.m_poseAnimator.cullingMode;
            }

            return look;
        }

        public void ChooseOnBack(bool isOnBack)
        {
            Data.Set(s_onBackKey, isOnBack ? 1 : 0);
            Refresh();
        }

        public void ChoosePose(int number) => GameAccess.ViewOfStand(_stand).InvokeRPC(ZNetView.Everybody, "RPC_SetPose", number);

        /// <summary>The game sets its own poses on the animator, so its animations have to be there first.</summary>
        public void BeforePose()
        {
            Animator animator = _stand.m_poseAnimator;
            if (animator.runtimeAnimatorController != _standAnimations)
            {
                animator.runtimeAnimatorController = _standAnimations;
            }

            _hands?.ResetGrips();
            animator.enabled = true;
            animator.cullingMode = _standCulling;
            animator.speed = 1f;
            _shownStance = null;
        }

        public void AfterPose(int number)
        {
            Pose = number;
            if (_isStarted)
            {
                Refresh();
                LetCapeFallSoon();
            }
        }

        /// <summary>
        /// A cape is simulated cloth. When the body jumps to another pose, the cape is pulled through it and stays on the wrong side.
        /// </summary>
        public void LetCapeFallSoon()
        {
            CancelInvoke(nameof(LetCapeFall));
            Invoke(nameof(LetCapeFall), SecondsBeforeCapeFalls);
        }

        public void Refresh()
        {
            if (Data == null || Storage == null)
            {
                return;
            }

            bool isOnBack = IsOnBack;
            if (Data.IsOwner())
            {
                SaveLook(isOnBack);
            }

            bool hadArms = _hasArms;
            _hasArms = !HasBody && CanChooseCarrying && (Storage.HashIn(PlaceKind.Chest) != 0 || (!isOnBack && (Storage.HashIn(PlaceKind.MainHand) != 0 || Storage.HashIn(PlaceKind.OffHand) != 0)));
            if (_hasArms && !_hasTriedArms)
            {
                _hasTriedArms = true;
                _arms = StandArms.Make(_stand);
            }

            _arms?.Show(_hasArms);
            if (hadArms != _hasArms)
            {
                GameAccess.UpdateStandSupports(_stand);
            }

            ShowStance();
        }

        /// <summary>The game shows straight wooden arms inside some chest pieces. Two pairs would look odd.</summary>
        public void HideStiffArms()
        {
            if (_hasArms)
            {
                foreach (GameObject support in _stand.m_supports.SelectMany(support => support.m_supports))
                {
                    support.SetActive(false);
                }
            }
        }

        /// <summary>The body of the stand reads these values on every PC.</summary>
        private void SaveLook(bool isOnBack)
        {
            int main = Storage.HashIn(PlaceKind.MainHand);
            int off = Storage.HashIn(PlaceKind.OffHand);
            int belt = Storage.HashIn(PlaceKind.Belt);
            int trinket = Storage.HashIn(PlaceKind.Trinket);

            // Without this mod, the male and female stand can have a weapon and a shield there.
            int extraWeapon = IsWeapon(belt) ? belt : 0;
            int extraShield = IsWeapon(trinket) ? trinket : 0;
            bool isMainLeft = StandPlace.IsHeldLeft(SharedItem(main));
            bool isOffOnBack = IsOffHandOnBack;
            bool isBackOff = isOffOnBack && off != 0;
            PlaceKind leftPlace = isMainLeft ? PlaceKind.MainHand : PlaceKind.OffHand;
            Dictionary<int, int> look = new Dictionary<int, int>
            {
                { ZDOVars.s_rightItem, isOnBack || isMainLeft ? 0 : main },
                { ZDOVars.s_leftItem, (isMainLeft ? isOnBack : isOffOnBack) ? 0 : Storage.HashIn(leftPlace) },
                { ZDOVars.s_leftItemVariant, Storage.VariantIn(leftPlace) },
                { ZDOVars.s_rightBackItem, isOnBack && main != 0 ? main : extraWeapon },
                { ZDOVars.s_leftBackItem, isBackOff ? off : extraShield },
                { ZDOVars.s_leftBackItemVariant, Storage.VariantIn(isBackOff ? PlaceKind.OffHand : PlaceKind.Trinket) },
                { ZDOVars.s_trinketItem, extraShield != 0 ? 0 : trinket },
                { ZDOVars.s_utilityItem, Storage.HashIn(PlaceKind.Utility) != 0 ? Storage.HashIn(PlaceKind.Utility) : extraWeapon != 0 ? 0 : belt }
            };
            foreach (KeyValuePair<int, int> value in look.Where(value => Data.GetInt(value.Key) != value.Value))
            {
                Data.Set(value.Key, value.Value);
            }
        }

        /// <summary>The animator cannot be used before this, while the stand is still being made.</summary>
        private void Start()
        {
            _isStarted = true;
            Refresh();
            LetCapeFallSoon();
        }

        private void LetCapeFall()
        {
            foreach (MagicaCloth cloth in GetComponentsInChildren<MagicaCloth>())
            {
                cloth.ResetCloth();
            }
        }

        private static bool IsWeapon(int hash)
        {
            ItemDrop.ItemData item = SharedItem(hash);
            return item != null && StandPlace.For(item)?.IsHand == true;
        }

        private void ShowStance()
        {
            if (!_isStarted || !StandPose.IsOwn(Pose) || Storage == null)
            {
                return;
            }

            ItemDrop.ItemData main = IsOnBack ? null : SharedItem(Storage.HashIn(PlaceKind.MainHand));
            ItemDrop.ItemData off = IsOffHandOnBack ? null : SharedItem(Storage.HashIn(PlaceKind.OffHand));
            string stance = $"{Pose} {main?.m_shared.m_name} {off?.m_shared.m_name}";
            if (stance == _shownStance)
            {
                return;
            }

            _shownStance = stance;
            LetCapeFallSoon();
            _hands?.ResetGrips();
            Animator animator = _stand.m_poseAnimator;
            animator.enabled = true;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            switch (Pose)
            {
                case StandPose.Ready:
                    PlayerStance.Hold(animator, main, off, false);
                    break;
                case StandPose.Guard:
                    PlayerStance.Hold(animator, main, off, true);
                    break;
                case StandPose.Kick:
                    PlayerStance.Kick(animator);
                    break;
                default:
                    HoldInHands(animator, main);
                    break;
            }

            // It would move the arms and the head back in the next frame.
            animator.enabled = false;
            StandHead.LookAhead(_stand, Pose == StandPose.Planted ? BowedHead : 0f);
        }

        private void HoldInHands(Animator animator, ItemDrop.ItemData main)
        {
            animator.runtimeAnimatorController = null;
            animator.runtimeAnimatorController = _standAnimations;
            animator.speed = 1f;
            animator.SetInteger("Pose", StandPose.Upright);
            for (int i = 0; i < SettleSteps; i++)
            {
                animator.Update(SettleStep);
            }

            if (main == null)
            {
                return;
            }

            if (_hands == null)
            {
                _hands = new StandHands(_stand);
            }

            if (Pose == StandPose.Planted)
            {
                _hands.PlantInFront(main);
            }
            else
            {
                _hands.HoldUpright(main);
            }
        }

        private static ItemDrop.ItemData SharedItem(int hash)
        {
            GameObject prefab = hash == 0 ? null : ObjectDB.instance.GetItemPrefab(hash);
            if (prefab == null)
            {
                return null;
            }

            ItemDrop.ItemData item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            item.m_dropPrefab = prefab;
            return item;
        }
    }
}
